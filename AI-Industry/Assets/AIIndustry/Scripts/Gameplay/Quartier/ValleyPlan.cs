using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce qui se partage la chaussée dans une région : trajets, carrefours et passages piétons.</summary>
    public sealed class TrafficPlan
    {
        public TrafficPlan(TrafficRoute[] routes, Rect[] junctions, Rect[] crossings)
        {
            Routes = routes;
            Junctions = junctions;
            Crossings = crossings;
        }

        public TrafficRoute[] Routes { get; }
        public Rect[] Junctions { get; }
        public Rect[] Crossings { get; }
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
            return new TrafficPlan(routes.Select(line => new TrafficRoute(line, TopSpeed)).ToArray(), s_junctions, new Rect[0]);
        }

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
