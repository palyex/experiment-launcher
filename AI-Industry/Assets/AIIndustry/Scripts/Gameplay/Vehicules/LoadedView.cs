using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Un PC, une pièce ou un carton posé dans un coffre. Il tombe de ses mains, rebondit à peine, et oscille un peu quand le véhicule secoue.</summary>
    public sealed class LoadedView : Interactable
    {
        private const float Gravity = 9.81f, Bounce = 0.2f, Reach = 9f;

        private VehicleTrunk _trunk;
        private IReadOnlyPlayerHardware _hardware;
        private int _id;
        private bool _isComputer, _isBox, _hasLanded = true;
        private string _name;
        private float _fall;
        private Vector3 _place, _lastSpeed, _lastPosition, _tilt, _swing;

        /// <summary>Encombrement : largeur, hauteur, profondeur.</summary>
        public Vector3 Room { get; private set; }

        /// <summary>Là où il se pose, par rapport au milieu du plancher.</summary>
        public Vector3 Rest { get; set; }

        /// <summary>Poids approché, en kilos.</summary>
        public float Weight => _isComputer ? 14f : Mathf.Clamp(Room.x * Room.y * Room.z * 90f, 0.5f, 12f);

        /// <summary>Vrai quand il ne bouge plus.</summary>
        public bool IsStill => _hasLanded && Mathf.Abs(_place.y - Rest.y) < 0.001f;

        public Bounds Box => new Bounds(_place + Vector3.up * Room.y / 2f, Room);

        public bool CanTake => _hardware != null && _trunk.IsUsable && (_hardware.Hands == HandsContent.Empty || _isBox && _hardware.Hands == HandsContent.Parcels);

        public override string DisplayName => _name;
        public override string ActionText => "Prendre";
        public override string SecondaryText => _trunk.HasLid && _trunk.IsOpen ? "Fermer le coffre" : null;
        public override bool IsAvailable => CanTake;

        public override void Interact(IGameGateway gateway) => _trunk.Send(_isComputer ? (IGameCommand)new UnloadComputerCommand(_id) : new UnloadItemCommand(_id));
        public override void InteractSecondary(IGameGateway gateway) => _trunk.SetOpen(false);

        /// <summary>À appeler avant de l'éclairer : l'image d'un PC arrive après lui.</summary>
        public void RefreshHighlight() => SetHighlightRenderers(GetComponentsInChildren<Renderer>());

        internal void Initialize(VehicleTrunk trunk, IReadOnlyPlayerHardware hardware, int id, string label, bool isComputer, bool isBox, Vector3 room)
        {
            _trunk = trunk;
            _hardware = hardware;
            _id = id;
            _name = label;
            _isComputer = isComputer;
            _isBox = isBox;
            Room = room;
        }

        /// <param name="from">Position des mains, par rapport au plancher. Null : il est déjà posé.</param>
        internal void Drop(Vector3? from)
        {
            _place = from ?? Rest;
            if (from.HasValue) _place.y = Mathf.Max(_place.y - Room.y / 2f, Rest.y + 0.12f);
            _fall = 0f;
            _hasLanded = !from.HasValue;
            _lastPosition = transform.parent.position;
            transform.localPosition = _place;
        }

        private void Update()
        {
            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            if (seconds <= 0f) return;
            // Les mains l'amènent au-dessus de sa place, puis le lâchent.
            float glide = 1f - Mathf.Exp(-Reach * seconds);
            _place.x = Mathf.Lerp(_place.x, Rest.x, glide);
            _place.z = Mathf.Lerp(_place.z, Rest.z, glide);
            bool isAbove = new Vector2(_place.x - Rest.x, _place.z - Rest.z).sqrMagnitude < 0.0016f;
            if (!isAbove) _place.y = Mathf.Lerp(_place.y, Mathf.Max(Rest.y + 0.1f, 0.1f), glide * 0.6f);
            else if (_place.y > Rest.y || _fall < 0f)
            {
                _fall += Gravity * seconds;
                _place.y -= _fall * seconds;
                if (_place.y <= Rest.y)
                {
                    _place.y = Rest.y;
                    if (!_hasLanded) _trunk.Touch(this);
                    _hasLanded = true;
                    _fall = _fall > 0.5f ? -_fall * Bounce : 0f;
                }
            }
            else _place.y = Rest.y;

            // Le véhicule freine, tourne ou passe une bosse : le chargement suit avec un temps de retard.
            Transform bed = transform.parent;
            Vector3 speed = (bed.position - _lastPosition) / seconds;
            _lastPosition = bed.position;
            Vector3 push = bed.InverseTransformDirection(Vector3.ClampMagnitude((speed - _lastSpeed) / seconds, 14f));
            _lastSpeed = speed;
            _swing += (new Vector3(-push.z, 0f, push.x) * 1.6f - _tilt * 190f - _swing * 15f) * seconds;
            _tilt = Vector3.ClampMagnitude(_tilt + _swing * seconds, 1.6f / Mathf.Max(0.5f, Room.x / Mathf.Max(0.05f, Room.y)));
            transform.localPosition = _place;
            transform.localRotation = Quaternion.Euler(_tilt);
        }
    }
}
