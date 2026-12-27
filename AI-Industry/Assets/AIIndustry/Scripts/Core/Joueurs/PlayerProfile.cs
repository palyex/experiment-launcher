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
        IReadOnlyPlayerEnergy Energy { get; }

        /// <summary>Puissance de calcul de toutes les machines allumées, réduite si le PC est trop chaud.</summary>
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
        private const double MaxStep = 1;

        public PlayerProfile(PlayerId id, IEnumerable<DeviceDefinition> devices, SpaceLayout layout = null)
        {
            Id = id;
            Wallet = new Wallet();
            Space = new PlayerSpace(devices);
            Progress = new PlayerProgress();
            Hardware = new PlayerHardware(Wallet, CheckUnlocked, layout ?? SpaceLayout.Default);
            Lab = new AiLab(Wallet, Progress, () => ExactCompute, () => AiMemory);
            Energy = new PlayerEnergy(Wallet, Space, Hardware, () => Lab.IsWorking);
            Space.DeviceChanged += (_, __) => StopWithoutPower();
        }

        public PlayerId Id { get; }
        public Wallet Wallet { get; }
        public PlayerSpace Space { get; }
        public PlayerHardware Hardware { get; }
        public PlayerProgress Progress { get; }
        public AiLab Lab { get; }
        public PlayerEnergy Energy { get; }

        public int Compute => ExactCompute > 0 ? System.Math.Max(1, (int)System.Math.Round(ExactCompute)) : 0;
        public int AiMemory => System.Math.Max(IsPersonalComputerRunning ? PersonalAiMemory : 0, Hardware.Computer.IsRunning ? Hardware.Computer.AiMemory : 0);

        IReadOnlyWallet IReadOnlyPlayerProfile.Wallet => Wallet;
        IReadOnlyPlayerSpace IReadOnlyPlayerProfile.Space => Space;
        IReadOnlyPlayerHardware IReadOnlyPlayerProfile.Hardware => Hardware;
        IReadOnlyPlayerProgress IReadOnlyPlayerProfile.Progress => Progress;
        IReadOnlyAiLab IReadOnlyPlayerProfile.Lab => Lab;
        IReadOnlyPlayerEnergy IReadOnlyPlayerProfile.Energy => Energy;

        private double ExactCompute => (IsPersonalComputerRunning ? PersonalCompute : 0) + (Hardware.Computer.IsRunning ? Hardware.Computer.Compute * Energy.ComputerSpeed : 0);
        private bool IsPersonalComputerRunning => Space.TryGetDevice(PersonalComputerId, out DeviceState state) && state.IsRunning;

        public RejectionReason CheckUnlocked(ProductDefinition product) =>
            product.RequiredPremises > Progress.Premises ? RejectionReason.PremisesMissing
            : product.RequiredLevel > Progress.Level ? RejectionReason.LevelTooLow : RejectionReason.None;

        internal void Advance(double seconds)
        {
            // Par petits pas : une longue durée ne saute ni une surcharge ni un coup de chaud.
            for (double left = seconds; left > 0; left -= MaxStep)
            {
                double step = System.Math.Min(MaxStep, left);
                Hardware.Advance(step);
                Energy.Advance(step);
                Lab.Advance(step);
            }
        }

        internal CommandResult ToggleDevice(string deviceId) =>
            Energy.IsMissing(deviceId) ? CommandResult.Rejected(RejectionReason.UnknownDevice) : Space.Toggle(deviceId);

        private void StopWithoutPower()
        {
            if (!Energy.HasPower) Hardware.CutPower();
        }

        internal CommandResult ToggleComputer()
        {
            if (!Hardware.Computer.IsRunning && !Energy.HasPower) return CommandResult.Rejected(RejectionReason.NoPower);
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
            lab = Lab.CreateSave(),
            energy = Energy.CreateSave()
        };

        internal void Restore(PlayerSave save)
        {
            Wallet.Restore(Money.FromCents(save.moneyCents));
            Space.Restore(save.devices);
            Progress.Restore(save.experience);
            Hardware.Restore(save.hardware);
            Lab.Restore(save.lab);
            Energy.Restore(save.energy);
            StopWithoutPower();
        }
    }
}
