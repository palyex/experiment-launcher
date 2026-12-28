using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Membre de l'équipe à l'atelier : il monte, attend, ou part livrer. On peut lui parler.</summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class EmployeeView : Interactable
    {
        private const float Pace = 1.35f, StepsPerMeter = 2.5f, TalkSeconds = 3.5f;

        private static readonly Dictionary<string, string[]> s_looks = new Dictionary<string, string[]>
        {
            { "nils", new[] { "tete-bonnet", "haut-sweat", "bas-jean" } }, { "awa", new[] { "yeux-rondes", "haut-pull", "bas-noir" } }, { "lucien", new[] { "yeux-rondes", "haut-pull", "bas-beige" } },
            { "mika", new[] { "tete-casque-audio", "haut-sweat", "bas-noir" } }, { "tess", new[] { "tete-bonnet", "haut-pull", "bas-jean", "dos-sac", "pieds-bottes" } },
            { "omar", new[] { "haut-sweat", "bas-gris", "dos-sac", "pieds-bottes" } }, { "frida", new[] { "tete-bonnet", "yeux-ski", "haut-pull", "bas-gris", "pieds-bottes" } }
        };

        [SerializeField] private AvatarView avatar;
        [Tooltip("Là où il tient un PC, devant lui.")]
        [SerializeField] private Transform hands;

        private readonly Dictionary<AvatarSlot, AvatarItem> _clothes = new Dictionary<AvatarSlot, AvatarItem>();
        private WorkshopView _workshop;
        private float _step, _swing, _talk, _wave, _work, _carry;
        private bool _hasPlace;

        public EmployeeDefinition Definition { get; private set; }
        public Transform Hands => hands;
        public bool IsWalking { get; private set; }
        public override string DisplayName => Definition.Name;
        public override string ActionText => "Parler";

        public void Initialize(EmployeeDefinition definition, WorkshopView workshop)
        {
            Definition = definition;
            _workshop = workshop;
            foreach (AvatarSlot slot in System.Enum.GetValues(typeof(AvatarSlot))) _clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot);
            string[] wanted = s_looks.TryGetValue(definition.Id, out string[] look) ? look : new[] { "haut-pull" };
            foreach (string id in wanted)
                if (AvatarCatalog.All.FirstOrDefault(item => item.Id == id) is AvatarItem piece) _clothes[piece.Slot] = piece;
            int seed = 0;
            foreach (char letter in definition.Id) seed = seed * 31 + letter;
            foreach (AvatarSlot slot in new[] { AvatarSlot.Skin, AvatarSlot.Hair, AvatarSlot.HairColor, AvatarSlot.TopColor })
            {
                AvatarItem[] items = AvatarCatalog.All.Where(item => item.Slot == slot).ToArray();
                _clothes[slot] = items[(seed & 0xffff) % items.Length];
                seed = seed / 7 + 13;
            }
            avatar.Dress(slot => _clothes[slot]);
            SetHighlightRenderers(avatar.GetComponentsInChildren<Renderer>().Where(item => item.gameObject.activeInHierarchy).ToArray());
        }

        public override void Interact(IGameGateway gateway)
        {
            _talk = TalkSeconds;
            _workshop.Say(this);
        }

        public void SetVisible(bool visible)
        {
            avatar.gameObject.SetActive(visible);
            GetComponent<Collider>().enabled = visible;
        }

        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            _hasPlace = true;
        }

        /// <summary>Avance vers cet endroit, puis se tourne comme demandé. Vrai une fois arrivé.</summary>
        public bool WalkTo(Vector3 goal, Quaternion facing, float seconds)
        {
            if (!_hasPlace) PlaceAt(goal, facing);
            Vector3 way = goal - transform.position;
            way.y = 0f;
            IsWalking = way.sqrMagnitude > 0.0009f;
            if (IsWalking)
            {
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(goal.x, transform.position.y, goal.z), Pace * seconds);
                facing = Quaternion.LookRotation(way);
                _step += Pace * seconds * StepsPerMeter * Mathf.PI / 2f;
            }
            else if (_talk > 0f)
            {
                Vector3 towards = _workshop.PlayerPosition - transform.position;
                towards.y = 0f;
                if (towards.sqrMagnitude > 0.01f) facing = Quaternion.LookRotation(towards);
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 300f * seconds);
            return !IsWalking;
        }

        /// <summary>Anime ses bras et ses jambes.</summary>
        public void Animate(bool isWorking, bool isCarrying, float seconds)
        {
            float blend = 1f - Mathf.Exp(-9f * seconds);
            _talk = Mathf.Max(0f, _talk - seconds);
            _swing = Mathf.Lerp(_swing, IsWalking ? 26f : 0f, blend);
            _wave = Mathf.Lerp(_wave, _talk > TalkSeconds - 1.6f && !isCarrying ? 1f : 0f, blend);
            _work = Mathf.Lerp(_work, isWorking && _talk <= 0f ? 1f : 0f, blend);
            _carry = Mathf.Lerp(_carry, isCarrying ? 1f : 0f, blend);
            float stride = Mathf.Sin(_step) * _swing, time = Time.time + Definition.Name.Length;
            avatar.LeftLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            avatar.RightLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            Quaternion Arm(float side)
            {
                Quaternion rest = Quaternion.Euler(side * stride * 0.8f, 0f, side * -4f);
                Quaternion busy = Quaternion.Euler(-58f + 13f * Mathf.Sin(time * 3.1f + side), side * -9f + 7f * Mathf.Sin(time * 2.3f + side * 2f), 0f);
                return Quaternion.Slerp(Quaternion.Slerp(rest, busy, _work), Quaternion.Euler(-66f, side * -8f, 0f), _carry);
            }
            avatar.LeftArm.localRotation = Arm(1f);
            avatar.RightArm.localRotation = Quaternion.Slerp(Arm(-1f), Quaternion.Euler(0f, 0f, 142f + 16f * Mathf.Sin(Time.time * 11f)), _wave);
            avatar.Skull.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 12f * Mathf.Sin(time * 0.45f), 0f), Quaternion.Euler(16f, 5f * Mathf.Sin(time * 0.9f), 0f), _work);
        }
    }
}
