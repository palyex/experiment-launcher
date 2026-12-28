using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Ce qu'un joueur en autorise un autre à faire chez lui. Plusieurs droits se cumulent.</summary>
    [Flags]
    public enum AccessRight
    {
        None = 0,
        /// <summary>Monter en passager dans son véhicule.</summary>
        Ride = 1,
        /// <summary>Conduire son véhicule.</summary>
        Drive = 2,
        /// <summary>Monter, brancher et déplacer ses PC.</summary>
        Build = 4,
        /// <summary>Commander des composants avec son argent.</summary>
        Buy = 8,
        /// <summary>Prendre et livrer les commandes de ses clients.</summary>
        Deliver = 16
    }

    public interface IReadOnlyPlayerAccess
    {
        AccessRight Of(PlayerId guest);
        bool Allows(PlayerId guest, AccessRight right);

        /// <summary>Vrai s'il peut toucher au matériel, pour monter ou pour livrer.</summary>
        bool AllowsHelp(PlayerId guest);
    }

    /// <summary>
    /// Droits accordés aux autres joueurs, choisis dans l'application Accès. Ils valent pour la partie en cours :
    /// un inconnu qui arrive ne peut que se promener en voiture.
    /// </summary>
    public sealed class PlayerAccess : IReadOnlyPlayerAccess
    {
        public const AccessRight All = AccessRight.Ride | AccessRight.Drive | AccessRight.Build | AccessRight.Buy | AccessRight.Deliver, Default = AccessRight.Ride | AccessRight.Drive;

        private readonly Dictionary<PlayerId, AccessRight> _rights = new Dictionary<PlayerId, AccessRight>();

        public event Action Changed;

        public AccessRight Of(PlayerId guest) => _rights.TryGetValue(guest, out AccessRight rights) ? rights : Default;
        public bool Allows(PlayerId guest, AccessRight right) => (Of(guest) & right) == right;

        public bool AllowsHelp(PlayerId guest) => (Of(guest) & (AccessRight.Build | AccessRight.Deliver)) != 0;

        internal CommandResult Set(PlayerId guest, AccessRight rights)
        {
            if ((rights & ~All) != 0) return CommandResult.Rejected(RejectionReason.NotAllowed);
            _rights[guest] = rights;
            Changed?.Invoke();
            return CommandResult.Accepted;
        }

        internal void Forget(PlayerId guest)
        {
            if (_rights.Remove(guest)) Changed?.Invoke();
        }
    }
}
