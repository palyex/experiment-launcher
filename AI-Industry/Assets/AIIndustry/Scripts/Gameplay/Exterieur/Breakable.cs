using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Décor qui cède quand un véhicule le percute : clôture, barrière, lampadaire, boîte aux lettres…
    /// Ses morceaux s'envolent, roulent, puis tout est réparé quand plus personne ne regarde. Purement visuel : chaque ordinateur a ses débris.
    /// </summary>
    public sealed class Breakable : MonoBehaviour
    {
        private const float RepairSeconds = 45f, RepairDistance = 30f, MaxPush = 14f;
        private const int IgnoreRaycast = 2; // on ne vise pas un débris

        [Tooltip("Vitesse à partir de laquelle il cède, en mètres par seconde.")]
        [SerializeField, Min(0.5f)] private float strength = 3f;
        [Tooltip("Part de sa vitesse que perd le véhicule.")]
        [SerializeField, Range(0f, 0.9f)] private float cost = 0.12f;
        [Tooltip("Masse de l'ensemble, en kilos.")]
        [SerializeField, Min(0.5f)] private float mass = 12f;

        private readonly List<GameObject> _debris = new List<GameObject>();
        private readonly List<Behaviour> _lights = new List<Behaviour>();
        private Renderer[] _parts;
        private Collider[] _solids;
        private float _broken;

        /// <summary>Un décor vient de céder : lequel, et à quelle vitesse.</summary>
        public static event Action<Breakable, float> Broke;

        public float Cost => cost;
        public bool IsBroken { get; private set; }
        public IReadOnlyList<GameObject> Debris => _debris;

        public bool Resists(float speed) => speed < strength;

        /// <param name="velocity">Vitesse du véhicule qui le percute.</param>
        /// <param name="point">Point du choc.</param>
        public void Break(Vector3 velocity, Vector3 point)
        {
            if (IsBroken) return;
            IsBroken = true;
            _broken = 0f;
            _parts = Array.FindAll(GetComponentsInChildren<Renderer>(), item => item.enabled && item is MeshRenderer);
            _solids = Array.FindAll(GetComponentsInChildren<Collider>(), item => item.enabled);
            foreach (Collider solid in _solids) solid.enabled = false;
            foreach (Light lamp in GetComponentsInChildren<Light>())
            {
                if (!lamp.gameObject.activeSelf) continue;
                lamp.gameObject.SetActive(false); // sa lumière est commandée par la nuit : on éteint l'objet, pas la lampe
                _lights.Add(lamp);
            }
            velocity = Vector3.ClampMagnitude(velocity, MaxPush);
            foreach (Renderer part in _parts)
            {
                _debris.Add(Throw(part, velocity, point, mass / _parts.Length));
                part.enabled = false;
            }
            enabled = true;
            Broke?.Invoke(this, velocity.magnitude);
        }

        /// <summary>Tout redevient comme avant.</summary>
        public void Repair()
        {
            if (!IsBroken) return;
            IsBroken = false;
            foreach (Renderer part in _parts) part.enabled = true;
            foreach (Collider solid in _solids) solid.enabled = true;
            foreach (Behaviour lamp in _lights) lamp.gameObject.SetActive(true);
            foreach (GameObject piece in _debris) Destroy(piece);
            _lights.Clear();
            _debris.Clear();
            enabled = false;
        }

        private static GameObject Throw(Renderer part, Vector3 velocity, Vector3 point, float mass)
        {
            Transform from = part.transform;
            var piece = new GameObject("Debris_" + part.name) { layer = IgnoreRaycast };
            piece.transform.SetPositionAndRotation(from.position, from.rotation);
            piece.transform.localScale = from.lossyScale;
            piece.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
            var look = piece.AddComponent<MeshRenderer>();
            look.sharedMaterials = part.sharedMaterials;
            Bounds box = part.localBounds;
            var solid = piece.AddComponent<BoxCollider>();
            solid.center = box.center;
            solid.size = Vector3.Max(box.size * 0.94f, Vector3.one * 0.03f);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(0.5f, mass);
            body.angularDamping = 0.4f;
            body.maxAngularVelocity = 14f;
            // Le bas reçoit le pare-chocs : le haut part en arrière, et l'ensemble tourne.
            Vector3 middle = part.bounds.center, along = velocity.normalized;
            float speed = velocity.magnitude;
            body.linearVelocity = velocity * UnityEngine.Random.Range(0.75f, 1.1f) + Vector3.up * (1.2f + speed * 0.16f) + Vector3.Cross(Vector3.up, along) * (Vector3.Dot(middle - point, Vector3.Cross(Vector3.up, along)) * 1.4f + UnityEngine.Random.Range(-0.6f, 0.6f));
            body.angularVelocity = Vector3.Cross(along, Vector3.up) * (speed * 0.35f) + UnityEngine.Random.insideUnitSphere * 2.5f;
            return piece;
        }

        private void Awake() => enabled = false;

        private void Update()
        {
            if (!IsBroken) return;
            _broken += Time.deltaTime;
            Camera view = Camera.main;
            if (_broken < RepairSeconds || view != null && (view.transform.position - transform.position).sqrMagnitude < RepairDistance * RepairDistance) return;
            Repair();
        }

        private void OnDestroy()
        {
            foreach (GameObject piece in _debris)
                if (piece != null) Destroy(piece);
        }
    }
}
