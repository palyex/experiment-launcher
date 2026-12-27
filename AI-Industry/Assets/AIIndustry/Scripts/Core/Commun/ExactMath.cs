using System;

namespace AIIndustry.Core
{
    /// <summary>
    /// Exponentielle et puissance calculées avec les seules quatre opérations. Celles du système peuvent différer d'un
    /// dernier chiffre d'un processeur à l'autre : en multijoueur, deux ordinateurs finiraient par ne plus être d'accord.
    /// </summary>
    public static class ExactMath
    {
        private const double Ln2 = 0.693147180559945309;

        public static double Exp(double x)
        {
            if (double.IsNaN(x)) return x;
            if (x < -700) return 0;
            if (x > 700) return double.PositiveInfinity;
            var halvings = (int)Math.Floor(x / Ln2 + 0.5);
            double rest = x - halvings * Ln2, term = 1, sum = 1;
            for (int i = 1; i < 18; i++) sum += term *= rest / i;
            for (; halvings > 0; halvings--) sum *= 2;
            for (; halvings < 0; halvings++) sum /= 2;
            return sum;
        }

        public static double Log(double x)
        {
            if (!(x > 0)) return double.NegativeInfinity;
            int doublings = 0;
            for (; x >= 1.5; doublings++) x /= 2;
            for (; x < 0.75; doublings--) x *= 2;
            double ratio = (x - 1) / (x + 1), square = ratio * ratio, power = ratio, sum = 0;
            for (int i = 1; i < 50; i += 2, power *= square) sum += power / i;
            return 2 * sum + doublings * Ln2;
        }

        /// <summary>Arrondi à neuf décimales : 4 puissance 1,5 donne 8, pas 7,9999999.</summary>
        public static double Pow(double x, double exponent) => x <= 0 ? 0 : Math.Round(Exp(exponent * Log(x)), 9);
    }
}
