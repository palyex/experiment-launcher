using System;

namespace AIIndustry.Core
{
    /// <summary>
    /// Seul point de contact entre la partie visible (objets 3D, interface) et les règles du jeu.
    /// Une commande n'a pas de réponse immédiate : le résultat arrive par événement. C'est voulu :
    /// en réseau la réponse met du temps à revenir, et ce code n'aura pas à changer en Phase 6.
    /// </summary>
    public interface IGameGateway
    {
        event Action<MoneyChanged> MoneyChanged;
        event Action<DeviceChanged> DeviceChanged;
        event Action<HardwareChanged> HardwareChanged;
        event Action<LabChanged> LabChanged;
        event Action<ProgressChanged> ProgressChanged;
        event Action<EnergyChanged> EnergyChanged;
        event Action<PremisesChanged> PremisesChanged;
        event Action<ClientsChanged> ClientsChanged;
        event Action<MarketChanged> MarketChanged;
        event Action<StaffChanged> StaffChanged;
        event Action<ShowcaseChanged> ShowcaseChanged;
        event Action<StyleChanged> StyleChanged;
        event Action<LookChanged> LookChanged;
        event Action<BonusReceived> BonusReceived;
        event Action<RideChanged> RideChanged;
        event Action<AccessChanged> AccessChanged;
        event Action<Weather> WeatherChanged;
        event Action<RejectionReason> CommandRejected;

        PlayerId LocalPlayer { get; }

        /// <summary>L'heure et la météo.</summary>
        IReadOnlyWorld World { get; }

        /// <summary>Qui est assis dans quel véhicule.</summary>
        IReadOnlyRideBook Rides { get; }
        bool AllowDebugCommands { get; }

        /// <summary>Ce qu'un joueur tient, et chez qui.</summary>
        Work WorkOf(PlayerId player);

        bool TryGetProfile(PlayerId id, out IReadOnlyPlayerProfile profile);
        void Send(IGameCommand command);
    }
}
