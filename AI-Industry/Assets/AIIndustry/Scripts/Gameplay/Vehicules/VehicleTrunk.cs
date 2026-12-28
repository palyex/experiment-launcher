using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Vrai coffre d'un véhicule : on l'ouvre, on y pose ce que l'on tient à l'endroit visé, et tout y reste visible en roulant.
    /// Chaque chose tombe sur ce qui se trouve dessous. Se place sur la carrosserie, pour pencher avec elle.
    /// </summary>
    public sealed class VehicleTrunk : Interactable
    {
        private const float OpenSeconds = 0.75f, Step = 0.05f, Margin = 0.012f, SmallBox = 0.8f, LargeBox = 0.62f;

        [Tooltip("Hayon ou portes. Aucun sur un porte-bagages.")]
        [SerializeField] private Transform[] lids = Array.Empty<Transform>();
        [Tooltip("Angles de chaque battant ouvert, en degrés.")]
        [SerializeField] private Vector3[] openAngles = Array.Empty<Vector3>();
        [Tooltip("Milieu du plancher.")]
        [SerializeField] private Vector3 floor;
        [Tooltip("Largeur, hauteur et profondeur utiles.")]
        [SerializeField] private Vector3 size = Vector3.one;
        [Tooltip("Vrai si l'on charge aussi par le dessus et les côtés : benne, porte-bagages.")]
        [SerializeField] private bool isOpenAir;
        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private CartonView carton;
        [SerializeField] private Material ghost;

        private readonly Dictionary<string, LoadedView> _loads = new Dictionary<string, LoadedView>();
        private Quaternion[] _closed;
        private Transform _bed;
        private IReadOnlyPlayerHardware _hardware;
        private IGameGateway _gateway;
        private Func<bool> _isAllowed;
        private GameObject _preview;
        private Vector3 _previewSize;
        private string _previewOf = "";
        private float _open;
        private int _aimFrame = -1;
        private Vector3 _aim;
        private LoadedView _aimed;
        private Vector3? _next;

        public bool IsOpen { get; private set; }
        public bool HasLid => lids.Length > 0;

        /// <summary>Vrai si l'on peut y poser ou y prendre quelque chose maintenant.</summary>
        public bool IsReachable => isOpenAir || IsOpen && _open > 0.6f;

        /// <summary>Ce qui s'y trouve, tel qu'on le voit.</summary>
        public IReadOnlyCollection<LoadedView> Loads => _loads.Values;

        /// <summary>Quelque chose vient de se poser : son poids, en kilos, et l'endroit.</summary>
        public event Action<float, Vector3> Landed;

        /// <summary>Le hayon s'ouvre (vrai) ou se ferme.</summary>
        public event Action<bool> Moved;

        /// <summary>Vrai si le joueur de cet ordinateur peut charger et décharger : son véhicule, ou celui d'un ami qui l'y autorise.</summary>
        public bool IsUsable => _hardware != null && _isAllowed();

        private bool IsLoading => IsUsable && (_hardware.Hands == HandsContent.Computer || _hardware.Hands == HandsContent.Part || _hardware.Hands == HandsContent.Parcels);

        // ---------- Ce que le joueur peut faire ----------

        public override string DisplayName => IsLoading && IsReachable ? "dans le coffre" : "le coffre";
        public override string ActionText => IsLoading && IsReachable ? "Poser" : IsOpen ? "Fermer" : "Ouvrir";
        public override string SecondaryText => IsLoading && IsReachable && HasLid && IsOpen ? "Fermer le coffre" : null;

        /// <summary>Un carton dans les mains, on peut en prendre un autre par-dessus.</summary>
        public override string TertiaryText => IsLoading && _aimed != null && _aimed.CanTake ? "Prendre aussi" : null;
        public override bool IsAvailable => IsLoading && IsReachable || HasLid;

        public override void Interact(IGameGateway gateway)
        {
            if (!IsLoading || !IsReachable)
            {
                SetOpen(!IsOpen);
                return;
            }
            _next = _preview != null ? Find(_previewSize, _aim) : (Vector3?)null;
            _gateway.Send(new LoadVehicleCommand()); // le chargement répond aussitôt, ou un peu plus tard en réseau
        }

        public override void InteractSecondary(IGameGateway gateway) => SetOpen(false);
        public override void InteractTertiary(IGameGateway gateway) => _aimed.Interact(gateway);

        /// <summary>Ce que le joueur vise dans ce coffre : une chose posée, le coffre lui-même, ou null s'il vise le reste du véhicule.</summary>
        /// <param name="ray">Regard, dans le monde.</param>
        /// <param name="hit">Où il touche le véhicule.</param>
        public Interactable Aim(Ray ray, Vector3 hit)
        {
            _aimed = null;
            var local = new Ray(_bed.InverseTransformPoint(ray.origin), _bed.InverseTransformDirection(ray.direction));
            Vector3 touched = _bed.InverseTransformPoint(hit);
            bool isBehind = local.origin.z < -size.z / 2f, isAlong = isOpenAir && touched.z < size.z / 2f + 0.15f;
            if (!isBehind && !isAlong) return null;
            if (isBehind && touched.z > size.z / 2f) return null;
            if (!IsReachable) return HasLid ? this : null;

            float nearest = float.MaxValue;
            foreach (LoadedView load in _loads.Values)
                if (load.Box.IntersectRay(local, out float distance) && distance < nearest) (nearest, _aimed) = (distance, load);
            Vector3 point;
            if (_aimed != null) point = local.GetPoint(nearest);
            else if (local.direction.y < -0.02f) point = local.GetPoint(-local.origin.y / local.direction.y);
            else point = new Vector3(touched.x, 0f, size.z / 2f);
            _aim = point;
            _aimFrame = Time.frameCount;
            if (IsLoading) return this;
            _next = null; // refusé : la place visée ne vaut plus
            if (_aimed != null && _aimed.CanTake) return _aimed;
            bool isInside = Mathf.Abs(point.x) < size.x / 2f + 0.15f && Mathf.Abs(point.z) < size.z / 2f + 0.3f;
            return HasLid && (isBehind || isInside) ? this : null;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open || !HasLid) return;
            IsOpen = open;
            Moved?.Invoke(open);
        }

        // ---------- Contenu ----------

        /// <param name="hardware">Matériel du propriétaire, avec les mains du joueur de cet ordinateur.</param>
        /// <param name="gateway">Passerelle qui agit pour le propriétaire.</param>
        public void Give(IReadOnlyPlayerHardware hardware, IGameGateway gateway, Func<bool> isAllowed)
        {
            _hardware = hardware;
            _gateway = gateway;
            _isAllowed = isAllowed;
        }

        internal void Send(IGameCommand command) => _gateway.Send(command);

        /// <summary>Endroit où ce PC est posé, ou null s'il n'est pas là.</summary>
        public Transform SpotOf(int computerId) => _loads.TryGetValue("pc" + computerId, out LoadedView load) ? load.transform : null;

        /// <param name="hands">Mains d'où viennent les nouvelles choses, ou null pour les poser tout de suite.</param>
        public void Show(IReadOnlyPlayerHardware hardware, Transform hands)
        {
            var wanted = new List<(string Key, int Id, ProductDefinition Product, IReadOnlyComputer Computer, bool IsBox)>();
            foreach (IReadOnlyComputer computer in hardware.Computers.Where(item => item.IsLoaded)) wanted.Add(("pc" + computer.Id, computer.Id, computer.Build.Installed(ComponentCategory.Case).Product, computer, false));
            foreach (IReadOnlyHardwareItem item in hardware.Items.Where(item => item.Place == ItemPlace.LoadedBox || item.Place == ItemPlace.LoadedPart)) wanted.Add(("p" + item.Id, item.Id, item.Product, null, item.Place == ItemPlace.LoadedBox));

            foreach (string gone in _loads.Keys.Where(key => wanted.All(item => item.Key != key)).ToArray())
            {
                LoadedView load = _loads[gone];
                _loads.Remove(gone);
                Release(load);
                Destroy(load.gameObject);
            }
            foreach ((string key, int id, ProductDefinition product, IReadOnlyComputer computer, bool isBox) in wanted)
            {
                if (_loads.ContainsKey(key)) continue;
                var load = new GameObject(product.Name).AddComponent<LoadedView>();
                load.transform.SetParent(_bed, false);
                Vector3 room = computer != null ? SizeOfCase(product) : isBox ? AddBox(load.transform, product) : AddPart(load.transform, product);
                load.Initialize(this, _hardware, id, computer != null ? HardwareTexts.Name(hardware, computer) : isBox ? "le carton" : product.Name, computer != null, isBox, room);
                load.Rest = _next ?? Find(room, null);
                _next = null;
                _loads.Add(key, load);
                if (hands == null) load.Drop(null);
                else load.Drop(_bed.InverseTransformPoint(hands.position));
            }
            Settle();
        }

        /// <summary>Le véhicule s'en va : les PC accrochés ici repartent dans le local avant qu'il disparaisse.</summary>
        public void Empty()
        {
            foreach (LoadedView load in _loads.Values) Release(load);
            _loads.Clear();
        }

        private static void Release(LoadedView load)
        {
            foreach (Transform child in load.transform.Cast<Transform>().Where(child => child.name == MachineView.PlaceName).ToArray())
            {
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
            }
        }

        private Vector3 SizeOfCase(ProductDefinition product)
        {
            ProductModel model = models.Create(product, _bed);
            Vector3 room = model.Bounds.size;
            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
            return room;
        }

        private Vector3 AddBox(Transform holder, ProductDefinition product)
        {
            CartonView box = Instantiate(carton, holder, false);
            box.gameObject.SetActive(true);
            foreach (Collider item in box.GetComponentsInChildren<Collider>(true)) item.enabled = false; // les roues cherchent le sol à travers le coffre
            float scale = ScaleOf(product);
            box.transform.localScale = Vector3.one * scale;
            return box.Show(product.Category, product.IsServer, CartonState.Closed, product) * scale;
        }

        private static float ScaleOf(ProductDefinition product) => product.IsServer || product.Category == ComponentCategory.Case ? LargeBox : SmallBox;

        private Vector3 AddPart(Transform holder, ProductDefinition product)
        {
            ProductModel model = models.Create(product, holder);
            foreach (Collider item in model.GetComponentsInChildren<Collider>()) item.enabled = false;
            return model.Rest(true);
        }

        // ---------- Rangement ----------

        /// <summary>Hauteur de ce qui se trouve sous un rectangle, plancher compris.</summary>
        private float SupportAt(float x, float z, Vector3 room, LoadedView except, float below, out bool isStable)
        {
            float top = 0f;
            isStable = true;
            foreach (LoadedView load in _loads.Values)
            {
                if (load == except || load.Rest.y >= below || load.Rest.y + load.Room.y <= top) continue;
                if (Mathf.Abs(load.Rest.x - x) >= (load.Room.x + room.x) / 2f - Margin || Mathf.Abs(load.Rest.z - z) >= (load.Room.z + room.z) / 2f - Margin) continue;
                top = load.Rest.y + load.Room.y;
                isStable = Mathf.Abs(load.Rest.x - x) < load.Room.x / 2f && Mathf.Abs(load.Rest.z - z) < load.Room.z / 2f;
            }
            return top;
        }

        /// <summary>Meilleure place pour une chose de cette taille : là où l'on vise, sinon par terre et au fond.</summary>
        private Vector3 Find(Vector3 room, Vector3? aim)
        {
            Vector3 best = Vector3.zero;
            float bestScore = float.MaxValue;
            float spanX = Mathf.Max(0f, (size.x - room.x) / 2f), spanZ = Mathf.Max(0f, (size.z - room.z) / 2f);
            int columns = Mathf.CeilToInt(spanX * 2f / Step), rows = Mathf.CeilToInt(spanZ * 2f / Step);
            for (int i = 0; i <= columns; i++)
                for (int j = 0; j <= rows; j++)
                {
                    float x = columns == 0 ? 0f : -spanX + spanX * 2f * i / columns, z = rows == 0 ? 0f : -spanZ + spanZ * 2f * j / rows;
                    float y = SupportAt(x, z, room, null, float.MaxValue, out bool isStable);
                    float score = aim is Vector3 at ? new Vector2(at.x - x, at.z - z).sqrMagnitude + Mathf.Abs(y - Mathf.Max(0f, at.y)) * 0.4f : y * 6f - z + Mathf.Abs(size.x < 0.7f ? x : x + spanX) * 0.3f; // sur un petit porte-bagages, au milieu
                    if (!isStable) score += 20f;
                    if (y + room.y > size.y + 0.02f) score += 50f + y * 10f; // tout ce qui est permis doit entrer, même serré
                    if (score >= bestScore) continue;
                    (bestScore, best) = (score, new Vector3(x, y, z));
                }
            return best;
        }

        /// <summary>Ce qui n'a plus rien dessous descend.</summary>
        private void Settle()
        {
            foreach (LoadedView load in _loads.Values.OrderBy(item => item.Rest.y).ToArray())
                load.Rest = new Vector3(load.Rest.x, SupportAt(load.Rest.x, load.Rest.z, load.Room, load, load.Rest.y + 0.001f, out _), load.Rest.z);
        }

        internal void Touch(LoadedView load) => Landed?.Invoke(load.Weight, load.transform.position);

        // ---------- Mouvement ----------

        private void Awake()
        {
            _closed = lids.Select(lid => lid.localRotation).ToArray();
            _bed = new GameObject("Chargement").transform;
            _bed.SetParent(transform, false);
            _bed.localPosition = floor;
            // Surtout pas toute la carrosserie : viser le coffre n'éclaire que le hayon.
            SetHighlightRenderers(lids.SelectMany(lid => lid.GetComponentsInChildren<Renderer>()).DefaultIfEmpty(GetComponentInChildren<Renderer>()).ToArray());
        }

        private void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(_open, target)) return;
            _open = Mathf.MoveTowards(_open, target, Time.deltaTime / OpenSeconds);
            // Il part vite et finit sur ses vérins ; en se fermant, il claque.
            float t = IsOpen ? 1f - Mathf.Pow(1f - _open, 2.4f) : 1f - Mathf.Pow(1f - _open, 1.7f);
            for (int i = 0; i < lids.Length; i++) lids[i].localRotation = _closed[i] * Quaternion.Euler(openAngles[i] * t);
        }

        private void LateUpdate()
        {
            if (_hardware == null) return;
            bool isAimed = IsLoading && _aimFrame >= Time.frameCount - 1 && IsReachable;
            if (isAimed) BuildPreview();
            if (_preview == null) return;
            _preview.SetActive(isAimed);
            if (isAimed) _preview.transform.localPosition = Find(_previewSize, _aim);
        }

        /// <summary>Forme transparente de ce que l'on tient, là où elle se posera.</summary>
        private void BuildPreview()
        {
            IReadOnlyHardwareItem item = _hardware.Hands == HandsContent.Part ? _hardware.Held : _hardware.CarriedParcels.FirstOrDefault();
            IReadOnlyComputer computer = _hardware.Hands == HandsContent.Computer ? _hardware.CarriedMachine : null;
            string key = computer != null ? "pc" + computer.Id : "p" + item?.Id;
            if (key == _previewOf && _preview != null) return;
            _previewOf = key;
            if (_preview != null) Destroy(_preview);
            _preview = new GameObject("Apercu_Coffre");
            _preview.transform.SetParent(_bed, false);
            if (computer != null)
            {
                ProductModel model = models.Create(computer.Build.Installed(ComponentCategory.Case).Product, _preview.transform);
                _previewSize = model.Rest(false);
            }
            else _previewSize = _hardware.Hands == HandsContent.Part ? AddPart(_preview.transform, item.Product) : AddBox(_preview.transform, item.Product);
            foreach (Collider part in _preview.GetComponentsInChildren<Collider>()) part.enabled = false;
            foreach (Renderer part in _preview.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(ghost, part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
