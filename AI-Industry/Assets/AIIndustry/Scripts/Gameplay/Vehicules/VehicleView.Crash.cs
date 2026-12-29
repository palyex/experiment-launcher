using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Gros chocs. Au-delà d'une certaine force, le véhicule n'est plus conduit : la physique le prend, il se cabre, pivote, bascule,
    /// parfois part en tonneau, puis il est remis sur ses roues là où il s'est arrêté. Il est cabossé mais roule toujours.
    /// </summary>
    public sealed partial class VehicleView
    {
        private const float WildCrash = 10.5f, TumbleSeconds = 1.1f, LongestTumble = 5f, RightingSeconds = 0.9f;

        private Rigidbody _wild;
        private Vector3 _boxCenter, _boxSize, _rightedFrom, _rightedTo;
        private Quaternion _turnedFrom, _turnedTo;
        private float _tumble = -1f, _righting = -1f;

        /// <summary>Un choc vient de se produire quelque part : où, dans quel sens volent les éclats, avec quelle force, et sur quoi.</summary>
        public static event Action<Vector3, Vector3, float, Transform> Crashed;

        internal static void ReportCrash(Vector3 point, Vector3 away, float strength, Transform vehicle) => Crashed?.Invoke(point, away, strength, vehicle);

        /// <summary>Vrai pendant qu'il vole, roule sur lui-même ou se redresse : le conducteur ne peut que s'accrocher.</summary>
        public bool IsTumbling => _tumble >= 0f || _righting >= 0f;

        /// <summary>Vrai si un choc de cette force l'arrache à son conducteur.</summary>
        private bool IsWild(float strength) => strength >= WildCrash && !floats && _tumble < 0f;

        /// <param name="velocity">Vitesse juste après le choc.</param>
        /// <param name="push">Poussée reçue au point du choc, en mètres par seconde.</param>
        private void Tumble(Vector3 velocity, Vector3 push, Vector3 point)
        {
            BoxCollider box = Box;
            (_boxCenter, _boxSize) = (box.center, box.size);
            // Il repose sur cette boîte : elle descend jusqu'aux roues, sinon il s'enfoncerait dans la route.
            float top = box.center.y + box.size.y / 2f;
            (box.center, box.size) = (new Vector3(box.center.x, top / 2f + 0.02f, box.center.z), new Vector3(box.size.x, top - 0.04f, box.size.z));
            _wild = GetComponent<Rigidbody>();
            _wild.isKinematic = false;
            _wild.useGravity = true;
            _wild.mass = 1200f;
            _wild.linearDamping = 0.12f;
            _wild.angularDamping = 0.55f;
            _wild.interpolation = RigidbodyInterpolation.Interpolate;
            _wild.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _wild.centerOfMass = new Vector3(0f, top * 0.32f, 0f);
            _wild.linearVelocity = velocity + Vector3.up * Mathf.Min(2.6f, push.magnitude * 0.11f);
            Vector3 arm = point - transform.TransformPoint(_wild.centerOfMass);
            // L'avant s'arrête, l'arrière continue : il se soulève et l'ensemble pivote autour du point touché.
            _wild.angularVelocity = Vector3.ClampMagnitude(Vector3.Cross(arm, push) * 0.085f + Vector3.Cross(Vector3.up, -push).normalized * Mathf.Min(1.6f, push.magnitude * 0.06f), 5f);
            _tumble = 0f;
            _righting = -1f;
            _slip = _turnRate = _kick = 0f;
            _shove = Vector3.zero;
        }

        /// <summary>Vrai tant que la physique ou le redressement décident de sa place.</summary>
        private bool TumbleOn(float seconds)
        {
            if (_tumble >= 0f)
            {
                _tumble += seconds;
                _speed = Vector3.Dot(_wild.linearVelocity, transform.forward);
                bool isStill = _wild.linearVelocity.sqrMagnitude < 0.5f && _wild.angularVelocity.sqrMagnitude < 0.3f, isLost = transform.position.y < -60f;
                if (_tumble < TumbleSeconds || !isStill && !isLost && _tumble < LongestTumble) return true;
                Untangle();
                return true;
            }
            if (_righting < 0f) return false;
            _righting = Mathf.Min(1f, _righting + seconds / RightingSeconds);
            float share = Mathf.SmoothStep(0f, 1f, _righting);
            Vector3 place = Vector3.Lerp(_rightedFrom, _rightedTo, share) + Vector3.up * (Mathf.Sin(share * Mathf.PI) * 0.35f * Mathf.InverseLerp(10f, 90f, Quaternion.Angle(_turnedFrom, _turnedTo)));
            transform.SetPositionAndRotation(place, Quaternion.Slerp(_turnedFrom, _turnedTo, share));
            if (_righting < 1f) return true;
            _righting = -1f;
            PlaceAt(PushOut(_rightedTo, _turnedTo), _turnedTo.eulerAngles.y);
            return false;
        }

        /// <summary>Rend le véhicule à son conducteur : il se repose sur ses quatre roues.</summary>
        private void Untangle()
        {
            (_rightedFrom, _turnedFrom) = (transform.position, transform.rotation);
            ReleaseBody();
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.04f) forward = Vector3.ProjectOnPlane(transform.up, Vector3.up); // debout sur le capot
            _turnedTo = Quaternion.LookRotation(forward.sqrMagnitude > 0.001f ? forward : Vector3.forward);
            Vector3 middle = transform.TransformPoint(Box.center);
            _rightedTo = new Vector3(middle.x, middle.y, middle.z);
            bool isGrounded = Physics.Raycast(middle + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider != Box;
            foreach (RaycastHit other in Physics.RaycastAll(middle + Vector3.up * 1.2f, Vector3.down, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (other.collider == Box || other.collider.attachedRigidbody != null || other.normal.y < 0.5f || other.point.y > middle.y + 0.2f) continue;
                if (isGrounded && hit.collider != Box && hit.point.y >= other.point.y) continue;
                (hit, isGrounded) = (other, true);
            }
            _rightedTo.y = isGrounded ? hit.point.y : middle.y - Box.size.y / 2f;
            _tumble = -1f;
            _righting = 0f;
            _speed = _lastSpeed = 0f;
        }

        private void ReleaseBody()
        {
            if (_wild == null) return;
            _wild.interpolation = RigidbodyInterpolation.None;
            _wild.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _wild.isKinematic = true;
            _wild.useGravity = false;
            _wild = null;
            (Box.center, Box.size) = (_boxCenter, _boxSize);
        }

        /// <summary>Replacé ailleurs au milieu d'un choc : tout s'arrête.</summary>
        private void StopTumbling()
        {
            ReleaseBody();
            _tumble = _righting = -1f;
        }

        /// <summary>Un second choc pendant qu'il vole : la tôle s'enfonce encore, et des éclats partent.</summary>
        private void OnCollisionEnter(Collision collision)
        {
            if (_tumble < 0.05f || collision.contactCount == 0) return;
            float strength = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
            if (strength < 3f) return;
            ContactPoint contact = collision.GetContact(0);
            if (sheets != null) sheets.Dent(contact.point, contact.normal, strength);
            Breakable decor = collision.collider.GetComponentInParent<Breakable>();
            if (decor != null && !decor.IsBroken && !decor.Resists(strength)) decor.Break(-collision.relativeVelocity, contact.point);
            ReportCrash(contact.point, contact.normal, strength, transform);
            Bump(strength * 0.6f);
        }
    }
}
