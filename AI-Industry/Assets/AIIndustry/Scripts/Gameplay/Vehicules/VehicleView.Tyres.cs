using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Pneus qui crissent et laissent leur trace quand ils glissent. Rien sur la neige, ni pour un bateau ou des chenilles.</summary>
    public sealed partial class VehicleView
    {
        private const float QuietSlip = 1.1f, LoudSlip = 5f;

        [Tooltip("Crissement des pneus. Vide pour un bateau ou des chenilles.")]
        [SerializeField] private AudioSource tyres;
        [Tooltip("Traces laissées par les roues arrière.")]
        [SerializeField] private TrailRenderer[] marks = System.Array.Empty<TrailRenderer>();

        private float _squeal, _strain;

        /// <summary>À quel point les pneus glissent, de 0 à 1.</summary>
        public float Squeal => _squeal;

        private void Screech(float seconds)
        {
            if (tyres == null) return;
            float pace = Mathf.Abs(_speed), slipping = Mathf.InverseLerp(QuietSlip, LoudSlip, Mathf.Abs(_slip));
            bool isLocked = IsBraked && pace > 3f;
            float wanted = !IsHere || !IsDriven || IsTumbling || _isOnSnow || pace < 2.5f && Mathf.Abs(_slip) < 1f ? 0f : Mathf.Max(slipping, isLocked ? Mathf.InverseLerp(2f, 12f, pace) : 0f, _strain * Mathf.InverseLerp(7f, 15f, pace) * 0.6f);
            _squeal = Mathf.MoveTowards(_squeal, wanted, seconds * (wanted > _squeal ? 7f : 4f));
            tyres.volume = _squeal * 0.42f * LocalPreferences.MachinesLevel;
            tyres.pitch = Mathf.Lerp(0.88f, 1.12f, Mathf.InverseLerp(4f, 24f, pace));
            if (_squeal > 0.02f && !tyres.isPlaying) tyres.Play();
            else if (_squeal <= 0.02f && tyres.isPlaying) tyres.Stop();
            foreach (TrailRenderer mark in marks) mark.emitting = _squeal > 0.35f;
        }

        /// <summary>Déplacé d'un coup : ses traces ne traversent pas la ville.</summary>
        private void WipeMarks()
        {
            foreach (TrailRenderer mark in marks)
            {
                mark.emitting = false;
                mark.Clear();
            }
        }
    }
}
