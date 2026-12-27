using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Appareil déjà en place dans la chambre, qui n'apparaît qu'une fois acheté.</summary>
    public sealed class EquipmentView : EnergyView
    {
        [SerializeField] private Equipment equipment;

        private SpaceContext _context;

        public override void Bind(SpaceContext context)
        {
            _context = context;
            _context.Gateway.EnergyChanged += OnEnergyChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_context != null) _context.Gateway.EnergyChanged -= OnEnergyChanged;
        }

        private void OnEnergyChanged(EnergyChanged change)
        {
            if (change.Owner == _context.Owner && change.Change == EnergyChange.Installed) Refresh();
        }

        private void Refresh() => gameObject.SetActive(_context.Profile.Energy.Owns(equipment));
    }
}
