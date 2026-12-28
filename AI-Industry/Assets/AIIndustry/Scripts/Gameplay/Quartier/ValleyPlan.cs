using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce qui se partage la chaussée dans une région : trajets, carrefours et passages piétons.</summary>
    public sealed class TrafficPlan
    {
        public TrafficPlan(TrafficRoute[] routes, Rect[] junctions, Rect[] crossings, FootPaths paths)
        {
            Paths = paths;
            Routes = routes;
            Junctions = junctions;
            Crossings = crossings;
        }

        public TrafficRoute[] Routes { get; }
        public Rect[] Junctions { get; }
        public Rect[] Crossings { get; }
        public FootPaths Paths { get; }
    }

    /// <summary>
    /// Plan des routes de la montagne, pour ce qui y circule. On roule à droite. Les mesures sont celles de MountainBuilder ;
    /// la route en colimaçon, elle, est donnée telle qu'elle a été construite.
    /// </summary>
    public static class ValleyPlan
    {
        /// <summary>Milieux des rues : du pont à la montée, le torrent, le belvédère, et la rue du second pont.</summary>
        public const float Main = -26f, Climb = 150f, Torrent = 196f, Belvedere = 244f, East = 100f;

        /// <summary>Ronds-points : sur le plateau et au bout de la route du Belvédère.</summary>
        public static readonly Vector2 PlateauTurn = new Vector2(-50.6f, -13.4f), BelvedereTurn = new Vector2(-96.5f, Belvedere);

        public const float TurnRadius = 7.3f, IslandRadius = 2.3f;

        private const float Lane = 1.75f, Deep = -119f, TopSpeed = 8.6f, StreetY = -55f + 0.05f, PlateauY = -0.17f, PlateauLane = 1.5f;

        /// <summary>Carrefours de la rue principale : une seule voiture à la fois.</summary>
        private static readonly Rect[] s_junctions = new[] { Climb, Torrent, Belvedere }.Select(z => Rect.MinMaxRect(Main - 6.5f, z - 6.5f, Main + 6.5f, z + 6.5f)).ToArray();

        /// <param name="road">Milieu de la route en colimaçon, du plateau au village.</param>
        public static TrafficPlan Create(IReadOnlyList<Vector3> road)
        {
            float up = Main + Lane, down = Main - Lane; // vers le nord, vers le sud
            Vector3[] In(params (float X, float Z, float Radius)[] corners) => Flat(StreetY, corners);
            var routes = new[]
            {
                // Le tour du village, dans un sens puis dans l'autre
                In((Deep, Climb - Lane, 0f), (up, Climb - Lane, 5f), (up, Torrent - Lane, 3.4f), (East + Lane, Torrent - Lane, 5f), (East + Lane, Belvedere + Lane, 5f), (down, Belvedere + Lane, 5f), (down, Climb + Lane, 3.4f), (Deep, Climb + Lane, 0f)),
                In((Deep, Climb - Lane, 0f), (up, Climb - Lane, 5f), (up, Belvedere - Lane, 3.4f), (East - Lane, Belvedere - Lane, 3.4f), (East - Lane, Torrent + Lane, 3.4f), (down, Torrent + Lane, 5f), (down, Climb + Lane, 3.4f), (Deep, Climb + Lane, 0f)),
                // Jusqu'au plateau des joueurs, et retour
                Join(In((Deep, Climb - Lane, 0f), (down, Climb - Lane, 3.4f), (down, 126f, 0f)), Beside(road, true), Around(PlateauTurn, PlateauLane, PlateauY, 44f), Beside(road, false),
                    In((up, 126f, 0f), (up, Climb + Lane, 5f), (Deep, Climb + Lane, 0f))),
                // Jusqu'au bout de la route du Belvédère, et retour
                Join(In((Deep, Climb - Lane, 0f), (up, Climb - Lane, 5f), (up, Belvedere + Lane, 5f), (-84f, Belvedere + Lane, 0f)), Around(BelvedereTurn, Lane, StreetY, 11f),
                    In((-84f, Belvedere - Lane, 0f), (down, Belvedere - Lane, 3.4f), (down, Climb + Lane, 3.4f), (Deep, Climb + Lane, 0f)))
            };
            return new TrafficPlan(routes.Select(line => new TrafficRoute(line, TopSpeed)).ToArray(), s_junctions, Crossings, s_paths);
        }

        // ---------- À pied ----------

        /// <summary>Passages piétons : place du village, rue du Torrent, route du Belvédère, montée des Sapins.</summary>
        public static readonly Rect[] Crossings =
        {
            Rect.MinMaxRect(Main - 3.6f, 174.6f, Main + 3.6f, 177.4f), Rect.MinMaxRect(3.6f, Torrent - 3.6f, 6.4f, Torrent + 3.6f), Rect.MinMaxRect(10.6f, Belvedere - 3.6f, 13.4f, Belvedere + 3.6f), Rect.MinMaxRect(-61.4f, Climb - 3.6f, -58.6f, Climb + 3.6f)
        };

        /// <summary>On marche sur la neige tassée au bord de la chaussée, et sur les ponts contre le parapet.</summary>
        private const float Edge = 4.35f, OnBridge = 3.35f, BankSouth = 214.6f, BankNorth = 229.4f, SnowY = -55f + 0.045f, SquareY = -55f + 0.045f, PlateauWalk = TownLife.WalkY;

        private static readonly FootPaths s_paths = new FootPaths(new[]
        {
            // 0 à 5 : la montée des Sapins, au nord puis au sud
            new Vector3(-94f, SnowY, Climb + Edge), new Vector3(-60f, SnowY, Climb + Edge), new Vector3(Main - Edge, SnowY, Climb + Edge), new Vector3(-94f, SnowY, Climb - Edge), new Vector3(-60f, SnowY, Climb - Edge), new Vector3(Main - Edge, SnowY, Climb - Edge),
            // (10 reste libre : derrière les magasins, il n'y a pas de trottoir ; on passe entre les deux)
            // 6 à 9 : la rue principale et la place ; 10 à 15 : la rue du Torrent
            new Vector3(Main - Edge, SnowY, 131f), new Vector3(Main - Edge, SnowY, 176f), new Vector3(Main + Edge, SnowY, 176f), new Vector3(Main - Edge, SnowY, 203f),
            new Vector3(Main + Edge, SnowY, Torrent - Edge), new Vector3(22.4f, SnowY, Torrent - Edge), new Vector3(94f, SnowY, Torrent - Edge), new Vector3(Main + Edge, SnowY, Torrent + Edge), new Vector3(5f, SnowY, Torrent + Edge), new Vector3(East - Edge, SnowY, Torrent + Edge),
            // 16 à 21 : les deux ponts
            new Vector3(Main - OnBridge, SnowY, BankSouth), new Vector3(Main - OnBridge, SnowY, BankNorth), new Vector3(Main + OnBridge, SnowY, BankSouth), new Vector3(Main + OnBridge, SnowY, BankNorth), new Vector3(East - OnBridge, SnowY, BankSouth), new Vector3(East - OnBridge, SnowY, BankNorth),
            // 22 à 29 : la route du Belvédère
            new Vector3(-80f, SnowY, Belvedere - Edge), new Vector3(Main - Edge, SnowY, Belvedere - Edge), new Vector3(Main + Edge, SnowY, Belvedere - Edge), new Vector3(12f, SnowY, Belvedere - Edge), new Vector3(East - Edge, SnowY, Belvedere - Edge),
            new Vector3(-80f, SnowY, Belvedere + Edge), new Vector3(12f, SnowY, Belvedere + Edge), new Vector3(96f, SnowY, Belvedere + Edge),
            // 30 à 34 : le marché, autour de la fontaine
            new Vector3(Main + Edge, SnowY, 164f), new Vector3(-3f, SquareY, 164f), new Vector3(1.4f, SquareY, 172.4f), new Vector3(5f, SquareY, 182f), new Vector3(5f, SnowY, Torrent - Edge),
            // 35 à 38 : la rue des joueurs, sur le plateau
            new Vector3(-36f, PlateauWalk, -9.33f), new Vector3(46f, PlateauWalk, -9.33f), new Vector3(-36f, PlateauWalk, -17.47f), new Vector3(46f, PlateauWalk, -17.47f)
        }, new[]
        {
            (0, 1, -1), (1, 2, -1), (3, 4, -1), (4, 5, -1), (1, 4, 3), (5, 6, -1), (2, 7, -1), (7, 8, 0), (7, 9, -1), (30, 8, -1), (34, 14, 1), (11, 12, -1), (13, 14, -1), (14, 15, -1),
            (9, 16, -1), (16, 17, -1), (17, 23, -1), (13, 18, -1), (18, 19, -1), (19, 24, -1), (15, 20, -1), (20, 21, -1), (21, 26, -1),
            (22, 23, -1), (24, 25, -1), (25, 26, -1), (25, 28, 2), (27, 28, -1), (28, 29, -1), (30, 31, -1), (31, 32, -1), (32, 33, -1), (33, 34, -1), (35, 36, -1), (37, 38, -1)
        }, -0.02f, true);

        private static Vector3[] Flat(float height, (float X, float Z, float Radius)[] corners) =>
            TrafficRoute.Round(corners.Select(item => new Vector2(item.X, item.Z)).ToArray(), corners.Select(item => item.Radius).ToArray()).Select(at => new Vector3(at.x, height, at.y)).ToArray();

        private static Vector3[] Join(params Vector3[][] parts)
        {
            var line = new List<Vector3>();
            foreach (Vector3 point in parts.SelectMany(part => part))
                if (line.Count == 0 || (line[line.Count - 1] - point).sqrMagnitude > 0.01f) line.Add(point);
            return line.ToArray();
        }

        /// <summary>Tour d'un rond-point, abordé par l'est. On le prend par la droite.</summary>
        private static Vector3[] Around(Vector2 middle, float lane, float height, float approach)
        {
            float x = middle.x, z = middle.y;
            return Flat(height, new[]
            {
                (x + approach, z + lane, 0f), (x + 5.4f, z + lane, 2f), (x + 3.4f, z + 4.7f, 2.1f), (x - 4.7f, z + 4.7f, 4.4f), (x - 4.7f, z - 4.7f, 4.4f), (x + 3.4f, z - 4.7f, 2.1f), (x + 5.4f, z - lane, 2f), (x + approach, z - lane, 0f)
            });
        }

        /// <summary>Voie de droite de la route en colimaçon.</summary>
        private static Vector3[] Beside(IReadOnlyList<Vector3> road, bool climbs)
        {
            var line = new Vector3[road.Count];
            for (int i = 0; i < road.Count; i++)
            {
                Vector3 along = (road[Mathf.Min(i + 1, road.Count - 1)] - road[Mathf.Max(0, i - 1)]) * (climbs ? -1f : 1f), right = new Vector3(along.z, 0f, -along.x).normalized;
                // Sur le plateau la rue est un peu plus étroite.
                line[climbs ? road.Count - 1 - i : i] = road[i] + right * Mathf.Lerp(PlateauLane, Lane, i / 6f) + Vector3.up * 0.03f;
            }
            return line;
        }
    }
}
