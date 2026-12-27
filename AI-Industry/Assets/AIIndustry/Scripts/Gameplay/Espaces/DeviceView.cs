using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Représentation 3D d'un appareil commutable. Elle ne décide rien : elle envoie une commande,
    /// puis affiche l'état que la partie lui renvoie.
    /// </summary>
    public sealed class DeviceView : Interactable
    {
        [Header("Appareil")]
        [Tooltip("Identifiant unique dans cet espace, par exemple « lampe-bureau ».")]
        [SerializeField] private string deviceId = "";
        [Tooltip("Appareil qui fournit le courant (disjoncteur, multiprise). Vide = ne dépend d'aucun courant.")]
        [SerializeField] private DeviceView powerSource;
        [SerializeField] private bool startsOn;
        [Tooltip("Coché : se rallume quand le courant revient (lampe). Décoché : reste éteint (ordinateur).")]
        [SerializeField] private bool restartsWithPower = true;

        [Tooltip("Consommation en marche.")]
        [SerializeField, Min(0)] private int watts;

        [Header("Texte et sons")]
        [SerializeField] private string turnOnText = "Allumer";
        [SerializeField] private string turnOffText = "Éteindre";
        [SerializeField] private SoundId onSound = SoundId.Interrupteur;
        [SerializeField] private SoundId offSound = SoundId.Interrupteur;

        private PlayerId _owner;

        /// <summary>Nouvel état. Le booléen vaut vrai pour l'état initial, à appliquer sans animation.</summary>
        public event Action<DeviceState, bool> StateChanged;

        /// <summary>Vrai si le joueur peut le porter ailleurs maintenant. C'est EquipmentView qui le sait.</summary>
        public bool CanMove { get; set; }

        public override string TertiaryText => CanMove ? "Déplacer" : null;
        public override void InteractTertiary(IGameGateway gateway) => gateway.Send(new LiftDeviceCommand(deviceId));

        public string DeviceId => deviceId;
        public DeviceState State { get; private set; }
        public override string ActionText => State.IsOn ? turnOffText : turnOnText;
        public SoundId OnSound => onSound;
        public SoundId OffSound => offSound;

        /// <summary>Vrai si le dernier changement vient de l'interrupteur, faux s'il vient du courant.</summary>
        public bool WasSwitched { get; private set; }

        public DeviceDefinition CreateDefinition() => new DeviceDefinition(
            deviceId, powerSource != null ? powerSource.DeviceId : null, startsOn, restartsWithPower, watts);

        public void Bind(PlayerId owner, DeviceState initialState)
        {
            _owner = owner;
            State = initialState;
            StateChanged?.Invoke(State, true);
        }

        public void ApplyState(DeviceState state)
        {
            WasSwitched = state.IsOn != State.IsOn;
            State = state;
            StateChanged?.Invoke(State, false);
        }

        public override void Interact(IGameGateway gateway) => gateway.Send(new ToggleDeviceCommand(_owner, deviceId));
    }
}
