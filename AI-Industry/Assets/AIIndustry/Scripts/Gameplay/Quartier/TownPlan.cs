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
        private const float BoulevardEast = 102.5f, BoulevardWest = 105.5f, SouthEast = -69.5f, SouthWest = -66.5f;

        private static TrafficRoute Route(params (float X, float Z, float Radius)[] corners) =>
            new TrafficRoute(corners.Select(item => new Vector2(item.X, item.Z)).ToArray(), corners.Select(item => item.Radius).ToArray(), TopSpeed, TownLife.RoadY);

        /// <summary>Chaque trajet part d'un tunnel et finit dans un tunnel.</summary>
        public static readonly TrafficRoute[] Routes =
        {
            Route((-East, Out, 0f), (East, Out, 0f)),
            Route((East, Back, 0f), (-East, Back, 0f)),
            // Tour du quartier par l'avenue, dans un sens puis dans l'autre
            Route((-East, Out, 0f), (Outer, Out, 6f), (Outer, AvenueWest, 5f), (-Outer, AvenueWest, 5f), (-Outer, Out, 6f), (East, Out, 0f)),
            Route((East, Back, 0f), (Outer, Back, 3.4f), (Outer, AvenueWest, 5f), (-Outer, AvenueWest, 5f), (-Outer, Back, 3.4f), (-East, Back, 0f)),
            Route((East, Back, 0f), (-Inner, Back, 3.4f), (-Inner, AvenueEast, 4f), (Inner, AvenueEast, 4f), (Inner, Back, 3.4f), (-East, Back, 0f)),
            Route((-East, Out, 0f), (-Inner, Out, 6f), (-Inner, AvenueEast, 4f), (Inner, AvenueEast, 4f), (Inner, Out, 6f), (East, Out, 0f)),
            // Par le boulevard, au nord
            Route((-East, Out, 0f), (Outer, Out, 6f), (Outer, BoulevardWest, 5f), (-Outer, BoulevardWest, 5f), (-Outer, Out, 6f), (East, Out, 0f)),
            Route((East, Back, 0f), (-Inner, Back, 3.4f), (-Inner, BoulevardEast, 4f), (Inner, BoulevardEast, 4f), (Inner, Back, 3.4f), (-East, Back, 0f)),
            // Par la rue des Cerisiers, au sud
            Route((-East, Out, 0f), (Inner, Out, 3.4f), (Inner, SouthWest, 4f), (-Inner, SouthWest, 4f), (-Inner, Out, 3.4f), (East, Out, 0f)),
            Route((East, Back, 0f), (-Outer, Back, 6f), (-Outer, SouthEast, 5f), (Outer, SouthEast, 5f), (Outer, Back, 6f), (-East, Back, 0f)),
            // Le grand tour
            Route((-East, Out, 0f), (Outer, Out, 6f), (Outer, BoulevardWest, 5f), (-Outer, BoulevardWest, 5f), (-Outer, SouthEast, 5f), (Outer, SouthEast, 5f), (Outer, Back, 6f), (-East, Back, 0f))
        };

        /// <summary>Carrefours : une seule voiture à la fois.</summary>
        public static readonly Rect[] Junctions = 
        {
            Rect.MinMaxRect(44f, -20f, 62f, -7f), Rect.MinMaxRect(-62f, -20f, -44f, -7f), Rect.MinMaxRect(45f, 35f, 60f, 48f), Rect.MinMaxRect(-60f, 35f, -45f, 48f)
        };

        /// <summary>Passages piétons, sur la chaussée.</summary>
        public static readonly Rect[] Crossings = { Rect.MinMaxRect(7.4f, -16.4f, 10.6f, -10.4f), Rect.MinMaxRect(-1.6f, 38f, 1.6f, 44f), Rect.MinMaxRect(-1.6f, 101f, 1.6f, 107f), Rect.MinMaxRect(-1.6f, -71f, 1.6f, -65f) };

        /// <summary>Barrières automatiques, à l'entrée du quartier.</summary>
        public const float GateX = 60.3f;

        private const float North = -9.65f, South = -17.15f, Side = 48.95f, AvenueSouth = 37.1f, AvenueNorth = 45.1f;
        private const float BoulevardSouth = 100.1f, BoulevardNorth = 108.1f, CherryNorth = -64.1f, CherrySouth = -71.9f, Alley = 72f;

        /// <summary>Coins des trottoirs et des allées du parc.</summary>
        public static readonly Vector2[] Corners =
        {
            // 0 à 5 : le pâté de maisons du milieu
            new Vector2(-Side, North), new Vector2(9f, North), new Vector2(Side, North), new Vector2(Side, AvenueSouth), new Vector2(0f, AvenueSouth), new Vector2(-Side, AvenueSouth),
            // 6 à 8 : trottoir sud de la rue ; 9 à 12 : trottoir nord de l'avenue, 12 à l'entrée du parc
            new Vector2(9f, South), new Vector2(-Side, South), new Vector2(Side, South), new Vector2(0f, AvenueNorth), new Vector2(-Side, AvenueNorth), new Vector2(Side, AvenueNorth), new Vector2(21f, AvenueNorth),
            // 13 à 19 : le parc
            new Vector2(-Side, Alley), new Vector2(0f, Alley), new Vector2(21f, Alley), new Vector2(Side, Alley), new Vector2(4.6f, 85f), new Vector2(0f, 91f), new Vector2(-4.6f, 85f),
            // 20 à 25 : le boulevard ; 26 à 31 : la rue des Cerisiers
            new Vector2(-Side, BoulevardSouth), new Vector2(0f, BoulevardSouth), new Vector2(Side, BoulevardSouth), new Vector2(-47f, BoulevardNorth), new Vector2(0f, BoulevardNorth), new Vector2(47f, BoulevardNorth),
            new Vector2(-Side, CherryNorth), new Vector2(0f, CherryNorth), new Vector2(Side, CherryNorth), new Vector2(-47f, CherrySouth), new Vector2(0f, CherrySouth), new Vector2(47f, CherrySouth)
        };

        /// <summary>Chemins entre deux coins. Le dernier nombre est le passage piéton emprunté, ou -1.</summary>
        public static readonly (int A, int B, int Crossing)[] Walks =
        {
            (0, 1, -1), (1, 2, -1), (2, 3, -1), (3, 4, -1), (4, 5, -1), (5, 0, -1), (1, 6, 0), (6, 7, -1), (6, 8, -1), (4, 9, 1), (9, 10, -1), (9, 12, -1), (12, 11, -1),
            (10, 13, -1), (13, 20, -1), (11, 16, -1), (16, 22, -1), (12, 15, -1), (13, 14, -1), (14, 15, -1), (15, 16, -1), (14, 17, -1), (17, 18, -1), (18, 19, -1), (19, 14, -1), (18, 21, -1),
            (20, 21, -1), (21, 22, -1), (21, 24, 2), (23, 24, -1), (24, 25, -1),
            (7, 26, -1), (8, 28, -1), (26, 27, -1), (27, 28, -1), (27, 30, 3), (29, 30, -1), (30, 31, -1)
        };

        /// <summary>Tout ce qui précède, pour TownLife.</summary>
        public static readonly TrafficPlan Traffic = new TrafficPlan(Routes, Junctions, Crossings, new FootPaths(Corners.Select(at => new Vector3(at.x, TownLife.WalkY, at.y)).ToArray(), Walks, TownLife.WalkY - TownLife.RoadY, false));
    }
}
