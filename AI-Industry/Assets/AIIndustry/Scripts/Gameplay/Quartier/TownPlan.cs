using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Plan du quartier pour ce qui y circule : trajets des voitures, carrefours, passages piétons et trottoirs.
    /// On roule à droite. Les mesures sont celles d'OutsideBuilder.
    /// </summary>
    public static class TownPlan
    {
        private const float East = 117f, Out = -14.9f, Back = -11.9f; // rue : vers l'est au sud, vers l'ouest au nord
        private const float Inner = 51.5f, Outer = 54.5f, AvenueEast = 39.5f, AvenueWest = 42.5f, TopSpeed = 8.6f;

        private static TrafficRoute Route(params (float X, float Z, float Radius)[] corners) =>
            new TrafficRoute(corners.Select(item => new Vector2(item.X, item.Z)).ToArray(), corners.Select(item => item.Radius).ToArray(), TopSpeed);

        /// <summary>Chaque trajet part d'un tunnel et finit dans un tunnel.</summary>
        public static readonly TrafficRoute[] Routes =
        {
            Route((-East, Out, 0f), (East, Out, 0f)),
            Route((East, Back, 0f), (-East, Back, 0f)),
            // Tour du quartier par l'avenue, dans un sens puis dans l'autre
            Route((-East, Out, 0f), (Outer, Out, 6f), (Outer, AvenueWest, 5f), (-Outer, AvenueWest, 5f), (-Outer, Out, 6f), (East, Out, 0f)),
            Route((East, Back, 0f), (Outer, Back, 3.4f), (Outer, AvenueWest, 5f), (-Outer, AvenueWest, 5f), (-Outer, Back, 3.4f), (-East, Back, 0f)),
            Route((East, Back, 0f), (-Inner, Back, 3.4f), (-Inner, AvenueEast, 4f), (Inner, AvenueEast, 4f), (Inner, Back, 3.4f), (-East, Back, 0f)),
            Route((-East, Out, 0f), (-Inner, Out, 6f), (-Inner, AvenueEast, 4f), (Inner, AvenueEast, 4f), (Inner, Out, 6f), (East, Out, 0f))
        };

        /// <summary>Carrefours : une seule voiture à la fois.</summary>
        public static readonly Rect[] Junctions = { Rect.MinMaxRect(44f, -17f, 62f, -7f), Rect.MinMaxRect(-62f, -17f, -44f, -7f) };

        /// <summary>Passages piétons, sur la chaussée.</summary>
        public static readonly Rect[] Crossings = { Rect.MinMaxRect(7.4f, -16.4f, 10.6f, -10.4f), Rect.MinMaxRect(-1.6f, 38f, 1.6f, 44f) };

        /// <summary>Barrières automatiques, à l'entrée du quartier.</summary>
        public const float GateX = 60.3f;

        private const float North = -9.65f, South = -17.15f, Side = 48.95f, AvenueSouth = 37.1f, AvenueNorth = 45.1f;

        /// <summary>Coins des trottoirs.</summary>
        public static readonly Vector2[] Corners =
        {
            new Vector2(-Side, North), new Vector2(9f, North), new Vector2(Side, North), new Vector2(Side, AvenueSouth), new Vector2(0f, AvenueSouth), new Vector2(-Side, AvenueSouth),
            new Vector2(9f, South), new Vector2(-104f, South), new Vector2(104f, South), new Vector2(0f, AvenueNorth), new Vector2(-47f, AvenueNorth), new Vector2(47f, AvenueNorth)
        };

        /// <summary>Trottoirs entre deux coins. Le dernier nombre est le passage piéton emprunté, ou -1.</summary>
        public static readonly (int A, int B, int Crossing)[] Walks =
        {
            (0, 1, -1), (1, 2, -1), (2, 3, -1), (3, 4, -1), (4, 5, -1), (5, 0, -1), (1, 6, 0), (6, 7, -1), (6, 8, -1), (4, 9, 1), (9, 10, -1), (9, 11, -1)
        };
    }
}
