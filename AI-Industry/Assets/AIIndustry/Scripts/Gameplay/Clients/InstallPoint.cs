using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Le bureau du client, puis le PC posé dessus. Un appui fait toujours l'étape suivante.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class InstallPoint : Interactable
    {
        [Tooltip("Contour lumineux là où se pose le PC.")]
        [SerializeField] private GameObject mark;

        private CustomerRoom _room;
        private BoxCollider _shape;
        private Vector3 _size, _center;

        internal BoxCollider Shape => _shape;

        public override string DisplayName => _room == null || _room.Step == InstallStep.Place ? base.DisplayName : "Le nouveau PC";

        public override string ActionText
        {
            get
            {
                switch (_room != null ? _room.Step : InstallStep.None)
                {
                    case InstallStep.Place: return "Poser le PC";
                    case InstallStep.Connect: return "Brancher un câble";
                    case InstallStep.Start: return "Allumer";
                    default: return "";
                }
            }
        }

        public override bool IsAvailable
        {
            get
            {
                if (_room == null || !_room.CanAct) return false;
                InstallStep step = _room.Step;
                return step == InstallStep.Place ? _room.IsCarrying : step == InstallStep.Connect || step == InstallStep.Start;
            }
        }

        internal void Initialize(CustomerRoom room)
        {
            _room = room;
            _shape = GetComponent<BoxCollider>();
            (_size, _center) = (_shape.size, _shape.center);
            mark.SetActive(false);
        }

        /// <summary>Le PC posé se vise en entier, quelle que soit sa taille.</summary>
        internal void Fit(Vector3 size)
        {
            float around = Mathf.Max(size.x, size.z) * 0.8f;
            _shape.size = new Vector3(around, size.y, around);
            _shape.center = new Vector3(_center.x, _center.y - _size.y / 2f + size.y / 2f, _center.z);
        }

        public override void Interact(IGameGateway gateway)
        {
            switch (_room.Step)
            {
                case InstallStep.Place: _room.Send(new SetUpOrderCommand(_room.CustomerId)); break;
                case InstallStep.Connect:
                    foreach (InstallCable cable in _room.Cables)
                    {
                        if (cable.IsPlugged) continue;
                        cable.Interact(gateway);
                        return;
                    }
                    break;
                case InstallStep.Start:
                    _room.Play(SoundId.Demarrage, transform.position);
                    _room.Send(new DeliverOrderCommand(_room.CustomerId));
                    break;
            }
        }

        private void Update()
        {
            if (_room == null) return;
            InstallStep step = _room.Step;
            bool isWaiting = step == InstallStep.Place;
            if (mark.activeSelf != (isWaiting && _room.IsOpen)) mark.SetActive(isWaiting && _room.IsOpen);
            if ((step == InstallStep.None || isWaiting) && _shape.size != _size) (_shape.size, _shape.center) = (_size, _center);
            // Vide, le bureau ne gêne pas le regard : on ne le vise que pour y poser le PC.
            bool isSolid = step != InstallStep.None && (!isWaiting || _room.IsCarrying);
            if (_shape.enabled != isSolid) _shape.enabled = isSolid;
        }
    }
}
