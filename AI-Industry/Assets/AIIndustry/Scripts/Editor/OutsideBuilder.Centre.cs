using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// La grande ville autour du quartier des joueurs : au nord, le parc puis le boulevard et la place de la mairie ;
    /// au sud, une rue calme et son terrain de basket. Modèles : Outils/blender/centre.py.
    /// </summary>
    internal sealed partial class OutsideBuilder
    {
        /// <summary>Milieu du boulevard au nord et de la rue des Cerisiers au sud, en z.</summary>
        private const float Boulevard = 104f, SouthStreet = -68f;
        private const float Inner = Bend - HalfRoad - Walk, Outer = Bend + HalfRoad + Walk;
        /// <summary>Façades du boulevard, bord sud du parc, et fond de la place.</summary>
        private const float CityFront = Boulevard + HalfRoad + Walk + 2.6f, ParkSouth = 65.5f, ParkNorth = Boulevard - HalfRoad - Walk, SquareEnd = 126.4f;

        public static readonly Vector3 SquareCenter = new Vector3(0f, 0f, 115f), ParkCenter = new Vector3(0f, 0f, 85f), SouthCenter = new Vector3(0f, 0f, SouthStreet), CinemaFront = new Vector3(-21.4f, 0f, CityFront);

        private static readonly Vector2 s_pond = new Vector2(-26f, 85.5f), s_pondSize = new Vector2(14f, 8f);

        // ---------- Sols ----------

        private void BuildCityGround(GameObject ground)
        {
            foreach (int side in new[] { 1, -1 })
            {
                string end = side > 0 ? "Est" : "Ouest";
                float Low(float a, float b) => Mathf.Min(side * a, side * b);
                float High(float a, float b) => Mathf.Max(side * a, side * b);
                Road(ground, "Traverse_Nord_" + end, side * Bend - HalfRoad, side * Bend + HalfRoad, Avenue + HalfRoad, Boulevard - HalfRoad);
                Road(ground, "Traverse_Sud_" + end, side * Bend - HalfRoad, side * Bend + HalfRoad, SouthStreet + HalfRoad, RoadFar);
                Pavement(ground, "Traverse_Nord_Dedans_" + end, Low(Inner, Inner + Walk), High(Inner, Inner + Walk), LotFront, ParkNorth, side, 0);
                Pavement(ground, "Traverse_Sud_Dedans_" + end, Low(Inner, Inner + Walk), High(Inner, Inner + Walk), SouthStreet + HalfRoad + Walk, RoadFar - Walk, side, 0);
                Pavement(ground, "Traverse_Sud_Dehors_" + end, Low(Outer - Walk, Outer), High(Outer - Walk, Outer), SouthStreet - HalfRoad - Walk, RoadFar - Walk, -side, 0);
                Pavement(ground, "Traverse_Dehors_" + end, Low(Outer - Walk, Outer), High(Outer - Walk, Outer), PlotFront, Boulevard + HalfRoad + Walk, -side, 0);
                Paving(ground, "Terrasse_" + end, Low(Outer, Outer + 2.6f), High(Outer, Outer + 2.6f), 60.6f, CityFront);
            }
            Road(ground, "Boulevard", -Bend - HalfRoad, Bend + HalfRoad, Boulevard - HalfRoad, Boulevard + HalfRoad);
            Road(ground, "Rue_Des_Cerisiers", -Bend - HalfRoad, Bend + HalfRoad, SouthStreet - HalfRoad, SouthStreet + HalfRoad);
            Pavement(ground, "Boulevard_Sud", -Bend + HalfRoad, Bend - HalfRoad, ParkNorth, Boulevard - HalfRoad, 0, 1);
            Pavement(ground, "Boulevard_Nord", -Bend - HalfRoad, Bend + HalfRoad, Boulevard + HalfRoad, Boulevard + HalfRoad + Walk, 0, -1);
            Pavement(ground, "Cerisiers_Nord", -Bend + HalfRoad, Bend - HalfRoad, SouthStreet + HalfRoad, SouthStreet + HalfRoad + Walk, 0, -1);
            Pavement(ground, "Cerisiers_Sud", -Bend - HalfRoad, Bend + HalfRoad, SouthStreet - HalfRoad - Walk, SouthStreet - HalfRoad, 0, 1);
            Paving(ground, "Terrasse_Nord", -Outer - 2.6f, Outer + 2.6f, Boulevard + HalfRoad + Walk, CityFront);
            Paving(ground, "Place", -14.2f, 14.2f, CityFront, SquareEnd);

            var paint = new List<Block>();
            foreach (float z in new[] { Boulevard, SouthStreet })
            {
                for (float x = -45f; x < 46f; x += 4.5f)
                    if (Mathf.Abs(x) > 3.4f) paint.Add(new Block(new Vector3(2.2f, 0.004f, 0.12f), new Vector3(x, RoadTop + 0.002f, z)));
                for (float at = z - HalfRoad + 0.7f; at < z + HalfRoad - 0.4f; at += 0.95f) paint.Add(new Block(new Vector3(2.8f, 0.004f, 0.5f), new Vector3(0f, RoadTop + 0.002f, at)));
            }
            foreach (float side in new[] { 1f, -1f })
            {
                for (float z = Avenue + 7f; z < Boulevard - 5f; z += 4.5f) paint.Add(new Block(new Vector3(0.12f, 0.004f, 2.2f), new Vector3(side * Bend, RoadTop + 0.002f, z)));
                for (float z = SouthStreet + 7f; z < RoadFar - 3f; z += 4.5f) paint.Add(new Block(new Vector3(0.12f, 0.004f, 2.2f), new Vector3(side * Bend, RoadTop + 0.002f, z)));
            }
            Part(ground, "Marquage_Ville", Blocks("Ville_Marquage", 0f, paint.ToArray()), Vector3.zero, _paint);
        }

        private void Paving(GameObject ground, string name, float x0, float x1, float z0, float z1) =>
            Surface(Box(ground, name, new Vector3(x1 - x0, 0.1f, z1 - z0), new Vector3((x0 + x1) / 2f, Ground - 0.05f, (z0 + z1) / 2f), _pavers, 0f, true), SoundId.PasDur);

        // ---------- Boulevard et place ----------

        private void BuildCity(GameObject parent)
        {
            // Rangée nord : le cinéma et les boutiques, de part et d'autre de la place.
            Building(parent, "cinema", new Vector3(CinemaFront.x, Ground, CityFront + 7f), 0f, new Vector3(14f, 11f, 14f));
            int[] west = { 3, 2, 6 }, east = { 1, 5, 4, 2 };
            for (int i = 0; i < west.Length; i++) Building(parent, "immeuble-" + west[i], new Vector3(-34.1f - i * 11.15f, Ground, CityFront + 5f), 0f);
            for (int i = 0; i < east.Length; i++) Building(parent, "immeuble-" + east[i], new Vector3(19.8f + i * 11.15f, Ground, CityFront + 5f), 0f);
            // Côtés du parc
            int[] rows = { 5, 4, 1, 3, 6, 3, 5, 2 };
            for (int i = 0; i < 8; i++)
            {
                float side = i < 4 ? 1f : -1f;
                Building(parent, "immeuble-" + rows[i], new Vector3(side * (Outer + 2.6f + 5f), Ground, 66.6f + i % 4 * 11.7f), side * 90f);
            }

            // La place : mairie au fond, puce géante au milieu, bancs et arbres en pot.
            Building(parent, "mairie", new Vector3(0f, Ground, SquareEnd + 5.5f), 0f, new Vector3(20f, 14f, 11f));
            Collider(parent, new Vector3(9f, 0.9f, 3.4f), new Vector3(0f, 0.3f, SquareEnd - 1.7f));
            Transform chip = Model("puce-geante", parent, new Vector3(SquareCenter.x, Ground, SquareCenter.z), 0f, 0.86f);
            foreach (float yaw in new[] { 0f, 45f, 90f, 135f }) Collider(Group(chip.gameObject, "Bassin", Vector3.zero, yaw), new Vector3(8.2f, 4f, 3.4f), new Vector3(0f, 2f, 0f));
            foreach (float side in new[] { 1f, -1f })
            {
                Bench(parent, new Vector3(side * 6.4f, Ground, 112.6f), side * 90f);
                Bench(parent, new Vector3(side * 6.4f, Ground, 117.4f), side * 90f);
                foreach (float z in new[] { 113.4f, 119.4f }) Planter(parent, new Vector3(side * 11.6f, 0f, z), z * 7f + side * 40f);
                Hedge(parent, "Haie_Place_" + side, "haie-haute", 2, new Vector3(side * 10f, 0f, SquareEnd + 0.3f), new Vector3(side * 14.4f, 0f, SquareEnd + 0.3f), 1.75f);
                StreetLight(parent, new Vector3(side * 13.4f, Ground, 122.6f), side > 0f ? 60f : -60f, true);
            }

            // Terrasses de café
            float[] tables = { 16.4f, 19f, 22f, -54f, -57.4f, -32f };
            for (int i = 0; i < tables.Length; i++)
            {
                Transform table = Model("terrasse-" + (i < 3 ? 1 : 2), parent, new Vector3(tables[i], Ground, Boulevard + HalfRoad + Walk + 0.75f), i * 37f);
                Collider(table.gameObject, new Vector3(1.5f, 1.2f, 0.9f), new Vector3(0f, 0.6f, 0f));
            }
            Notice(parent, "Mairie", "Hôtel de ville", new Vector3(0f, 1.6f, SquareEnd - 1.75f), new Vector3(8f, 3f, 3.6f), "Hôtel de ville. Son horloge indique dix heures dix. Toujours.");
            Notice(parent, "Cinema", "Cinéma Le Pixel", new Vector3(CinemaFront.x, 1.3f, CityFront + 0.2f), new Vector3(6f, 2.4f, 1f), "Ce soir au Pixel : La Nuit des machines. C'est complet.");
        }

        /// <summary>Bâtiment de ville : on se cogne contre, on n'y entre pas.</summary>
        private void Building(GameObject parent, string id, Vector3 position, float yaw, Vector3? size = null)
        {
            GameObject plot = Group(parent, "Batiment_" + id, position, yaw);
            Model(id, plot, Vector3.zero);
            Vector3 box = size ?? new Vector3(11.2f, 14f, 10f);
            Collider(plot, box, new Vector3(0f, box.y / 2f, 0f));
        }

        private void Bench(GameObject parent, Vector3 position, float yaw) =>
            Collider(Model("banc", parent, position, yaw).gameObject, new Vector3(1.7f, 0.9f, 0.6f), new Vector3(0f, 0.45f, 0f));

        /// <summary>Petit arbre dans un bac de béton.</summary>
        private void Planter(GameObject parent, Vector3 foot, float yaw)
        {
            GameObject planter = Group(parent, "Bac", new Vector3(foot.x, Ground, foot.z));
            Box(planter, "Beton", new Vector3(1.5f, 0.62f, 1.5f), new Vector3(0f, 0.31f, 0f), _concrete, 0.03f, true);
            Model("arbre-3", planter, new Vector3(0f, 0.5f, 0f), yaw, 0.72f);
            Model("fleurs", planter, new Vector3(0f, 0.62f, 0f), yaw, 0.8f);
        }

        /// <summary>Endroit que l'on peut regarder de près.</summary>
        private static void Notice(GameObject parent, string name, string title, Vector3 center, Vector3 size, string message)
        {
            GameObject notice = Group(parent, "Regarder_" + name, center);
            Collider(notice, size, Vector3.zero);
            notice.AddComponent<InfoInteractable>().Set("displayName", title).Set("actionText", "Regarder").Set("message", message);
        }

        // ---------- Parc des Puces ----------

        private void BuildPark(GameObject parent)
        {
            Material gravel = Textured("Graviers", new Color32(222, 206, 176, 255), 0.05f, 0.45f, "Allee_Parc");
            // Allées : une entrée sur l'avenue, une sur le boulevard, une sur chaque rue de traverse.
            int paths = 0;
            void Path(float x0, float x1, float z0, float z1) =>
                Surface(Box(parent, "Allee_" + ++paths, new Vector3(x1 - x0, 0.1f, z1 - z0), new Vector3((x0 + x1) / 2f, Ground - 0.03f + paths * 0.0015f, (z0 + z1) / 2f), gravel, 0f, true), SoundId.PasDur);
            Path(19.6f, 22.4f, LotFront, 73.4f);
            Path(-Inner, Inner, 70.6f, 73.4f);
            Path(-1.4f, 1.4f, 73.4f, ParkNorth);
            Mesh round = Oval("Rond_Kiosque", 6.4f, 6.4f, 40, 0f);
            Surface(Flat(parent, "Rond", round, new Vector3(ParkCenter.x, Ground + 0.034f, ParkCenter.z), gravel), SoundId.PasDur);

            foreach ((float x, float z) in new[] { (21f, LotFront + 1f), (0f, ParkNorth - 0.8f) })
            {
                Transform gate = Model("portail", parent, new Vector3(x, Ground, z), z < 60f ? 0f : 180f);
                foreach (float side in new[] { 1f, -1f }) Collider(Group(gate.gameObject, "Pilier"), new Vector3(0.7f, 3f, 0.7f), new Vector3(side * 2.3f, 1.5f, 0f));
            }

            Transform stand = Model("kiosque", parent, new Vector3(ParkCenter.x, Ground, ParkCenter.z));
            foreach (float yaw in new[] { 0f, 45f, 90f, 135f }) Collider(Group(stand.gameObject, "Socle", Vector3.zero, yaw), new Vector3(6.6f, 1.5f, 2.8f), new Vector3(0f, 0.75f, 0f));
            foreach (float yaw in new[] { 50f, 130f, 230f, 310f })
            {
                Vector3 at = ParkCenter + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 5.7f;
                Bench(parent, new Vector3(at.x, Ground, at.z), yaw);
            }

            BuildPond(Group(parent, "Etang"));
            BuildPlayground(Group(parent, "Jeux", new Vector3(26f, 0f, 86f)));

            // Haies le long des trottoirs, avec les passages des allées
            (string Name, Vector3 From, Vector3 To)[] hedges =
            {
                ("Avenue_O", new Vector3(-Inner + 0.7f, 0f, ParkSouth), new Vector3(18.6f, 0f, ParkSouth)), ("Avenue_E", new Vector3(23.4f, 0f, ParkSouth), new Vector3(Inner - 0.7f, 0f, ParkSouth)),
                ("Boulevard_O", new Vector3(-Inner + 0.7f, 0f, ParkNorth - 0.8f), new Vector3(-2.9f, 0f, ParkNorth - 0.8f)), ("Boulevard_E", new Vector3(2.9f, 0f, ParkNorth - 0.8f), new Vector3(Inner - 0.7f, 0f, ParkNorth - 0.8f)),
                ("Est_S", new Vector3(Inner - 0.7f, 0f, ParkSouth), new Vector3(Inner - 0.7f, 0f, 69.8f)), ("Est_N", new Vector3(Inner - 0.7f, 0f, 74.2f), new Vector3(Inner - 0.7f, 0f, ParkNorth - 0.8f)),
                ("Ouest_S", new Vector3(-Inner + 0.7f, 0f, ParkSouth), new Vector3(-Inner + 0.7f, 0f, 69.8f)), ("Ouest_N", new Vector3(-Inner + 0.7f, 0f, 74.2f), new Vector3(-Inner + 0.7f, 0f, ParkNorth - 0.8f))
            };
            foreach ((string name, Vector3 from, Vector3 to) in hedges) Hedge(parent, "Haie_Parc_" + name, "haie", Mathf.Max(2, Mathf.RoundToInt((to - from).magnitude / 2f)), from, to, 1.15f);

            var spots = new[]
            {
                (-44f, 68.3f), (-36f, 68f), (-27f, 68.6f), (-17f, 68f), (-8f, 68.4f), (3f, 68f), (12f, 68.3f), (29f, 68.2f), (38f, 68.5f), (44.5f, 68f),
                (-45f, 78f), (-44.5f, 88f), (-45f, 96f), (-37f, 96.3f), (-24f, 96.6f), (-12f, 96f), (-9.6f, 77.4f), (9.8f, 77f), (9f, 95f), (18f, 96.5f), (31f, 96.4f), (40f, 96f), (45f, 90f), (44.6f, 79f), (14.5f, 88f)
            };
            for (int i = 0; i < spots.Length; i++) Tree(parent, (i * 5 + 1) % 4 + 1, new Vector3(spots[i].Item1, 0f, spots[i].Item2), i * 73f, 0.85f + i * 7 % 5 * 0.09f);
            for (int i = 0; i < 14; i++)
            {
                float x = -42f + i * 6.4f;
                if (Mathf.Abs(x) < 3f || Mathf.Abs(x - 21f) < 3f) continue;
                HideFarAway(Model("fleurs", parent, new Vector3(x, Ground, 69.7f), i * 50f, 0.9f), 0.012f);
                HideFarAway(Model(i % 2 == 0 ? "buisson-2" : "fleurs", parent, new Vector3(x + 1.2f, Ground, 74.3f), i * 80f, 0.9f), 0.012f);
            }
            foreach (float x in new[] { -34f, -14f, 12f, 34f }) Bench(parent, new Vector3(x, Ground, 74.2f), 0f);
            foreach ((float x, float z, float yaw) in new[] { (-20f, 70f, 180f), (6f, 74f, 0f), (31f, 70f, 180f), (2f, 93f, 90f), (18.9f, 60f, -90f) }) StreetLight(parent, new Vector3(x, Ground, z), yaw, true);
        }

        /// <summary>L'étang : rive de gravier, eau, roseaux, ponton, barque et canards.</summary>
        private void BuildPond(GameObject parent)
        {
            var center = new Vector3(s_pond.x, 0f, s_pond.y);
            Flat(parent, "Rive", Oval("Etang_Rive", s_pondSize.x + 1.1f, s_pondSize.y + 1.1f, 72, 0.5f), center + Vector3.up * (Ground + 0.012f), Textured("Graviers", new Color32(178, 166, 140, 255), 0.15f, 0.5f, "Rive_Etang"), false);
            Flat(parent, "Eau", Oval("Etang_Eau", s_pondSize.x, s_pondSize.y, 72, 0.5f), center + Vector3.up * (Ground + 0.03f), _art.Lit("Eau_Etang", new Color32(34, 66, 66, 255), 0.96f), false);
            Vector3 Shore(float turn, float away) => center + new Vector3(Mathf.Cos(turn) * (s_pondSize.x + away), Ground, Mathf.Sin(turn) * (s_pondSize.y + away));
            const int stones = 46;
            for (int i = 0; i < stones; i++)
            {
                float turn = i * Mathf.PI * 2f / stones;
                bool isDeck = Mathf.Abs(Mathf.DeltaAngle(turn * Mathf.Rad2Deg, -90f)) < 10f; // le ponton part de la rive sud
                if (isDeck) continue;
                if (i % 3 != 1) HideFarAway(Model("rocher-" + (i % 2 + 1), parent, Shore(turn, 0.35f) + Vector3.down * 0.05f, i * 83f, (i % 2 == 0 ? 0.34f : 0.2f) * (1f + i % 5 * 0.12f)), 0.006f);
                else HideFarAway(Model("herbe-haute", parent, Shore(turn, 0.1f), i * 47f, 1.5f + i % 4 * 0.25f), 0.006f);
                // Mur invisible le long de la rive
                GameObject wall = Group(parent, "Rive_" + i, Shore(turn, 0.2f), -Mathf.Atan2(Mathf.Cos(turn) * s_pondSize.y, -Mathf.Sin(turn) * s_pondSize.x) * Mathf.Rad2Deg);
                Collider(wall, new Vector3(2.1f, 2.4f, 0.3f), new Vector3(0f, 1.2f, 0f));
            }
            Transform deck = Model("ponton", parent, new Vector3(center.x, Ground - 0.13f, center.z - s_pondSize.y - 0.5f), 180f);
            Collider(deck.gameObject, new Vector3(1.75f, 0.1f, 4.2f), new Vector3(0f, 0.275f, -2.1f));
            foreach (float side in new[] { 1f, -1f }) Collider(deck.gameObject, new Vector3(0.1f, 2.4f, 4.2f), new Vector3(side * 0.9f, 1.2f, -2.1f));
            Collider(deck.gameObject, new Vector3(1.8f, 2.4f, 0.1f), new Vector3(0f, 1.2f, -4.15f));
            deck.gameObject.AddComponent<GroundSurface>().Set("footstep", SoundId.PasBois);
            Model("barque", parent, new Vector3(center.x + 2f, Ground + 0.05f, center.z - 4.4f), 12f);
            for (int i = 0; i < 4; i++)
            {
                GameObject duck = Group(parent, "Canard_" + (i + 1), center + new Vector3(-4f + i * 3.2f, Ground + 0.02f, 1.5f));
                Object.DestroyImmediate(_products.Place("animal-canard", duck));
                duck.AddComponent<FloatingDecor>().Set("radius", new Vector2(2.2f + i * 0.5f, 1.4f + i % 2 * 0.8f)).Set("speed", (i % 2 == 0 ? 1f : -1f) * (0.32f + i * 0.05f)).Set("start", i * 1.7f);
            }
        }

        private void BuildPlayground(GameObject parent)
        {
            Surface(Box(parent, "Sol", new Vector3(17f, 0.1f, 13f), new Vector3(0f, Ground - 0.025f, 0f), _art.Lit("Sol_Jeux", new Color32(196, 128, 84, 255), 0.05f), 0f, true), SoundId.PasDur);
            Material wood = _products.Material("Chene");
            foreach (float side in new[] { 1f, -1f })
            {
                Box(parent, "Bord_Long_" + side, new Vector3(17.3f, 0.12f, 0.15f), new Vector3(0f, Ground + 0.05f, side * 6.55f), wood, 0.01f);
                Box(parent, "Bord_Court_" + side, new Vector3(0.15f, 0.12f, 13f), new Vector3(side * 8.55f, Ground + 0.05f, 0f), wood, 0.01f);
            }
            Collider(Model("balancoire", parent, new Vector3(-4f, Ground, 3.2f)).gameObject, new Vector3(4.1f, 2.5f, 0.6f), new Vector3(0f, 1.25f, 0f));
            Transform slide = Model("toboggan", parent, new Vector3(4.6f, Ground, 2.6f), 20f);
            Collider(slide.gameObject, new Vector3(1.4f, 3f, 1.4f), new Vector3(0f, 1.5f, 0f));
            Collider(slide.gameObject, new Vector3(0.7f, 0.9f, 2.5f), new Vector3(0f, 0.45f, -1.9f));
            Collider(Model("bascule", parent, new Vector3(-3.6f, Ground, -3f), 25f).gameObject, new Vector3(2.8f, 0.9f, 0.4f), new Vector3(0f, 0.45f, 0f));
            Bench(parent, new Vector3(3f, Ground, -5.6f), 180f);
        }

        // ---------- Quartier sud ----------

        private void BuildSouth(GameObject parent)
        {
            int[] kinds = { 4, 2, 6, 3, 5, 1, 2, 4 };
            for (int i = 0; i < 7; i++)
            {
                var place = new Vector3(-40.5f + i * 13.5f, Ground, SouthStreet - 13.8f - i % 2 * 1.4f);
                House(parent, "Cerisiers_" + (i + 1), kinds[i], place, 180f);
                Box(parent, "Allee_Cerisiers_" + (i + 1), new Vector3(1.4f, 0.02f, 6.4f), new Vector3(place.x + 1.8f, Ground + 0.002f, SouthStreet - 8f), _concrete, 0f);
                Model("haie", parent, new Vector3(place.x - 3f, Ground, SouthStreet - 5.5f), 0f, 0.9f, 2.2f);
                Tree(parent, 3, new Vector3(place.x - 3.2f, 0f, SouthStreet - 7.4f), i * 71f, 0.95f + i % 3 * 0.08f);
                Tree(parent, i % 4 + 1, new Vector3(place.x + 6.7f, 0f, SouthStreet + 9.5f + i % 2), i * 97f, 0.8f + i % 3 * 0.08f);
            }
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 4; i++)
                {
                    House(parent, $"Traverse_Sud_{(side > 0f ? "Est" : "Ouest")}_{i + 1}", kinds[(i * 3 + (side > 0f ? 2 : 5)) % kinds.Length], new Vector3(side * (LimitX + 7f), Ground, -43f - i * 12.6f), side * 90f);
                    Model("arbre-" + (i % 4 + 1), parent, new Vector3(side * (LimitX + 1.8f), Ground, -36.8f - i * 12.6f), i * 57f, 0.9f);
                }

            // Terrain de basket, derrière les bases
            GameObject court = Group(parent, "Basket", new Vector3(0f, 0f, -41.6f));
            Surface(Box(court, "Sol", new Vector3(16f, 0.1f, 8.6f), new Vector3(0f, Ground - 0.02f, 0f), _art.Lit("Terrain_Basket", new Color32(38, 92, 112, 255), 0.12f), 0f, true), SoundId.PasDur);
            const float top = Ground + 0.032f, line = 0.07f;
            var lines = new List<Block>();
            foreach (float side in new[] { 1f, -1f })
            {
                lines.Add(new Block(new Vector3(15.4f, 0.004f, line), new Vector3(0f, top, side * 4f)));
                lines.Add(new Block(new Vector3(line, 0.004f, 8f), new Vector3(side * 7.7f, top, 0f)));
                lines.Add(new Block(new Vector3(3.6f, 0.004f, line), new Vector3(side * 5.9f, top, 1.4f)));
                lines.Add(new Block(new Vector3(3.6f, 0.004f, line), new Vector3(side * 5.9f, top, -1.4f)));
                lines.Add(new Block(new Vector3(line, 0.004f, 2.8f), new Vector3(side * 4.1f, top, 0f)));
                Transform hoop = Model("panier", court, new Vector3(side * 7.5f, Ground, 0f), side * 90f);
                Collider(hoop.gameObject, new Vector3(0.6f, 3f, 0.6f), new Vector3(0f, 1.5f, 0.9f));
            }
            lines.Add(new Block(new Vector3(line, 0.004f, 8f), new Vector3(0f, top, 0f)));
            Part(court, "Lignes", Blocks("Basket_Lignes", 0f, lines.ToArray()), Vector3.zero, _paint);
        }

        private void BuildCityLights(GameObject parent)
        {
            foreach (float x in new[] { -37f, -12f, 12f, 37f })
            {
                StreetLight(parent, new Vector3(x, Ground, Boulevard + HalfRoad + 0.4f), 0f, true);
                StreetLight(parent, new Vector3(x + 5f, Ground, SouthStreet - HalfRoad - 0.4f), 180f, true);
            }
            foreach (float side in new[] { 1f, -1f })
                foreach (float z in new[] { 60f, 78f, 94f, -30f, -45f, -59f }) StreetLight(parent, new Vector3(side * (Bend - HalfRoad - 0.4f), Ground, z), side > 0f ? -90f : 90f, true);
        }

        // ---------- Formes plates ----------

        private GameObject Flat(GameObject parent, string name, Mesh mesh, Vector3 position, Material material, bool isSolid = true)
        {
            GameObject flat = Part(parent, name, mesh, position, material);
            if (isSolid) flat.AddComponent<MeshCollider>().sharedMesh = flat.GetComponent<MeshFilter>().sharedMesh;
            return flat;
        }

        /// <summary>Ovale posé à plat. « wave » ondule son bord, pour une rive naturelle.</summary>
        private static Mesh Oval(string name, float halfX, float halfZ, int sides, float wave)
        {
            var points = new Vector3[sides + 1];
            var uvs = new Vector2[sides + 1];
            var normals = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            for (int i = 0; i <= sides; i++)
            {
                float turn = i * Mathf.PI * 2f / sides, extra = i == sides ? 0f : wave * (Mathf.Sin(turn * 3f + 1f) + 0.6f * Mathf.Sin(turn * 7f)) * 0.6f;
                points[i] = i == sides ? Vector3.zero : new Vector3(Mathf.Cos(turn) * (halfX + extra), 0f, Mathf.Sin(turn) * (halfZ + extra));
                uvs[i] = new Vector2(points[i].x, points[i].z);
                normals[i] = Vector3.up;
                if (i < sides) (triangles[i * 3], triangles[i * 3 + 1], triangles[i * 3 + 2]) = (sides, (i + 1) % sides, i);
            }
            var mesh = new Mesh { name = name, vertices = points, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
