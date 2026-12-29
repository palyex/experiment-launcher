using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Studio de la boutique, caché sous la rue. Il filme une pièce ou un PC entier sur sa scène, et la pièce d'un rayon que l'on survole.
    /// Le fond a la couleur de la page : la pièce paraît posée dessus. Une seule caméra : pendant un survol, la scène garde sa dernière image.
    /// </summary>
    public sealed class ShopStudio : MonoBehaviour
    {
        private const float Tilt = 12f, FirstTurn = 30f, Margin = 1.12f, Nearest = 0.3f, Farthest = 1.25f, Pause = 3f, Glide = 9f, BenchWidth = 4f, Sway = 42f, SwaySpeed = 0.45f, SwayReturn = 2.2f;

        [SerializeField] private ProductModelLibrary library;
        [SerializeField] private Camera view;
        [SerializeField] private Transform stageTable;
        [SerializeField] private Transform shelfTable;
        [SerializeField] private CoolerScreen screen;
        [SerializeField] private float degreesPerSecond = 26f;

        private sealed class Shot
        {
            public Transform Table;
            public GameObject Model;
            public string Id;
            public RenderTexture Image;
            public Color Back;
            public Vector3 Size;
            public float Turn, Tilt, Zoom, ShownZoom, Pause, Clock;
            public bool Sways; // un PC se balance devant nous : son dos de tôle n'a rien à montrer
        }

        private Shot _stage, _shelf;
        private Shot _live;

        /// <summary>Ce que montre la scène, ou null.</summary>
        public string StageId => _stage?.Id;

        /// <summary>Pièce de rayon qui tourne sous la souris, ou null.</summary>
        public string ShelfId => _live != null && _live == _shelf ? _shelf.Id : null;

        /// <summary>Rapproche de la scène : 1 montre tout, une petite valeur montre un détail.</summary>
        public float Zoom => _stage?.Zoom ?? 1f;

        /// <summary>Met une pièce sur la scène et renvoie son image.</summary>
        /// <param name="computer">PC dont l'écran d'un watercooling montre les chiffres, ou null.</param>
        public RenderTexture ShowPart(ProductDefinition product, Vector2Int pixels, Color back, IReadOnlyComputer computer, IReadOnlyPlayerProfile profile, IReadOnlyWorld world)
        {
            _stage ??= new Shot { Table = stageTable };
            if (Prepare(_stage, product.Id, pixels, back))
            {
                ProductModel model = AddPart(_stage, product);
                if (product.HasScreen && computer != null) Instantiate(screen, model.transform, false).Bind(computer, profile, world, () => true);
            }
            return Play(_stage);
        }

        /// <summary>Met un PC monté sur la scène, avec toutes ses pièces.</summary>
        public RenderTexture ShowMachine(string id, IEnumerable<ProductDefinition> parts, Vector2Int pixels, Color back)
        {
            _stage ??= new Shot { Table = stageTable };
            if (Prepare(_stage, id, pixels, back))
            {
                var holder = new GameObject("PC");
                holder.transform.SetParent(_stage.Table, false);
                BenchPc machine = holder.AddComponent<BenchPc>();
                machine.Create(library, parts.ToArray(), BenchWidth);
                machine.Show(1f, false);
                holder.transform.localPosition = Vector3.down * (machine.Size.y / 2f);
                foreach (ProductModel part in holder.GetComponentsInChildren<ProductModel>()) Wake(part);
                (_stage.Model, _stage.Size, _stage.Sways) = (holder, machine.Size, true);
            }
            return Play(_stage);
        }

        /// <summary>Fait tourner la pièce d'un rayon. La scène attend, figée.</summary>
        public RenderTexture ShowOnShelf(ProductDefinition product, Vector2Int pixels, Color back)
        {
            _shelf ??= new Shot { Table = shelfTable };
            if (Prepare(_shelf, product.Id, pixels, back)) AddPart(_shelf, product);
            return Play(_shelf);
        }

        public void LeaveShelf()
        {
            if (_live == null || _live != _shelf) return;
            _shelf.Table.gameObject.SetActive(false);
            _live = null;
            if (_stage?.Model != null) Play(_stage);
            else view.enabled = false;
        }

        /// <summary>Vide la scène : la page n'en a pas.</summary>
        public void ClearStage()
        {
            if (_stage == null) return;
            Clear(_stage);
            if (_live != _stage) return;
            _live = null;
            view.enabled = false;
        }

        /// <summary>Tourne la scène à la main ; elle repart toute seule un peu après.</summary>
        public void Turn(Vector2 degrees)
        {
            if (_stage == null) return;
            _stage.Turn += degrees.x;
            _stage.Tilt = Mathf.Clamp(_stage.Tilt + degrees.y, -25f, 70f);
            _stage.Pause = Pause;
        }

        /// <param name="factor">Moins de 1 pour se rapprocher.</param>
        public void ZoomBy(float factor)
        {
            if (_stage == null) return;
            _stage.Zoom = Mathf.Clamp(_stage.Zoom * factor, Nearest, Farthest);
            _stage.Pause = Pause;
        }

        public void Center()
        {
            if (_stage != null) (_stage.Turn, _stage.Tilt, _stage.Zoom, _stage.Pause) = (FirstTurn, Tilt, 1f, 0f);
        }

        public void Hide()
        {
            if (_shelf != null) Clear(_shelf);
            if (_stage != null) Clear(_stage);
            _live = null;
            view.enabled = false;
            gameObject.SetActive(false);
        }

        /// <summary>Prépare l'image et la table. Vrai si le modèle reste à créer.</summary>
        private bool Prepare(Shot shot, string id, Vector2Int pixels, Color back)
        {
            gameObject.SetActive(true);
            shot.Back = back;
            if (shot.Image == null || shot.Image.width != pixels.x || shot.Image.height != pixels.y)
            {
                Release(shot);
                shot.Image = new RenderTexture(pixels.x, pixels.y, 24, RenderTextureFormat.Default) { name = "Boutique", antiAliasing = 4 };
            }
            if (shot.Model != null && shot.Id == id) return false;
            Clear(shot);
            shot.Id = id;
            (shot.Turn, shot.Tilt, shot.Zoom, shot.ShownZoom, shot.Pause, shot.Clock) = (FirstTurn, Tilt, 1f, 1f, 0f, 0f);
            return true;
        }

        private ProductModel AddPart(Shot shot, ProductDefinition product)
        {
            ProductModel model = library.Create(product, shot.Table);
            // une carte graphique se présente debout, ventilateurs vers nous
            Quaternion stand = product.Category == ComponentCategory.GraphicsCard ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            Vector3 size = stand * model.Bounds.size;
            model.transform.SetLocalPositionAndRotation(-(stand * model.Bounds.center), stand);
            model.SetClosed(true, false);
            Wake(model);
            (shot.Model, shot.Size, shot.Sways) = (model.gameObject, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)), product.Category == ComponentCategory.Case);
            return model;
        }

        private static void Wake(ProductModel model)
        {
            model.SetRunning(true);
            foreach (Collider item in model.GetComponentsInChildren<Collider>(true)) item.enabled = false;
        }

        private RenderTexture Play(Shot shot)
        {
            if (_live != null && _live != shot) _live.Table.gameObject.SetActive(false);
            _live = shot;
            shot.Table.gameObject.SetActive(true);
            view.targetTexture = shot.Image;
            view.backgroundColor = shot.Back;
            view.enabled = true;
            Frame(shot);
            return shot.Image;
        }

        /// <summary>La pièce tourne sur elle-même : on cadre le cylindre qu'elle balaie.</summary>
        private void Frame(Shot shot)
        {
            float reach = new Vector2(shot.Size.x, shot.Size.z).magnitude / 2f, half = shot.Size.y / 2f + reach * Mathf.Sin(Tilt * Mathf.Deg2Rad), slope = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad / 2f);
            float far = Mathf.Max(half / slope, reach / (slope * shot.Image.width / shot.Image.height)) * Margin + reach;
            shot.Table.localRotation = Quaternion.Euler(0f, shot.Turn, 0f);
            Quaternion angle = Quaternion.Euler(shot.Tilt, 0f, 0f);
            float distance = far * shot.ShownZoom;
            view.transform.SetLocalPositionAndRotation(shot.Table.localPosition + angle * new Vector3(0f, 0f, -distance), angle);
            view.nearClipPlane = Mathf.Max(0.004f, (distance - reach) * 0.3f);
            view.farClipPlane = distance + reach * 4f + 1f;
        }

        private void LateUpdate()
        {
            if (_live == null) return;
            float seconds = Time.unscaledDeltaTime;
            _live.Pause -= seconds;
            if (_live.Pause <= 0f && !_live.Sways) _live.Turn += degreesPerSecond * seconds;
            else if (_live.Pause <= 0f)
            {
                _live.Clock += seconds;
                _live.Turn = Mathf.LerpAngle(_live.Turn, FirstTurn + Sway * Mathf.Sin(_live.Clock * SwaySpeed), 1f - Mathf.Exp(-SwayReturn * seconds));
            }
            _live.ShownZoom = Mathf.Lerp(_live.ShownZoom, _live.Zoom, 1f - Mathf.Exp(-Glide * seconds));
            Frame(_live);
        }

        private static void Clear(Shot shot)
        {
            shot.Id = null;
            if (shot.Model == null) return;
            shot.Model.SetActive(false);
            Destroy(shot.Model);
            shot.Model = null;
        }

        private void Release(Shot shot)
        {
            if (shot?.Image == null) return;
            if (view != null && view.targetTexture == shot.Image) view.targetTexture = null;
            shot.Image.Release();
            Destroy(shot.Image);
        }

        private void OnDestroy()
        {
            Release(_stage);
            Release(_shelf);
        }
    }
}
