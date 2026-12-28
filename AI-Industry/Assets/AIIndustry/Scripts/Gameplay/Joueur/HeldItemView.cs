using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Ce que le personnage tient : pile de cartons, pièce, ou cartons vides pliés. L'ensemble suit le regard
    /// avec un léger retard et se balance à la marche, pour qu'on sente son poids.
    /// </summary>
    public sealed class HeldItemView : MonoBehaviour
    {
        private const int MaxVisibleBoxes = 4;
        private const float MaxExtent = 0.6f;
        private const float RaiseSpeed = 5f, LowerOffset = 0.35f;

        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private CartonView carton;
        [Tooltip("Point qui porte tout ; le PC entier s'y accroche aussi.")]
        [SerializeField] private Transform carryPoint;

        private readonly List<GameObject> _shown = new List<GameObject>();
        private IGameGateway _gateway;
        private PlayerId _player;
        private Vector3 _rest;
        private Vector3 _lastPosition;
        private Quaternion _lastRotation;
        private Vector3 _swing;
        private float _walk;
        private float _raise = 1f;
        private string _signature = "";

        public Transform CarryPoint => carryPoint;

        public void Initialize(PlayerId player, IGameGateway gateway)
        {
            _player = player;
            _gateway = gateway;
            _rest = carryPoint.localPosition;
            _lastRotation = carryPoint.parent.rotation;
            _lastPosition = transform.position;
            _gateway.HardwareChanged += OnHardwareChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.HardwareChanged -= OnHardwareChanged;
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner == _player) Refresh();
        }

        private void Refresh()
        {
            if (!_gateway.TryGetProfile(_player, out IReadOnlyPlayerProfile profile)) return;
            IReadOnlyPlayerHardware hardware = profile.Hardware;
            string signature = hardware.Hands + ":" + (hardware.Hands == HandsContent.Part ? hardware.Held.Id
                : hardware.Hands == HandsContent.EmptyBoxes ? hardware.EmptyBoxes.Count(box => box.IsCarried) : hardware.CarriedCount);
            if (signature == _signature) return;
            bool sameKind = signature.Split(':')[0] == _signature.Split(':')[0];
            _signature = signature;
            foreach (GameObject item in _shown) Destroy(item);
            _shown.Clear();
            if (!sameKind) _raise = 0f;
            switch (hardware.Hands)
            {
                case HandsContent.Parcels:
                    // Les plus grands dessous, comme on les empilerait vraiment.
                    Stack(hardware.Items.Where(item => item.Place == ItemPlace.Carried).Select(item => (item.Product.Category, item.Product.IsServer, item.Product))
                        .OrderByDescending(entry => CartonView.SizeOf(entry.Category, entry.IsServer).x).ToArray(), CartonState.Closed);
                    break;
                case HandsContent.EmptyBoxes:
                    Stack(hardware.EmptyBoxes.Where(box => box.IsCarried).Select(box => (box.Content, box.IsLarge, (ProductDefinition)null)).ToArray(), CartonState.Flat);
                    break;
                case HandsContent.Part: ShowPart(hardware.Held.Product); break;
            }
        }

        private void Stack((ComponentCategory Content, bool IsLarge, ProductDefinition Product)[] boxes, CartonState state)
        {
            float top = -0.3f, scale = boxes.Any(box => box.IsLarge || box.Content == ComponentCategory.Case) && state == CartonState.Closed ? 0.62f : 0.8f;
            int count = state == CartonState.Flat ? Mathf.Min(boxes.Length, 10) : Mathf.Min(boxes.Length, MaxVisibleBoxes);
            for (int i = 0; i < count; i++)
            {
                CartonView copy = Instantiate(carton, carryPoint, false);
                copy.gameObject.SetActive(true);
                Vector3 size = copy.Show(boxes[i].Content, boxes[i].IsLarge, state, boxes[i].Product) * scale;
                if (i == 0) top = state == CartonState.Flat ? -0.12f : Mathf.Min(-0.06f, 0.02f - size.y);
                copy.transform.localScale = Vector3.one * scale;
                copy.transform.SetLocalPositionAndRotation(new Vector3((i % 2 - 0.5f) * 0.02f, top, 0.06f), Quaternion.Euler(0f, (i * 7 % 5 - 2) * 2.5f, 0f));
                top += size.y;
                _shown.Add(copy.gameObject);
            }
        }

        private void ShowPart(ProductDefinition product)
        {
            ProductModel model = models.Create(product, carryPoint);
            if (model == null) return;
            foreach (Collider item in model.GetComponentsInChildren<Collider>()) item.enabled = false;
            Bounds bounds = model.Bounds;
            float extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            // Une pièce de serveur cacherait tout l'écran : on la montre plus petite dans les mains.
            float scale = Mathf.Min(1f, MaxExtent / extent);
            model.transform.localScale = Vector3.one * scale;
            // Une grande pièce se tient à deux mains, au milieu ; une petite, devant soi à droite.
            float large = Mathf.InverseLerp(0.08f, 0.42f, extent);
            Quaternion rotation = Quaternion.Euler(Mathf.Lerp(38f, 24f, large), Mathf.Lerp(-22f, -14f, large), 0f);
            var center = new Vector3(Mathf.Lerp(0.13f, 0.02f, large), Mathf.Lerp(0.1f, -0.06f, large), Mathf.Lerp(-0.24f, 0.12f, large));
            model.transform.SetLocalPositionAndRotation(center - rotation * bounds.center * scale, rotation);
            _shown.Add(model.gameObject);
        }

        private void LateUpdate()
        {
            if (_gateway == null || Time.deltaTime <= 0f) return;
            Transform head = carryPoint.parent;
            Quaternion turn = Quaternion.Inverse(_lastRotation) * head.rotation;
            _lastRotation = head.rotation;
            Vector3 angles = new Vector3(Mathf.DeltaAngle(0f, turn.eulerAngles.x), Mathf.DeltaAngle(0f, turn.eulerAngles.y));
            _swing = Vector3.ClampMagnitude(Vector3.Lerp(_swing + new Vector3(-angles.y, angles.x) * 0.0016f, Vector3.zero, 1f - Mathf.Exp(-9f * Time.deltaTime)), 0.05f);

            Vector3 moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            moved.y = 0f;
            _walk += Mathf.Min(moved.magnitude, 0.3f) * 4.2f;
            _raise = Mathf.MoveTowards(_raise, 1f, Time.deltaTime * RaiseSpeed);
            float hidden = (1f - _raise) * (1f - _raise);
            carryPoint.localPosition = _rest + _swing + new Vector3(Mathf.Sin(_walk) * 0.008f, -Mathf.Abs(Mathf.Cos(_walk)) * 0.01f - hidden * LowerOffset, 0f);
        }
    }
}
