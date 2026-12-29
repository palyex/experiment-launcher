using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Mouette qui tourne au-dessus de l'eau : elle bat des ailes, puis plane un moment.</summary>
    public sealed class Seagull : MonoBehaviour
    {
        [SerializeField] private Transform left, right;
        [Tooltip("Rayon du cercle, en mètres.")]
        [SerializeField] private float radius = 24f;
        [Tooltip("Mètres par seconde.")]
        [SerializeField] private float speed = 7f;

        private Vector3 _middle;
        private float _phase;

        private void Awake()
        {
            _middle = transform.position;
            _phase = Mathf.Repeat(_middle.x * 0.37f + _middle.z * 0.71f, 6.28f);
        }

        private void Update()
        {
            float t = Time.time, angle = _phase + t * speed / radius, sway = Mathf.Sin(t * 0.21f + _phase);
            var place = new Vector3(Mathf.Cos(angle) * radius * (1f + 0.25f * sway), Mathf.Sin(t * 0.33f + _phase) * 2.4f, Mathf.Sin(angle) * radius);
            Vector3 before = transform.position, now = _middle + place;
            Vector3 way = now - before;
            transform.position = now;
            if (way.sqrMagnitude > 1e-6f && Time.deltaTime > 0f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, 22f), 1f - Mathf.Exp(-3f * Time.deltaTime));
            float effort = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.35f, Mathf.Sin(t * 0.52f + _phase * 3f)));
            float beat = Mathf.Lerp(7f, Mathf.Sin(t * 10.5f + _phase) * 32f + 4f, effort);
            left.localRotation = Quaternion.Euler(0f, 0f, -beat);
            right.localRotation = Quaternion.Euler(0f, 0f, beat);
        }
    }
}
