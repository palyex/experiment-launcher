using System;
using System.Text;

namespace AIIndustry.Core
{
    /// <summary>
    /// Montant d'argent, stocké en centimes entiers. On n'utilise jamais float ou double
    /// pour l'argent : les arrondis finiraient par créer ou détruire des centimes.
    /// </summary>
    public readonly struct Money : IEquatable<Money>, IComparable<Money>
    {
        private Money(long cents) => Cents = cents;

        public long Cents { get; }

        public static Money Zero => new Money(0);
        public static Money FromCents(long cents) => new Money(cents);
        public static Money FromEuros(long euros) => new Money(checked(euros * 100));

        public bool IsPositive => Cents > 0;
        public bool IsNegative => Cents < 0;

        public static Money operator +(Money a, Money b) => new Money(checked(a.Cents + b.Cents));
        public static Money operator -(Money a, Money b) => new Money(checked(a.Cents - b.Cents));
        public static Money operator -(Money a) => new Money(checked(-a.Cents));
        public static bool operator <(Money a, Money b) => a.Cents < b.Cents;
        public static bool operator >(Money a, Money b) => a.Cents > b.Cents;
        public static bool operator <=(Money a, Money b) => a.Cents <= b.Cents;
        public static bool operator >=(Money a, Money b) => a.Cents >= b.Cents;
        public static bool operator ==(Money a, Money b) => a.Cents == b.Cents;
        public static bool operator !=(Money a, Money b) => a.Cents != b.Cents;

        public bool Equals(Money other) => Cents == other.Cents;
        public override bool Equals(object obj) => obj is Money other && Equals(other);
        public override int GetHashCode() => Cents.GetHashCode();
        public int CompareTo(Money other) => Cents.CompareTo(other.Cents);

        /// <summary>Format français, identique sur tous les ordinateurs : « 1 250 € » ou « 1 250,50 € ».</summary>
        public override string ToString()
        {
            const char separator = '\u00A0'; // espace insécable
            ulong absolute = Cents < 0 ? (ulong)(-(Cents + 1)) + 1 : (ulong)Cents;
            string euros = (absolute / 100).ToString();
            ulong cents = absolute % 100;

            var text = new StringBuilder();
            if (Cents < 0) text.Append('-');
            for (int i = 0; i < euros.Length; i++)
            {
                if (i > 0 && (euros.Length - i) % 3 == 0) text.Append(separator);
                text.Append(euros[i]);
            }
            if (cents != 0) text.Append(',').Append(cents.ToString("00"));
            return text.Append(separator).Append('€').ToString();
        }
    }
}
