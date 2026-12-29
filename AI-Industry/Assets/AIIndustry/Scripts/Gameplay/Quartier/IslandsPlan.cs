using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Plan de l'archipel : l'île principale, où vivent les joueurs, et les petites îles qu'on ne rejoint qu'en bateau.
    /// Les mesures servent à la construction du décor comme à la circulation et à l'amarrage des bateaux.
    /// </summary>
    public static class IslandsPlan
    {
        /// <summary>Petite île : son client, sa place, son rayon, la hauteur de sa colline et la direction de son ponton, en degrés (0 : au nord, 90 : à l'est).</summary>
        public readonly struct Islet
        {
            public Islet(string customer, string name, float x, float z, float radius, float hill, float dock)
            {
                Customer = customer;
                Name = name;
                Center = new Vector2(x, z);
                Radius = radius;
                Hill = hill;
                Dock = dock;
            }

            public string Customer { get; }
            public string Name { get; }
            public Vector2 Center { get; }
            public float Radius { get; }
            public float Hill { get; }
            public float Dock { get; }

            /// <summary>Du milieu de l'île vers son ponton.</summary>
            public Vector2 Way => new Vector2(Mathf.Sin(Dock * Mathf.Deg2Rad), Mathf.Cos(Dock * Mathf.Deg2Rad));

            /// <summary>Sommet de la colline, à l'opposé du ponton.</summary>
            public Vector2 Top => Center - Way * (Radius * (Radius > 60f ? 0.14f : 0.3f));
        }

        public static readonly IReadOnlyList<Islet> Islets = new[]
        {
            new Islet("tortues", "Île aux Tortues", -60f, 170f, 27f, 2.2f, 160f), new Islet("phare", "Île du Phare", 130f, 190f, 25f, 7f, 215f),
            new Islet("plongee", "Île des Coraux", 262f, 44f, 28f, 1.6f, 250f), new Islet("surf", "Île de la Vague", 190f, -190f, 30f, 7.5f, 320f),
            new Islet("pilotis", "Atoll des Pilotis", -20f, -232f, 34f, 0f, 10f), new Islet("volcan", "Île du Volcan", -262f, -66f, 84f, 74f, 76f)
        };

        /// <summary>Île principale : son milieu et ses demi-axes.</summary>
        public static readonly Vector2 Center = new Vector2(20f, -13.4f), Half = new Vector2(92f, 50f);

        /// <summary>Milieu de la rue, hauteur du tablier des pontons, rond-point de l'ouest et rampe du ferry, à l'est.</summary>
        public const float RoadZ = -13.4f, Deck = -0.85f, Ferry = 111f;
        public static readonly Vector2 Turn = new Vector2(-50.6f, RoadZ);

        /// <summary>Milieu de la piste de l'aérodrome, à l'ouest. L'avion décolle vers le large.</summary>
        public static readonly Vector2 Airfield = new Vector2(-114f, 6f);

        /// <summary>Ponton d'un joueur, derrière chez lui, dans le repère de son terrain : début, fin et bateau amarré.</summary>
        public const float PierFrom = 31f, PierTo = 51f;
        public static readonly Vector3 Mooring = new Vector3(3.1f, SeaView.Level, 45f);

        private const float Lane = 1.5f, TopSpeed = 7.6f, RoadY = TownLife.RoadY, WalkY = TownLife.WalkY, North = RoadZ + 3.9f, South = RoadZ - 3.9f;

        /// <summary>Un seul passage piéton, devant les magasins.</summary>
        private static readonly Rect[] s_crossings = { Rect.MinMaxRect(60.6f, RoadZ - 3f, 63.4f, RoadZ + 3f) };

        public static TrafficPlan CreateTraffic()
        {
            const float hold = Ferry + 23.5f; // derrière le rideau de la cale, où l'on ne les voit plus
            Vector2[] way =
            {
                new Vector2(hold, RoadZ + Lane), new Vector2(Turn.x + 5.4f, RoadZ + Lane), new Vector2(Turn.x + 3.4f, RoadZ + 4.7f), new Vector2(Turn.x - 4.7f, RoadZ + 4.7f), new Vector2(Turn.x - 4.7f, RoadZ - 4.7f),
                new Vector2(Turn.x + 3.4f, RoadZ - 4.7f), new Vector2(Turn.x + 5.4f, RoadZ - Lane), new Vector2(hold, RoadZ - Lane)
            };
            Vector3[] line = TrafficRoute.Round(way, new[] { 0f, 2f, 2.1f, 4.4f, 4.4f, 2.1f, 2f, 0f }).Select(at => new Vector3(at.x, RoadY, at.y)).ToArray();
            return new TrafficPlan(new[] { new TrafficRoute(line, TopSpeed) }, new Rect[0], s_crossings, s_paths);
        }

        private static readonly FootPaths s_paths = new FootPaths(new[]
        {
            // 0 à 3 : le trottoir nord, 4 à 7 : le trottoir sud
            new Vector3(-40f, WalkY, North), new Vector3(28f, WalkY, North), new Vector3(62f, WalkY, North), new Vector3(100f, WalkY, North),
            new Vector3(-40f, WalkY, South), new Vector3(28f, WalkY, South), new Vector3(62f, WalkY, South), new Vector3(100f, WalkY, South)
        }, new[] { (0, 1, -1), (1, 2, -1), (2, 3, -1), (4, 5, -1), (5, 6, -1), (6, 7, -1), (2, 6, 0) }, WalkY - RoadY, false, true);
    }
}
