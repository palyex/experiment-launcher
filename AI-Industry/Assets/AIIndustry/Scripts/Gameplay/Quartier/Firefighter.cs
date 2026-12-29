using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Pompier : il descend du camion, court jusqu'à sa place, arrose ou tient le tuyau, puis remonte.</summary>
    public sealed class Firefighter : MonoBehaviour
    {
        private const float RunSpeed = 2.9f, StepsPerMeter = 2.1f, StepUp = 1.6f;
        private static readonly RaycastHit[] s_ground = new RaycastHit[8];

        [SerializeField] private AvatarView avatar;
        [SerializeField] private ProductModel coat;
        [SerializeField] private ProductModel helmet;
        [SerializeField] private string skin = "peau-jaune";
        [Tooltip("Lance tenue à deux mains. Vide pour celui qui tient le tuyau.")]
        [SerializeField] private Transform nozzle;
        [Tooltip("Eau qui sort de la lance.")]
        [SerializeField] private ParticleSystem jet;
        [SerializeField] private LoopFader hiss;

        private Vector3 _goal, _face;
        private float _walked, _swing;
        private bool _isDressed;

        public bool IsOut => gameObject.activeSelf;
        public bool IsThere { get; private set; }

        /// <summary>Où le tuyau le rejoint.</summary>
        internal Vector3 Grip => nozzle != null && nozzle.gameObject.activeSelf ? nozzle.TransformPoint(0f, 0f, -0.28f) : transform.TransformPoint(0.16f, 0.72f, 0.3f);

        internal void GetOut(Vector3 door)
        {
            gameObject.SetActive(true);
            if (!_isDressed) Dress();
            transform.position = new Vector3(door.x, GroundAt(door), door.z);
            Spray(Vector3.zero, false);
            IsThere = false;
        }

        internal void GetIn()
        {
            Spray(Vector3.zero, false);
            gameObject.SetActive(false);
        }

        /// <param name="face">Ce qu'il regarde une fois arrivé.</param>
        internal void GoTo(Vector3 place, Vector3 face)
        {
            (_goal, _face) = (place, face);
            IsThere = false;
        }

        private void Dress()
        {
            _isDressed = true;
            var clothes = new Dictionary<AvatarSlot, AvatarItem>();
            foreach (AvatarSlot slot in Enum.GetValues(typeof(AvatarSlot))) clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot);
            foreach (string id in new[] { skin, "bas-noir", "pieds-bottes" })
                if (AvatarCatalog.All.FirstOrDefault(item => item.Id == id) is AvatarItem piece) clothes[piece.Slot] = piece;
            avatar.Dress(slot => clothes[slot]);
            avatar.WearUniform(coat, helmet);
        }

        internal void Walk(float seconds)
        {
            if (!IsOut) return;
            Vector3 towards = _goal - transform.position;
            towards.y = 0f;
            float left = towards.magnitude, moved = Mathf.Min(left, RunSpeed * seconds);
            IsThere = left < 0.05f;
            Vector3 place = transform.position + (left > 0.001f ? towards / left * moved : Vector3.zero), look = IsThere ? _face - place : towards;
            place.y = Mathf.Lerp(place.y, GroundAt(place), 1f - Mathf.Exp(-14f * seconds));
            look.y = 0f;
            transform.SetPositionAndRotation(place, look.sqrMagnitude > 0.001f ? Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 460f * seconds) : transform.rotation);

            _walked += moved;
            float blend = 1f - Mathf.Exp(-10f * seconds);
            _swing = Mathf.Lerp(_swing, IsThere ? 0f : 34f, blend);
            float stride = Mathf.Sin(_walked * StepsPerMeter * Mathf.PI / 2f) * _swing;
            bool holds = nozzle != null || IsThere;
            // Bien campé, un pied devant : une lance pousse fort vers l'arrière.
            float brace = IsThere ? 13f : 0f;
            avatar.LeftLeg.localRotation = Quaternion.Slerp(avatar.LeftLeg.localRotation, Quaternion.Euler(-stride - brace, 0f, 0f), blend);
            avatar.RightLeg.localRotation = Quaternion.Slerp(avatar.RightLeg.localRotation, Quaternion.Euler(stride + brace, 0f, 0f), blend);
            float shake = IsThere && jet != null && jet.isEmitting ? 1.3f * Mathf.Sin(Time.time * 27f) : 0f;
            Quaternion leftArm = holds ? Quaternion.Euler(-66f + shake, 30f, 0f) : Quaternion.Euler(stride * 0.8f, 0f, -4f), rightArm = holds ? Quaternion.Euler(-52f + shake, -26f, 0f) : Quaternion.Euler(-stride * 0.8f, 0f, 4f);
            avatar.LeftArm.localRotation = Quaternion.Slerp(avatar.LeftArm.localRotation, leftArm, blend);
            avatar.RightArm.localRotation = Quaternion.Slerp(avatar.RightArm.localRotation, rightArm, blend);
        }

        /// <summary>Ouvre ou ferme la lance.</summary>
        /// <param name="target">Point visé.</param>
        internal void Spray(Vector3 target, bool isOn)
        {
            if (nozzle == null) return;
            ParticleSystem.EmissionModule emission = jet.emission;
            emission.enabled = isOn;
            if (hiss.IsActive != isOn) hiss.SetActive(isOn);
            if (!isOn) return;
            if (!jet.isPlaying) jet.Play();
            // L'eau retombe : on vise un peu au-dessus, comme un vrai lancier.
            ParticleSystem.MainModule main = jet.main;
            float speed = main.startSpeed.constant, gravity = -Physics.gravity.y * main.gravityModifier.constant;
            Vector3 towards = target - jet.transform.position;
            float flat = new Vector2(towards.x, towards.z).magnitude, square = speed * speed, root = square * square - gravity * (gravity * flat * flat + 2f * towards.y * square);
            float angle = root > 0f ? Mathf.Atan2(square - Mathf.Sqrt(root), gravity * Mathf.Max(0.1f, flat)) : Mathf.PI / 4f;
            towards.y = 0f;
            float sway = Mathf.Sin(Time.time * 1.7f) * 2.4f;
            nozzle.rotation = Quaternion.LookRotation(towards) * Quaternion.Euler(-angle * Mathf.Rad2Deg + Mathf.Sin(Time.time * 2.3f) * 1.2f, sway, 0f);
        }

        private static float GroundAt(Vector3 place)
        {
            int count = Physics.RaycastNonAlloc(place + Vector3.up * StepUp, Vector3.down, s_ground, 4f, 1, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < count; i++)
                if (s_ground[i].collider.attachedRigidbody == null) best = Mathf.Max(best, s_ground[i].point.y);
            return best > float.MinValue ? best : place.y;
        }
    }
}
