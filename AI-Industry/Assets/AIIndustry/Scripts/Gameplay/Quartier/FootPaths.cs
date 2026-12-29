using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Chemins des passants d'une région : des coins, avec leur hauteur, et ce qui les relie.</summary>
    public sealed class FootPaths
    {
        private readonly List<int>[] _ways;

        /// <param name="drop">Hauteur de la chaussée sous le trottoir. Négative quand la rue est un peu plus haute que ses bords.</param>
        /// <param name="lines">Chemins entre deux coins. Le dernier nombre est le passage piéton emprunté, ou -1.</param>
        /// <param name="isWinter">Vrai s'il y fait froid : les gens s'habillent chaudement et parlent de la neige.</param>
        public FootPaths(Vector3[] corners, (int A, int B, int Crossing)[] lines, float drop, bool isWinter, bool isBeach = false)
        {
            Corners = corners;
            Lines = lines;
            Drop = drop;
            IsWinter = isWinter;
            IsBeach = isBeach;
            _ways = corners.Select((_, corner) => Enumerable.Range(0, lines.Length).Where(i => lines[i].A == corner || lines[i].B == corner).ToList()).ToArray();
        }

        public Vector3[] Corners { get; }
        public (int A, int B, int Crossing)[] Lines { get; }
        public float Drop { get; }
        public bool IsWinter { get; }

        /// <summary>Vrai aux îles : chemises légères, tongs et histoires de mer.</summary>
        public bool IsBeach { get; }

        /// <summary>Chemins qui passent par ce coin.</summary>
        public IReadOnlyList<int> From(int corner) => _ways[corner];

        public int Other(int line, int corner) => Lines[line].A == corner ? Lines[line].B : Lines[line].A;
    }
}
