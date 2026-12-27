using System.Collections.Generic;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerProfile
    {
        PlayerId Id { get; }
        IReadOnlyWallet Wallet { get; }
        IReadOnlyPlayerSpace Space { get; }
        IReadOnlyPlayerHardware Hardware { get; }
    }

    /// <summary>
    /// Toutes les données d'un joueur. Chaque joueur a le sien : rien n'est partagé.
    /// Les phases suivantes y ajouteront les IA, les contrats...
    /// </summary>
    public sealed class PlayerProfile : IReadOnlyPlayerProfile
    {
        public PlayerProfile(PlayerId id, IEnumerable<DeviceDefinition> devices)
        {
            Id = id;
            Wallet = new Wallet();
            Space = new PlayerSpace(devices);
            Hardware = new PlayerHardware(Wallet);
        }

        public PlayerId Id { get; }
        public Wallet Wallet { get; }
        public PlayerSpace Space { get; }
        public PlayerHardware Hardware { get; }

        IReadOnlyWallet IReadOnlyPlayerProfile.Wallet => Wallet;
        IReadOnlyPlayerSpace IReadOnlyPlayerProfile.Space => Space;
        IReadOnlyPlayerHardware IReadOnlyPlayerProfile.Hardware => Hardware;

        public PlayerSave CreateSave() => new PlayerSave
        {
            moneyCents = Wallet.Balance.Cents,
            devices = Space.CreateSave(),
            hardware = Hardware.CreateSave()
        };

        internal void Restore(PlayerSave save)
        {
            Wallet.Restore(Money.FromCents(save.moneyCents));
            Space.Restore(save.devices);
            Hardware.Restore(save.hardware);
        }
    }
}
