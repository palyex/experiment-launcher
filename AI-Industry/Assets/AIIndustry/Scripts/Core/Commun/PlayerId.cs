using System;

namespace AIIndustry.Core
{
    /// <summary>
    /// Identifiant d'un joueur. En solo il n'y en a qu'un ; en multijoueur (Phase 6)
    /// c'est le serveur qui l'attribue, jamais le client.
    /// </summary>
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        public PlayerId(ulong value) => Value = value;

        public ulong Value { get; }

        public bool Equals(PlayerId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => $"Joueur {Value}";

        public static bool operator ==(PlayerId a, PlayerId b) => a.Equals(b);
        public static bool operator !=(PlayerId a, PlayerId b) => !a.Equals(b);
    }
}
