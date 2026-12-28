using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Personnage d'un ami. Sa position arrive une quinzaine de fois par seconde ; il glisse de l'une à l'autre et marche
    /// à la vitesse où il avance vraiment.
    /// </summary>
    public sealed class FriendView : MonoBehaviour
    {
        private const float Smoothing = 12f, TeleportDistance = 4f, StepsPerMeter = 2.5f, MaxSwing = 34f;

        [SerializeField] private HeldItemView heldItem;
        [Tooltip("Tout ce qui se voit, éteint tant qu'on ne sait pas où il est.")]
        [SerializeField] private GameObject look;
        [Tooltip("Là où sont ses yeux. Porte aussi ce qu'il tient.")]
        [SerializeField] private Transform head;
        [SerializeField] private Transform body;
        [SerializeField] private Transform skull;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [Tooltip("Tissu du pull, remplacé par la couleur du joueur.")]
        [SerializeField] private Material sweater;
        [Tooltip("Une couleur par place dans la partie.")]
        [SerializeField] private Material[] sweaters = System.Array.Empty<Material>();

        private IGameGateway _gateway;
        private Vector3 _target;
        private float _targetYaw, _targetPitch, _pitch, _walk, _swing, _carry;
        private bool _hasPose;
        private float _bodyHeight;

        public PlayerId Id { get; private set; }

        /// <summary>Place dans la partie, qui donne sa couleur.</summary>
        public int Rank => RankOf(Id);
        public static int RankOf(PlayerId id) => (int)(id.Value % SharedGame.MaxPlayers);
        public Transform Hands => heldItem.CarryPoint;

        /// <summary>Point au-dessus de la tête, où s'affiche le nom.</summary>
        public Vector3 NamePoint => transform.position + Vector3.up * 1.76f;
        public bool IsVisible { get; private set; } = true;

        public void Initialize(PlayerId id, IGameGateway gateway)
        {
            Id = id;
            _gateway = gateway;
            _bodyHeight = body.localPosition.y;
            heldItem.Initialize(id, gateway);
            foreach (Renderer item in GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = item.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] == sweater) materials[i] = sweaters[Rank % sweaters.Length];
                item.sharedMaterials = materials;
            }
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            if (IsVisible == visible) return;
            IsVisible = visible;
            if (!visible) _hasPose = false;
            look.SetActive(visible);
        }

        public void MoveTo(PlayerPose pose)
        {
            _target = new Vector3(pose.X, pose.Y, pose.Z);
            _targetYaw = pose.Yaw;
            _targetPitch = Mathf.Clamp(pose.Pitch, -80f, 80f);
            if (_hasPose && (transform.position - _target).sqrMagnitude < TeleportDistance * TeleportDistance) return;
            transform.SetPositionAndRotation(_target, Quaternion.Euler(0f, _targetYaw, 0f));
            _hasPose = true;
        }

        private void Update()
        {
            if (!_hasPose || Time.deltaTime <= 0f) return;
            float blend = 1f - Mathf.Exp(-Smoothing * Time.deltaTime);
            Vector3 before = transform.position;
            transform.SetPositionAndRotation(Vector3.Lerp(before, _target, blend), Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), blend));
            _pitch = Mathf.Lerp(_pitch, _targetPitch, blend);
            head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            skull.localRotation = Quaternion.Euler(_pitch * 0.7f, 0f, 0f);

            Vector3 moved = transform.position - before;
            moved.y = 0f;
            float speed = moved.magnitude / Time.deltaTime;
            _walk += moved.magnitude * StepsPerMeter * Mathf.PI / 2f;
            _swing = Mathf.Lerp(_swing, Mathf.Clamp01(speed / 2.4f) * MaxSwing, blend);
            bool isCarrying = _gateway.TryGetProfile(Id, out IReadOnlyPlayerProfile profile) && profile.Hardware.Hands != HandsContent.Empty;
            _carry = Mathf.MoveTowards(_carry, isCarrying ? 1f : 0f, Time.deltaTime * 4f);

            float stride = Mathf.Sin(_walk) * _swing, breath = Mathf.Sin(Time.time * 1.7f);
            leftLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            // Bras le long du corps, ou tendus devant lui quand il porte quelque chose.
            leftArm.localRotation = Quaternion.Slerp(Quaternion.Euler(stride * 0.8f, 0f, -4f - breath), Quaternion.Euler(-68f + _pitch * 0.5f, 12f, 0f), _carry);
            rightArm.localRotation = Quaternion.Slerp(Quaternion.Euler(-stride * 0.8f, 0f, 4f + breath), Quaternion.Euler(-68f + _pitch * 0.5f, -12f, 0f), _carry);
            body.localPosition = new Vector3(0f, _bodyHeight + Mathf.Abs(Mathf.Cos(_walk)) * _swing * 0.0006f, 0f);
        }
    }
}
