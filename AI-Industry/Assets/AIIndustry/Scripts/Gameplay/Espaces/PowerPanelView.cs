using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Rangée de voyants du tableau électrique : plus on consomme, plus elle se remplit. Tout clignote en rouge en surcharge.</summary>
    public sealed class PowerPanelView : EnergyView
    {
        private const float RefreshSeconds = 0.2f, HighRatio = 0.75f;

        [Tooltip("De gauche à droite.")]
        [SerializeField] private Renderer[] segments = Array.Empty<Renderer>();
        [SerializeField] private Material off;
        [SerializeField] private Material normal;
        [SerializeField] private Material high;
        [SerializeField] private Material overload;

        private IReadOnlyPlayerEnergy _energy;
        private float _wait;
        private bool _blink;

        /// <summary>Nombre de voyants allumés.</summary>
        public int LitCount { get; private set; }

        public override void Bind(SpaceContext context)
        {
            _energy = context.Profile.Energy;
            Show();
        }

        private void Update()
        {
            if (_energy == null || (_wait -= Time.deltaTime) > 0f) return;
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
        }
    }
}
