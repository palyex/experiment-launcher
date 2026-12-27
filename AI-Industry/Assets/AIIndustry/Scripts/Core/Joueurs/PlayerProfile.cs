using System.Collections.Generic;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerProfile
    {
        PlayerId Id { get; }
        IReadOnlyWallet Wallet { get; }
        IReadOnlyPlayerSpace Space { get; }
        IReadOnlyPlayerHardware Hardware { get; }
        IReadOnlyPlayerProgress Progress { get; }
        IReadOnlyAiLab Lab { get; }

        /// <summary>Puissance de calcul de toutes les machines allumées.</summary>
        int Compute { get; }

        /// <summary>Mémoire pour l'IA de la meilleure machine allumée, en Go.</summary>
        int AiMemory { get; }

        /// <summary>Raison qui empêche d'acheter ce produit (niveau ou local), ou « None ».</summary>
        RejectionReason CheckUnlocked(ProductDefinition product);
    }

    /// <summary>Toutes les données d'un joueur. Chaque joueur a le sien : rien n'est partagé.</summary>
    public sealed class PlayerProfile : IReadOnlyPlayerProfile
    {
        /// <summary>L'ordinateur personnel de la chambre : vieux et lent, mais il permet de commencer.</summary>
        public const string PersonalComputerId = "ordinateur";
        public const int PersonalCompute = 1, PersonalAiMemory = 2, FirstBuildExperience = 60;

        public PlayerProfile(PlayerId id, IEnumerable<DeviceDefinition> devices)
        {
            Id = id;
            Wallet = new Wallet();
            Space = new PlayerSpace(devices);
            Progress = new PlayerProgress();
            Hardware = new PlayerHardware(Wallet, CheckUnlocked);
            Lab = new AiLab(Wallet, Progress, () => Compute, () => AiMemory);
        }

        public PlayerId Id { get; }
        public Wallet Wallet { get; }
        public PlayerSpace Space { get; }
        public PlayerHardware Hardware { get; }
        public PlayerProgress Progress { get; }
        public AiLab Lab { get; }

        public int Compute => (IsPersonalComputerRunning ? PersonalCompute : 0) + (Hardware.Computer.IsRunning ? Hardware.Computer.Compute : 0);
        public int AiMemory => System.Math.Max(IsPersonalComputerRunning ? PersonalAiMemory : 0, Hardware.Computer.IsRunning ? Hardware.Computer.AiMemory : 0);

        IReadOnlyWallet IReadOnlyPlayerProfile.Wallet => Wallet;
        IReadOnlyPlayerSpace IReadOnlyPlayerProfile.Space => Space;
        IReadOnlyPlayerHardware IReadOnlyPlayerProfile.Hardware => Hardware;
        IReadOnlyPlayerProgress IReadOnlyPlayerProfile.Progress => Progress;
        IReadOnlyAiLab IReadOnlyPlayerProfile.Lab => Lab;

        private bool IsPersonalComputerRunning => Space.TryGetDevice(PersonalComputerId, out DeviceState state) && state.IsRunning;

        public RejectionReason CheckUnlocked(ProductDefinition product) =>
            product.RequiredPremises > Progress.Premises ? RejectionReason.PremisesMissing
            : product.RequiredLevel > Progress.Level ? RejectionReason.LevelTooLow : RejectionReason.None;

        internal void Advance(double seconds)
        {
            Hardware.Advance(seconds);
            Lab.Advance(seconds);
        }

        internal CommandResult ToggleComputer()
        {
            bool first = !Hardware.HasBuiltComputer;
            CommandResult result = Hardware.ToggleComputer();
            if (first && Hardware.HasBuiltComputer) Progress.Add(FirstBuildExperience);
            return result;
        }

        public PlayerSave CreateSave() => new PlayerSave
        {
            moneyCents = Wallet.Balance.Cents,
            devices = Space.CreateSave(),
            hardware = Hardware.CreateSave(),
            experience = Progress.Experience,
            lab = Lab.CreateSave()
        };

        internal void Restore(PlayerSave save)
        {
            Wallet.Restore(Money.FromCents(save.moneyCents));
            Space.Restore(save.devices);
            Progress.Restore(save.experience);
            Hardware.Restore(save.hardware);
            Lab.Restore(save.lab);
        }
    }
}
