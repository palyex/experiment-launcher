using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Compteur électrique : l'écran donne les watts, une rangée de voyants se remplit avec la consommation (tout clignote en rouge
    /// en surcharge) et une petite lampe bat de plus en plus vite.
    /// </summary>
    public sealed class PowerPanelView : EnergyView
    {
        private const float RefreshSeconds = 0.2f, HighRatio = 0.75f;

        [Tooltip("De gauche à droite.")]
        [SerializeField] private Renderer[] segments = Array.Empty<Renderer>();
        [SerializeField] private Material off;
        [SerializeField] private Material normal;
        [SerializeField] private Material high;
        [SerializeField] private Material overload;

        [Tooltip("Chiffres de l'écran, de gauche à droite.")]
        [SerializeField] private MeshFilter[] digits = Array.Empty<MeshFilter>();
        [Tooltip("Formes des chiffres 0 à 9.")]
        [SerializeField] private Mesh[] glyphs = Array.Empty<Mesh>();
        [Tooltip("Lampe qui bat à chaque unité consommée.")]
        [SerializeField] private Renderer pulse;

        private IReadOnlyPlayerEnergy _energy;
        private float _wait, _beat;
        private bool _blink;

        /// <summary>Nombre de voyants allumés.</summary>
        public int LitCount { get; private set; }

        /// <summary>Watts écrits sur l'écran du compteur.</summary>
        public int ShownWatts { get; private set; } = -1;

        public override void Bind(SpaceContext context)
        {
            _energy = context.Profile.Energy;
            Show();
        }

        private void Update()
        {
            if (_energy == null) return;
            // Une impulsion toutes les 2 secondes à 100 W, dix par seconde au plus.
            _beat += Time.deltaTime * Mathf.Min(10f, _energy.WattsUsed / 200f);
            pulse.sharedMaterial = _energy.WattsUsed > 0 && Mathf.Repeat(_beat, 1f) < 0.35f ? overload : off;
            if ((_wait -= Time.deltaTime) > 0f) return;
            _wait = RefreshSeconds;
            Show();
        }

        private void Show()
        {
            _blink = !_blink;
            float ratio = _energy.WattsUsed / (float)_energy.Capacity;
            LitCount = _energy.WattsUsed == 0 ? 0 : _energy.IsOverloaded ? _blink ? segments.Length : 0 : Mathf.Clamp(Mathf.RoundToInt(ratio * segments.Length), 1, segments.Length);
            for (int i = 0; i < segments.Length; i++)
                segments[i].sharedMaterial = i >= LitCount ? off : _energy.IsOverloaded ? overload : i >= segments.Length * HighRatio ? high : normal;
            if (ShownWatts == _energy.WattsUsed) return;
            ShownWatts = _energy.WattsUsed;
            int rest = Mathf.Clamp(ShownWatts, 0, 99999);
            for (int i = digits.Length - 1; i >= 0; i--, rest /= 10)
                digits[i].sharedMesh = rest > 0 || i == digits.Length - 1 ? glyphs[rest % 10] : null; // pas de zéros devant
        }
    }
}
