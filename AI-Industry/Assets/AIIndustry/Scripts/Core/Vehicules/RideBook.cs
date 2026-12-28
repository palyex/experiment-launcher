using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Place dans un véhicule : à qui il est, et quel siège. Le siège 0 est celui du conducteur.</summary>
    public readonly struct RideSeat : IEquatable<RideSeat>
    {
        public RideSeat(PlayerId owner, int seat)
        {
            Owner = owner;
            Seat = seat;
        }

        public PlayerId Owner { get; }
        public int Seat { get; }
        public bool IsDriver => Seat == 0;
        public bool Equals(RideSeat other) => Owner == other.Owner && Seat == other.Seat;
        public override bool Equals(object other) => other is RideSeat seat && Equals(seat);
        public override int GetHashCode() => Owner.GetHashCode() * 31 + Seat;
    }

    public interface IReadOnlyRideBook
    {
        /// <summary>Place qu'occupe ce joueur, ou null s'il est à pied.</summary>
        RideSeat? SeatOf(PlayerId player);

        /// <summary>Joueur assis à cette place, ou null.</summary>
        PlayerId? At(PlayerId owner, int seat);

        /// <summary>Premier siège passager libre, ou null.</summary>
        int? FreeSeat(PlayerId owner);
        CommandResult CanBoard(PlayerId player, PlayerId owner, int seat);
    }

    /// <summary>
    /// Qui est assis où. C'est la partie qui décide : deux joueurs ne peuvent pas prendre le même volant au même instant.
    /// Rien n'est enregistré, on retrouve toujours ses véhicules vides.
    /// </summary>
    public sealed class RideBook : IReadOnlyRideBook
    {
        private readonly Dictionary<PlayerId, RideSeat> _seats = new Dictionary<PlayerId, RideSeat>();
        private readonly Func<PlayerId, PlayerProfile> _find;

        private readonly Func<PlayerId, bool> _hasFreeHands;

        internal RideBook(Func<PlayerId, PlayerProfile> find, Func<PlayerId, bool> hasFreeHands)
        {
            _find = find;
            _hasFreeHands = hasFreeHands;
        }

        /// <summary>Quelqu'un monte dans le véhicule de ce joueur, ou en descend.</summary>
        public event Action<PlayerId> Changed;

        public RideSeat? SeatOf(PlayerId player) => _seats.TryGetValue(player, out RideSeat seat) ? seat : (RideSeat?)null;

        public PlayerId? At(PlayerId owner, int seat)
        {
            var wanted = new RideSeat(owner, seat);
            foreach (KeyValuePair<PlayerId, RideSeat> entry in _seats)
                if (entry.Value.Equals(wanted)) return entry.Key;
            return null;
        }

        public int? FreeSeat(PlayerId owner)
        {
            int seats = _find(owner)?.Garage.Out?.Definition.Seats ?? 0;
            for (int seat = 1; seat < seats; seat++)
                if (At(owner, seat) == null) return seat;
            return null;
        }

        public CommandResult CanBoard(PlayerId player, PlayerId owner, int seat)
        {
            PlayerProfile rider = _find(player), host = _find(owner);
            if (rider == null || host == null) return CommandResult.Rejected(RejectionReason.UnknownPlayer);
            if (host.Garage.Out == null) return CommandResult.Rejected(RejectionReason.UnknownVehicle);
            if (seat < 0 || seat >= host.Garage.Out.Definition.Seats || At(owner, seat) != null) return CommandResult.Rejected(RejectionReason.SeatTaken);
            if (player != owner && !host.Access.Allows(player, seat == 0 ? AccessRight.Drive : AccessRight.Ride)) return CommandResult.Rejected(RejectionReason.NoAccess);
            return !_hasFreeHands(player) || rider.Hardware.IsOnForklift ? CommandResult.Rejected(RejectionReason.HandsFull) : CommandResult.Accepted;
        }

        internal CommandResult Board(PlayerId player, PlayerId owner, int seat)
        {
            CommandResult result = CanBoard(player, owner, seat);
            if (!result.IsAccepted) return result;
            PlayerId? before = SeatOf(player)?.Owner; // on peut passer d'un siège à l'autre
            _seats[player] = new RideSeat(owner, seat);
            if (before.HasValue && before.Value != owner) Changed?.Invoke(before.Value);
            Changed?.Invoke(owner);
            return result;
        }

        internal CommandResult Leave(PlayerId player)
        {
            if (!_seats.TryGetValue(player, out RideSeat seat)) return CommandResult.Rejected(RejectionReason.UnknownVehicle);
            _seats.Remove(player);
            Changed?.Invoke(seat.Owner);
            return CommandResult.Accepted;
        }

        /// <summary>Le véhicule est rangé, remplacé, ou son propriétaire s'en va : tout le monde descend.</summary>
        internal void Clear(PlayerId owner)
        {
            PlayerId[] riders = _seats.Where(entry => entry.Value.Owner == owner).Select(entry => entry.Key).ToArray();
            foreach (PlayerId rider in riders) _seats.Remove(rider);
            if (riders.Length > 0) Changed?.Invoke(owner);
        }

        /// <summary>Fait descendre ceux qui n'ont plus le droit d'être là.</summary>
        internal void Check(PlayerId owner)
        {
            PlayerProfile host = _find(owner);
            PlayerId[] unwanted = _seats.Where(entry => entry.Value.Owner == owner && entry.Key != owner && (host == null || !host.Access.Allows(entry.Key, entry.Value.IsDriver ? AccessRight.Drive : AccessRight.Ride))).Select(entry => entry.Key).ToArray();
            foreach (PlayerId rider in unwanted) _seats.Remove(rider);
            if (unwanted.Length > 0) Changed?.Invoke(owner);
        }
    }
}
