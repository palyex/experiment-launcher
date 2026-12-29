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

        [Tooltip("Porte du coffret, ouverte pendant les travaux.")]
        [SerializeField] private Transform cover;
        [Tooltip("Fils sortis du coffret pendant les travaux.")]
        [SerializeField] private GameObject wires;
        [Tooltip("Un voyant par palier de puissance installé.")]
        [SerializeField] private Renderer[] levels = Array.Empty<Renderer>();
        [SerializeField] private Material levelOn;

        private const float CoverAngle = 108f, CountSeconds = 3.5f, ReadSeconds = 5f;

        private IReadOnlyPlayerEnergy _energy;
        private float _wait, _beat, _work = -1f, _swing, _count = -1f;
        private int _capacity, _from;
        private bool _blink;

        /// <summary>Vrai tant que l'électricien a les mains dedans.</summary>
        public bool IsOpen => _work >= 0f;

        /// <summary>Nombre de voyants allumés.</summary>
        public int LitCount { get; private set; }

        /// <summary>Watts écrits sur l'écran du compteur.</summary>
        public int ShownWatts { get; private set; } = -1;

        public override void Bind(SpaceContext context)
        {
            _energy = context.Profile.Energy;
            _capacity = _energy.Capacity;
            wires.SetActive(false);
            Show();
        }

        private void Update()
        {
            if (_energy == null) return;
            _swing = Mathf.MoveTowards(_swing, _work > 0.02f && _work < 0.985f ? 1f : 0f, Time.deltaTime * 1.1f);
            cover.localRotation = Quaternion.Euler(0f, CoverAngle * Mathf.SmoothStep(0f, 1f, _swing), 0f);
            if (_energy.Capacity != _capacity)
            {
                (_from, _capacity, _count, _wait) = (_capacity, _energy.Capacity, 0f, 0f);
            }
            if (_count >= 0f && (_count += Time.deltaTime) > CountSeconds + ReadSeconds) _count = -1f;
            // Une impulsion toutes les 2 secondes à 100 W, dix par seconde au plus.
            _beat += Time.deltaTime * Mathf.Min(10f, _energy.WattsUsed / 200f);
            pulse.sharedMaterial = _energy.WattsUsed > 0 && Mathf.Repeat(_beat, 1f) < 0.35f ? overload : off;
            if ((_wait -= Time.deltaTime) > 0f) return;
            _wait = _count >= 0f || _work > 0.12f ? 0.06f : RefreshSeconds;
            Show();
        }

        /// <summary>L'électricien y travaille. Le compteur montre ses essais ; le courant, lui, reste.</summary>
        /// <param name="share">Avancement, de 0 à 1.</param>
        public void Work(float share)
        {
            _work = share;
            wires.SetActive(share > 0.16f && share < 0.9f);
        }

        public void Finish()
        {
            _work = -1f;
            wires.SetActive(false);
        }

        private void Show()
        {
            _blink = !_blink;
            float ratio = _energy.WattsUsed / (float)_energy.Capacity;
            LitCount = _energy.WattsUsed == 0 ? 0 : _energy.IsOverloaded ? _blink ? segments.Length : 0 : Mathf.Clamp(Mathf.RoundToInt(ratio * segments.Length), 1, segments.Length);
            for (int i = 0; i < segments.Length; i++)
                segments[i].sharedMaterial = i >= LitCount ? off : _energy.IsOverloaded ? overload : i >= segments.Length * HighRatio ? high : normal;
            for (int i = 0; i < levels.Length; i++) levels[i].sharedMaterial = i < _energy.Plan || i == _energy.Plan && (_work < 0f || _blink) ? levelOn : off;
            if (_count >= 0f)
            {
                // La nouvelle puissance monte sous les yeux du joueur, puis reste affichée un instant.
                Write(Mathf.RoundToInt(Mathf.Lerp(_from, _capacity, Mathf.SmoothStep(0f, 1f, _count / CountSeconds)) / 10f) * 10);
                Chase(Mathf.Clamp01(_count / CountSeconds) * segments.Length, segments.Length);
            }
            else if (_work > 0.12f && _work < 0.96f) Test();
            else Write(_energy.WattsUsed);
        }

        /// <summary>Compteur ouvert : l'écran s'éteint, redémarre, défile, puis se règle.</summary>
        private void Test()
        {
            float time = Time.time;
            if (_work < 0.2f) Write(_blink ? _energy.WattsUsed : -1);
            else if (_work < 0.42f) Write(Mathf.Repeat(time, 3.2f) < 1.1f ? -1 : 88888);
            else if (_work < 0.72f) Write(Mathf.FloorToInt(Mathf.PerlinNoise(time * 1.7f, 3f) * 9000f + 500f));
            else Write(Mathf.Repeat(time, 1.6f) < 0.8f ? _energy.Capacity : 230);
            float head = Mathf.PingPong(time * 11f, segments.Length - 1);
            Chase(head + 1.5f, 3f);
        }

        /// <summary>Allume une suite de voyants qui finit à cet endroit.</summary>
        private void Chase(float end, float length)
        {
            for (int i = 0; i < segments.Length; i++) segments[i].sharedMaterial = i < end && i >= end - length ? i >= segments.Length * HighRatio ? high : normal : off;
        }

        /// <summary>Écrit ce nombre à l'écran, ou l'éteint s'il est négatif.</summary>
        private void Write(int watts)
        {
            if (ShownWatts == watts) return;
            ShownWatts = watts;
            int rest = Mathf.Clamp(watts, 0, 99999);
            for (int i = digits.Length - 1; i >= 0; i--, rest /= 10)
                digits[i].sharedMesh = watts >= 0 && (rest > 0 || i == digits.Length - 1) ? glyphs[rest % 10] : null; // pas de zéros devant
        }
    }
}
