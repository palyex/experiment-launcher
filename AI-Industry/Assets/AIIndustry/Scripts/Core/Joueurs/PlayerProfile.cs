using System.Collections.Generic;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerProfile
    {
        PlayerId Id { get; }
        IReadOnlyWallet Wallet { get; }
        IReadOnlyPlayerSpace Space { get; }
    }

    /// <summary>
    /// Toutes les données d'un joueur. Chaque joueur a le sien : rien n'est partagé.
    /// Les phases suivantes y ajouteront l'inventaire, les ordinateurs, les IA...
    /// </summary>
    public sealed class PlayerProfile : IReadOnlyPlayerProfile
    {
        public PlayerProfile(PlayerId id, IEnumerable<DeviceDefinition> devices)
        {
            Id = id;
            Wallet = new Wallet();
            Space = new PlayerSpace(devices);
        }

        public PlayerId Id { get; }
        public Wallet Wallet { get; }
        public PlayerSpace Space { get; }

        IReadOnlyWallet IReadOnlyPlayerProfile.Wallet => Wallet;
        IReadOnlyPlayerSpace IReadOnlyPlayerProfile.Space => Space;
    }
}
