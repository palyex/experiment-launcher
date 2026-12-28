using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce qui récompense chaque geste du montage : éclats, lueur et onde quand une pièce s'enclenche, confettis quand le PC est complet, vague de lumière au démarrage.</summary>
    public sealed class AssemblySparkle : MonoBehaviour
    {
        /// <summary>Un anneau de lumière qui s'élargit et s'efface.</summary>
        private struct Wave
        {
            public float Time, Seconds, From, To;
            public Color Color;
        }

        private const float FadeSeconds = 0.4f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        // Plus clairs que le blanc : ils rayonnent un peu.
        private static readonly Color Gold = new Color(2.6f, 1.9f, 0.9f, 0.7f), Ice = new Color(0.7f, 1.9f, 2.9f, 0.75f);

        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem confetti;
        [SerializeField] private Light glow;
        [SerializeField] private float glowIntensity = 0.45f;
        [Tooltip("Anneaux de 1 m de rayon, à plat, face à +Y. Ils servent à tour de rôle.")]
        [SerializeField] private Renderer[] rings = Array.Empty<Renderer>();

        private Wave[] _waves;
        private int _next;
        private float _left;
        private float _strength;
        private MaterialPropertyBlock _tint;

        /// <param name="position">Là où jaillissent les éclats.</param>
        /// <param name="wave">Centre de l'onde.</param>
        /// <param name="strength">De 0 à 1.</param>
        public void Burst(Vector3 position, Vector3 wave, Vector3 up, float strength)
        {
            Flash(position, up, strength, 5f + 16f * strength);
            Ring(wave, up, 0.03f, 0.1f + 0.16f * strength, 0.32f + 0.12f * strength, Gold);
        }

        /// <summary>Une vis arrive au bout : à peine quelques éclats.</summary>
        public void Tick(Vector3 position, Vector3 up) => Flash(position, up, 0.18f, 4f);

        /// <summary>Le bouquet final : le PC est complet.</summary>
        public void Celebrate(Vector3 center, Vector3 floor)
        {
            Flash(center, Vector3.up, 3f, 60f);
            Ring(floor, Vector3.up, 0.15f, 1.1f, 0.75f, Gold);
            Ring(center, Vector3.up, 0.1f, 0.7f, 0.55f, Ice);
            confetti.transform.SetPositionAndRotation(center + Vector3.up * 0.25f, Quaternion.LookRotation(Vector3.up));
            confetti.Emit(130);
        }

        /// <summary>Le courant arrive : une vague de lumière part du pied de la machine.</summary>
        public void PowerOn(Vector3 floor)
        {
            Ring(floor, Vector3.up, 0.12f, 0.95f, 0.7f, Ice);
            Ring(floor + Vector3.up * 0.01f, Vector3.up, 0.05f, 0.55f, 0.95f, Ice);
        }

        private void Flash(Vector3 position, Vector3 up, float strength, float count)
        {
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(up));
            sparks.Emit(Mathf.RoundToInt(count));
            glow.enabled = true;
            _strength = strength;
            _left = 1f;
        }

        private void Ring(Vector3 position, Vector3 normal, float from, float to, float seconds, Color color)
        {
            Renderer ring = rings[_next];
            ring.transform.SetPositionAndRotation(position + normal * 0.012f, Quaternion.FromToRotation(Vector3.up, normal));
            _waves[_next] = new Wave { Seconds = seconds, From = from, To = to, Color = color };
            ring.gameObject.SetActive(true);
            Draw(_next);
            _next = (_next + 1) % rings.Length;
        }

        private void Awake()
        {
            glow.enabled = false;
            _waves = new Wave[rings.Length];
            _tint = new MaterialPropertyBlock();
            foreach (Renderer ring in rings)
            {
                ring.transform.SetParent(transform.parent, true); // l'onde reste où elle est née
                ring.gameObject.SetActive(false);
            }
            confetti.transform.SetParent(transform.parent, true);
        }

        private void Update()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                if (!rings[i].gameObject.activeSelf) continue;
                _waves[i].Time += Time.deltaTime / _waves[i].Seconds;
                if (_waves[i].Time >= 1f) rings[i].gameObject.SetActive(false);
                else Draw(i);
            }
            if (_left <= 0f) return;
            _left -= Time.deltaTime / FadeSeconds;
            glow.intensity = glowIntensity * _strength * Mathf.Max(0f, _left) * _left;
            if (_left <= 0f) glow.enabled = false;
        }

        private void Draw(int index)
        {
            Wave wave = _waves[index];
            float rest = 1f - wave.Time, radius = Mathf.Lerp(wave.To, wave.From, rest * rest * rest);
            rings[index].transform.localScale = new Vector3(radius, 1f, radius);
            Color color = wave.Color;
            color.a *= rest * rest;
            _tint.SetColor(BaseColor, color);
            rings[index].SetPropertyBlock(_tint);
        }
    }
}
