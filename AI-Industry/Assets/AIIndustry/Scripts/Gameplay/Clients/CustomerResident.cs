using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Le client chez lui : il vient ouvrir, montre le bureau, regarde le travail avancer, puis fait la fête devant son PC.</summary>
    public sealed class CustomerResident : Interactable
    {
        private const float Speed = 1.25f, Hurry = 2.2f, StepsPerMeter = 2.5f, WaveSeconds = 1.8f, PartySeconds = 3.4f, Near = 5f;

        [SerializeField] private AvatarView avatar;
        [Tooltip("Solide seulement quand il est à sa place : il ne bloque personne dans l'entrée.")]
        [SerializeField] private Collider solid;
        [SerializeField] private string firstName;
        [Tooltip("Vêtements portés, par identifiant d'AvatarCatalog.")]
        [SerializeField] private string[] outfit = Array.Empty<string>();
        [Tooltip("Là où il attend, près du bureau. L'avant est vers le bureau.")]
        [SerializeField] private Transform home;
        [Tooltip("Derrière la porte, face au visiteur.")]
        [SerializeField] private Transform doorway;
        [Tooltip("Points de passage de la porte vers sa place, pour contourner les meubles.")]
        [SerializeField] private Transform[] way = Array.Empty<Transform>();

        private readonly Queue<Vector3> _path = new Queue<Vector3>();
        private CustomerRoom _room;
        private Transform _goal;
        private float _swing, _walked, _wave, _party, _beat;
        private bool _isDressed;

        public string FirstName => firstName;
        internal bool IsNear { private get; set; }
        public override string ActionText => "Parler";
        public override bool IsAvailable => _room != null && _room.IsOpen;

        /// <summary>Vrai s'il est arrivé là où il allait.</summary>
        public bool IsAtHome => _goal == home && _path.Count == 0;
        public bool IsAtDoor => _goal == doorway && _path.Count == 0;

        internal void Initialize(CustomerRoom room)
        {
            _room = room;
            _goal = home;
            avatar.transform.SetPositionAndRotation(home.position, home.rotation);
        }

        public override void Interact(IGameGateway gateway) => Say(Line());

        private string Line()
        {
            switch (_room.Step)
            {
                case InstallStep.Place: return _room.IsCarrying ? "Posez-le juste là, sur le cadre orange." : "Mon PC est resté dans votre bateau ?";
                case InstallStep.Connect: return "Il reste des câbles à brancher, là, à gauche du PC.";
                case InstallStep.Start: return "Tout est branché ! Vous l'allumez ?";
                case InstallStep.Wait: return $"Ça y est, {_room.ModelName} s'installe !";
                case InstallStep.Done: return "Il est parfait. Merci mille fois !";
                default: return "Belle journée, non ?";
            }
        }

        private void Say(string text) => _room.Notifications.Post($"{firstName} : « {text} »");

        /// <summary>On a sonné : il va à la porte.</summary>
        internal void Answer() => Go(doorway, way.Reverse());

        internal void Welcome()
        {
            _wave = WaveSeconds;
            Say(_room.Step != InstallStep.Place ? "Vous revoilà ! Entrez, finissez tranquillement." : _room.IsCarrying ? "Bonjour ! Entrez, le bureau est au fond." : "Bonjour ! Entrez. Et mon PC, il est à bord ?");
            Go(home, way);
        }

        internal void Celebrate() => _party = PartySeconds;

        internal void Rest()
        {
            _party = 0f;
            Go(home, way);
        }

        private void Go(Transform goal, IEnumerable<Transform> through)
        {
            if (_goal == goal && _path.Count == 0) return;
            _goal = goal;
            _path.Clear();
            foreach (Transform point in through) _path.Enqueue(point.position);
            _path.Enqueue(goal.position);
        }

        private void Dress()
        {
            _isDressed = true;
            var clothes = new Dictionary<AvatarSlot, AvatarItem>();
            foreach (AvatarSlot slot in Enum.GetValues(typeof(AvatarSlot))) clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot);
            foreach (string id in outfit)
                if (AvatarCatalog.All.FirstOrDefault(item => item.Id == id) is AvatarItem piece) clothes[piece.Slot] = piece;
            avatar.Dress(slot => clothes[slot]);
            SetHighlightRenderers(avatar.GetComponentsInChildren<Renderer>().Where(item => item.gameObject.activeInHierarchy).ToArray());
        }

        private void Update()
        {
            if (_room == null || !IsNear) return;
            if (!_isDressed) Dress();
            float seconds = Time.deltaTime, blend = 1f - Mathf.Exp(-9f * seconds);
            Transform body = avatar.transform;
            Transform eyes = Camera.main != null ? Camera.main.transform : null;
            bool sees = eyes != null && _room.IsOpen && (eyes.position - avatar.Skull.position).sqrMagnitude < Near * Near;

            Quaternion facing = _goal.rotation;
            bool isWalking = false;
            // Il laisse le visiteur se faire saluer avant de repartir vers le bureau.
            if (_path.Count > 0 && _wave < WaveSeconds * 0.35f)
            {
                Vector3 gap = _path.Peek() - body.position;
                gap.y = 0f;
                if (gap.magnitude < 0.06f) _path.Dequeue();
                else
                {
                    isWalking = true;
                    facing = Quaternion.LookRotation(gap);
                    float step = Mathf.Min(gap.magnitude, (_goal == doorway ? Hurry : Speed) * seconds);
                    body.position += gap.normalized * step;
                    _walked += step;
                }
            }
            bool isBusy = _room.Step == InstallStep.Wait || _room.Step == InstallStep.Done && _party <= 0f;
            if (!isWalking && sees && !isBusy && _goal == home)
            {
                Vector3 towards = eyes.position - body.position;
                towards.y = 0f;
                if (towards.sqrMagnitude > 0.2f) facing = Quaternion.LookRotation(towards);
            }
            body.rotation = Quaternion.RotateTowards(body.rotation, facing, 260f * seconds);

            if (solid.enabled != IsAtHome) solid.enabled = IsAtHome;

            _swing = Mathf.Lerp(_swing, isWalking ? 26f : 0f, blend);
            _wave = Mathf.Max(0f, _wave - seconds);
            _party = Mathf.Max(0f, _party - seconds);
            _beat += seconds;
            float stride = Mathf.Sin(_walked * StepsPerMeter * Mathf.PI / 2f) * _swing;
            avatar.LeftLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            avatar.RightLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            Quaternion left = Quaternion.Euler(stride * 0.8f, 0f, -4f), right = Quaternion.Euler(-stride * 0.8f, 0f, 4f);
            float hop = 0f;
            if (_party > 0f)
            {
                hop = Mathf.Abs(Mathf.Sin(_beat * 6.5f)) * 0.12f * Mathf.Clamp01(_party);
                left = Quaternion.Euler(0f, 0f, -150f + 14f * Mathf.Sin(_beat * 13f));
                right = Quaternion.Euler(0f, 0f, 150f + 14f * Mathf.Sin(_beat * 13f + 1f));
            }
            else if (_wave > 0f) right = Quaternion.Euler(0f, 0f, 142f + 16f * Mathf.Sin(_beat * 11f));
            avatar.LeftArm.localRotation = Quaternion.Slerp(avatar.LeftArm.localRotation, left, blend);
            avatar.RightArm.localRotation = Quaternion.Slerp(avatar.RightArm.localRotation, right, blend);
            Vector3 place = body.position;
            place.y = home.position.y + hop;
            body.position = place;

            Quaternion look = Quaternion.Euler(3f * Mathf.Sin(_beat * 0.9f), 5f * Mathf.Sin(_beat * 0.6f), 0f);
            if (sees && !isBusy && !isWalking)
            {
                Vector3 towards = body.InverseTransformDirection(eyes.position - avatar.Skull.position);
                look = Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(towards.y, new Vector2(towards.x, towards.z).magnitude) * Mathf.Rad2Deg, -25f, 25f), Mathf.Clamp(Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg, -70f, 70f), 0f);
            }
            avatar.Skull.localRotation = Quaternion.Slerp(avatar.Skull.localRotation, look, blend);
        }
    }
}
