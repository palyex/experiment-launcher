using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Canard ou objet qui flotte : il dérive lentement sur l'eau autour de son point de départ.</summary>
    public sealed class FloatingDecor : MonoBehaviour
    {
        [Tooltip("Taille de la promenade, en x et z.")]
        [SerializeField] private Vector2 radius = new Vector2(2f, 1.5f);
        [Tooltip("Mètres par seconde. Négatif : dans l'autre sens.")]
        [SerializeField] private float speed = 0.3f;
        [Tooltip("Décalage, pour que tous ne fassent pas la même chose.")]
        [SerializeField] private float start;

        private Vector3 _center;

        private void Awake() => _center = transform.localPosition;

        private void Update()
        {
            float turn = start + Time.time * speed / Mathf.Max(0.5f, radius.x), away = Mathf.Sin(turn * 0.37f + start) * 0.35f + 0.8f;
            Vector3 before = transform.localPosition;
            var at = _center + new Vector3(Mathf.Cos(turn) * radius.x * away, Mathf.Sin(Time.time * 1.7f + start) * 0.008f, Mathf.Sin(turn * 1.3f) * radius.y * away);
            transform.localPosition = at;
            Vector3 way = at - before;
            way.y = 0f;
            if (way.sqrMagnitude < 1e-8f) return;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.3f + start) * 2.5f), 1f - Mathf.Exp(-3f * Time.deltaTime));
        }
    }
}
