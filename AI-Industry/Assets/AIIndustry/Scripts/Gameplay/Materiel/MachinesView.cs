using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Fait apparaître et disparaître les PC du joueur, d'après l'état de la partie.</summary>
    public sealed class MachinesView : HardwareInteractable
    {
        [SerializeField] private MachineView prefab;
        [SerializeField] private MachineView serverPrefab;

        private readonly Dictionary<int, MachineView> _views = new Dictionary<int, MachineView>();
        private Transform _carrier;
        private bool _ready;

        public override bool IsAvailable => false;
        public override string ActionText => "";
        public override void Interact(IGameGateway gateway) { }

        /// <summary>PC que le joueur a ouvert en dernier, par son écran ou par sa fiche.</summary>
        public MachineView Active { get; set; }
        public IEnumerable<MachineView> All => _views.Values;

        /// <summary>Sons des gestes de montage, au moment du contact.</summary>
        public event Action<SoundId, Vector3, float> SoundEmitted;

        public MachineView Find(int computerId) => _views.TryGetValue(computerId, out MachineView view) ? view : null;

        /// <summary>Mains du joueur : les pièces en partent, et le PC s'y accroche quand on le déplace. À donner avant de relier le local.</summary>
        public void SetCarrier(Transform carrier) => _carrier = carrier;

        public override void Refresh()
        {
            foreach (int id in _views.Keys.Where(id => Hardware.FindComputer(id) == null).ToArray())
            {
                Destroy(_views[id].gameObject);
                _views.Remove(id);
            }
            int running = Hardware.Computers.Count(computer => computer.Build.IsRunning);
            foreach (IReadOnlyComputer computer in Hardware.Computers)
            {
                if (_views.TryGetValue(computer.Id, out MachineView view)) view.Refresh();
                else
                {
                    view = Instantiate(computer.Build.IsServer ? serverPrefab : prefab, transform, false);
                    view.SoundEmitted += (sound, position, pitch) => SoundEmitted?.Invoke(sound, position, pitch);
                    _views.Add(computer.Id, view);
                    view.Attach(Context, computer, _carrier, _ready);
                }
                view.SetFanLevel(1f / Mathf.Sqrt(Mathf.Max(1, running)));
            }
            _ready = true;
        }
    }
}
