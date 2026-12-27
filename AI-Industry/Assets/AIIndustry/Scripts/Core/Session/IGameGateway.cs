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
        event Action<RejectionReason> CommandRejected;

        PlayerId LocalPlayer { get; }
        bool AllowDebugCommands { get; }

        bool TryGetProfile(PlayerId id, out IReadOnlyPlayerProfile profile);
        void Send(IGameCommand command);
    }
}
