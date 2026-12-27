using System;
using System.Globalization;

namespace AIIndustry.Core
{
    /// <summary>
    /// Contrôle un texte JSON venu d'un autre ordinateur avant de le confier au lecteur d'Unity. Celui-ci est fait pour des
    /// fichiers sûrs : un nombre démesuré ou des accolades emboîtées à l'infini ferment le jeu, sans erreur à rattraper.
    /// </summary>
    public static class SafeJson
    {
        private const int MaxDepth = 12, MaxNumberLength = 40;
        private const double MaxNumber = 1e18;

        /// <summary>Vrai si le texte est un objet JSON bien formé, sans rien de démesuré.</summary>
        public static bool IsSafe(string text)
        {
            int at = 0;
            SkipSpaces(text, ref at);
            if (at >= text.Length || text[at] != '{' || !ReadValue(text, ref at, 0)) return false;
            SkipSpaces(text, ref at);
            return at == text.Length;
        }

        private static bool ReadValue(string text, ref int at, int depth)
        {
            SkipSpaces(text, ref at);
            if (at >= text.Length || depth > MaxDepth) return false;
            switch (text[at])
            {
                case '{': return ReadList(text, ref at, depth, '}', true);
                case '[': return ReadList(text, ref at, depth, ']', false);
                case '"': return ReadText(text, ref at);
                case 't': return ReadWord(text, ref at, "true");
                case 'f': return ReadWord(text, ref at, "false");
                default: return ReadNumber(text, ref at);
            }
        }

        private static bool ReadList(string text, ref int at, int depth, char end, bool hasNames)
        {
            at++;
            if (Take(text, ref at, end)) return true;
            do
            {
                SkipSpaces(text, ref at);
                if (hasNames && !(ReadText(text, ref at) && Take(text, ref at, ':')) || !ReadValue(text, ref at, depth + 1)) return false;
            }
            while (Take(text, ref at, ','));
            return Take(text, ref at, end);
        }

        private static bool ReadText(string text, ref int at)
        {
            if (at >= text.Length || text[at] != '"') return false;
            for (at++; at < text.Length; at++)
            {
                if (text[at] < ' ') return false;
                if (text[at] == '\\') at++;
                else if (text[at] == '"')
                {
                    at++;
                    return true;
                }
            }
            return false;
        }

        private static bool ReadWord(string text, ref int at, string word)
        {
            if (string.CompareOrdinal(text, at, word, 0, word.Length) != 0) return false;
            at += word.Length;
            return true;
        }

        private static bool ReadNumber(string text, ref int at)
        {
            int start = at;
            while (at < text.Length && (text[at] >= '0' && text[at] <= '9' || text[at] == '-' || text[at] == '+' || text[at] == '.' || text[at] == 'e' || text[at] == 'E')) at++;
            return at > start && at - start <= MaxNumberLength
                && double.TryParse(text.Substring(start, at - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && Math.Abs(value) <= MaxNumber;
        }

        private static bool Take(string text, ref int at, char wanted)
        {
            SkipSpaces(text, ref at);
            if (at >= text.Length || text[at] != wanted) return false;
            at++;
            return true;
        }

        private static void SkipSpaces(string text, ref int at)
        {
            while (at < text.Length && (text[at] == ' ' || text[at] == '\n' || text[at] == '\r' || text[at] == '\t')) at++;
        }
    }
}
