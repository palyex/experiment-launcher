using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Carton fermé, pièce déballée ou carton vide posé dans le local.</summary>
    public sealed class RoomItemView : HardwareInteractable
    {
        private const float FallSpeed = 3.2f;
        private const float MinColliderSize = 0.07f;

        [SerializeField] private CartonView carton;
        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private BoxCollider body;

        private IReadOnlyHardwareItem _item;
        private IReadOnlyEmptyBox _box;
        private ProductModel _model;
        private float _height;

        /// <summary>Encombrement : largeur, hauteur, profondeur.</summary>
        public Vector3 Size { get; private set; }

        private bool IsBoxed => _item != null && _item.Place == ItemPlace.Boxed;

        public override bool IsAvailable => Hardware.Hands == HandsContent.Empty || _box != null && Hardware.Hands == HandsContent.EmptyBoxes;
        public override string ActionText => _box != null ? "Plier" : IsBoxed ? "Ouvrir" : "Prendre";
        public override string DisplayName => _box != null ? "le carton vide" : _item.Product.Name;
        public override string SecondaryText => IsBoxed && (Hardware.Hands == HandsContent.Empty || Hardware.Hands == HandsContent.Parcels) ? "Reprendre le carton" : null;

        /// <summary>Vrai si on peut poser un autre carton dessus.</summary>
        public bool IsStackable => IsBoxed;

        public void Show(IReadOnlyHardwareItem item, IReadOnlyEmptyBox box)
        {
            _item = item;
            _box = box;
            bool isCarton = box != null || IsBoxed;
            carton.gameObject.SetActive(isCarton);
            if (isCarton) Size = box != null ? carton.Show(box.Content, box.IsLarge, CartonState.Open, null) : carton.Show(item.Product.Category, item.Product.IsServer, CartonState.Closed, item.Product);
            else
            {
                _model = models.Create(item.Product, transform);
                foreach (Collider own in _model.GetComponentsInChildren<Collider>()) own.enabled = false;
                Size = _model.Rest(true);
            }
            body.size = Vector3.Max(Size, Vector3.one * MinColliderSize);
            body.center = new Vector3(0f, body.size.y / 2f, 0f);
            Context.Space.Apply(item != null ? item.Placement : box.Placement, transform);
            _height = transform.position.y;
            SetHighlightRenderers(isCarton ? carton.GetComponentsInChildren<Renderer>(false) : _model.GetComponentsInChildren<Renderer>(false));
        }

        /// <summary>Descend sur ce qu'il y a dessous : le carton qui le portait vient peut-être d'être retiré.</summary>
        public void Settle(LayerMask mask)
        {
            const float lift = 0.02f;
            body.enabled = false;
            Vector3 start = transform.position + Vector3.up * lift;
            float half = Mathf.Max(0.02f, Mathf.Min(Size.x, Size.z) * 0.35f);
            if (Physics.BoxCast(start + Vector3.up * 0.02f, new Vector3(half, 0.01f, half), Vector3.down, out RaycastHit hit, transform.rotation, 3f, mask, QueryTriggerInteraction.Ignore))
                _height = Mathf.Min(_height, hit.point.y);
            body.enabled = true;
        }

        public override void Interact(IGameGateway gateway)
        {
            if (_box != null) gateway.Send(new TakeEmptyBoxCommand(_box.Id));
            else if (IsBoxed) gateway.Send(new OpenBoxCommand(_item.Id));
            else gateway.Send(new TakeItemCommand(_item.Id));
        }

        public override void InteractSecondary(IGameGateway gateway) => gateway.Send(new TakeItemCommand(_item.Id));

        private void Update()
        {
            Vector3 position = transform.position;
            if (Mathf.Approximately(position.y, _height)) return;
            position.y = Mathf.MoveTowards(position.y, _height, FallSpeed * Time.deltaTime);
            transform.position = position;
        }
    }
}
