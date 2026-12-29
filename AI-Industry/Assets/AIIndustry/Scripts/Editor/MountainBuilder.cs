using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using static AIIndustry.Editor.MeshFactory;
using Object = UnityEngine.Object;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit la montagne : les terrains des joueurs sur leur plateau, la route en colimaçon, puis Valcime, le village de la vallée,
    /// avec ses clients et ses deux magasins. Les modèles viennent d'Outils/blender/alpages.py.
    /// </summary>
    internal sealed class MountainBuilder : SceneBuilder
    {
        private const float Ground = -0.06f, RoadTop = Ground - 0.11f, RoadCenter = -13.4f, HalfStreet = 3f, Valley = MountainTerrain.Valley, WalkUp = 0.04f;

        /// <summary>Vitrines des magasins du village.</summary>
        public static readonly Vector3 ClothesFront = new Vector3(14f, Valley + WalkUp, 183f), PetFront = new Vector3(-6f, Valley + WalkUp, 183f);

        /// <summary>Chalets du village : modèle, place, orientation (0 : façade au sud) et client qui y habite.</summary>
        private static readonly (int Kind, float X, float Z, float Yaw, string Customer)[] Chalets =
        {
            // Place du Village, côté sud
            (4, -9f, 140.5f, 180f, "boulanger"), (1, 7f, 141f, 180f, "ecole"), (5, 21f, 141f, 180f, null), (2, 35f, 140.5f, 180f, null),
            // Montée des Sapins
            (3, -42f, 139.8f, 180f, null), (1, -57f, 139.8f, 180f, "guide"), (5, -73f, 139.8f, 180f, null), (3, -90f, 139.8f, 180f, null),
            (5, -45f, 160.2f, 0f, "monteuse"), (2, -62f, 160.4f, 0f, null), (1, -79f, 160.2f, 0f, null), (4, -96f, 160.6f, 0f, null),
            (3, -37.5f, 176f, -90f, null), (1, -37.8f, 205f, -90f, null),
            // Chemin du Torrent
            (5, -10f, 206.6f, 0f, "musicien"), (3, 5f, 206.4f, 0f, null), (1, 20f, 206.6f, 0f, null), (4, 38f, 207f, 0f, "hotel"), (2, 56f, 206.6f, 0f, null), (5, 73f, 206.6f, 0f, null), (3, 90f, 206.4f, 0f, null),
            (1, 62f, 185.4f, 180f, null), (5, 80f, 185.4f, 180f, null), (3, 96f, 185.4f, 180f, null),
            // Route du Belvédère, de l'autre côté du pont
            (2, -82f, 254.4f, 0f, null), (4, -66f, 254.8f, 0f, "station"), (3, -48f, 254f, 0f, null), (5, -8f, 254.2f, 0f, null), (1, 10f, 254.2f, 0f, "meteo"), (2, 29f, 254.4f, 0f, null), (3, 47f, 254f, 0f, null), (4, 67f, 254.8f, 0f, null), (5, 88f, 254.2f, 0f, null),
            (5, -58f, 233.4f, 180f, null), (3, 18f, 233.4f, 180f, null), (1, 38f, 233.4f, 180f, null), (5, 60f, 233.4f, 180f, null),
            // Derrière l'église
            (2, 74f, 160f, 90f, null), (1, 86f, 141f, 180f, null), (3, 62f, 141f, 180f, null)
        };

        private readonly OutsideBuilder _outside;
        private readonly ProductBuilder _products;
        private readonly MountainTerrain _land;
        private readonly Material _road, _packed, _snow, _paving;
        private readonly System.Random _random = new System.Random(1412);

        public MountainBuilder(ArtLibrary art, ProductBuilder products, OutsideBuilder outside) : base(art)
        {
            _outside = outside;
            _products = products;
            _road = outside.FrostedRoad;
            _packed = outside.PackedSnow;
            _snow = products.Material("Neige");
            _paving = outside.Textured("Trottoir", new Color32(214, 222, 236, 255), 0.25f, 0.4f, "Paves_Givres");
            _land = new MountainTerrain(new[]
            {
                Street((-26f, 124f), (-26f, 243f)), Street((-26f, 150f), (MountainTerrain.Tunnel.x - 5.4f, MountainTerrain.Tunnel.y)), Street((-26f, 196f), (103.6f, 196f)), Street((ValleyPlan.BelvedereTurn.x, 244f), (103.6f, 244f)),
                Street((ValleyPlan.East, 196f), (ValleyPlan.East, 244f)) // seconde traversée du torrent : le tour du village est complet
            });
        }

        /// <summary>Maisons vides, une par terrain de joueur.</summary>
        public List<GameObject> FreeHouses { get; } = new List<GameObject>();

        private float Next(float from, float to) => from + (float)_random.NextDouble() * (to - from);

        private static Vector3[] Street((float X, float Z) from, (float X, float Z) to)
        {
            Vector3 a = new Vector3(from.X, Valley, from.Z), b = new Vector3(to.X, Valley, to.Z);
            int count = Mathf.CeilToInt(Vector3.Distance(a, b) / 6f);
            return Enumerable.Range(0, count + 1).Select(i => Vector3.Lerp(a, b, i / (float)count)).ToArray();
        }

        public GameObject Build()
        {
            var root = new GameObject("Montagne");
            BuildLand(Group(root, "Relief"));
            BuildPlateau(Group(root, "Plateau"));
            BuildRoad(Group(root, "Route"));
            BuildVillage(Group(root, "Village"));
            BuildLimits(Group(root, "Limites"));
            PlantTrees(Group(root, "Sapins"));
            PlantFarForest(Group(root, "Foret"));
            Finish(root);
            return root;
        }

        /// <summary>Habille les deux magasins d'un toit enneigé et place les repères de la carte.</summary>
        public void Dress(RegionView region)
        {
            foreach (GameObject shop in new[] { region.Shop.gameObject, region.PetShop.gameObject }) Model("commerce", shop, new Vector3(0f, 0f, -0.3f), 0f, 1f, 1.12f);
            var places = new List<RegionView.Place>
            {
                new RegionView.Place { name = "Fil Rouge, vêtements", position = ClothesFront, icon = "shirt" }, new RegionView.Place { name = "Patte Douce, animalerie", position = PetFront, icon = "paw-print" },
                new RegionView.Place { name = "Belvédère", position = new Vector3(-61f, 0f, RoadCenter), icon = "mountain-snow" }, new RegionView.Place { name = "Église de Valcime", position = new Vector3(47f, Valley, 165f), icon = "map-pin" },
                new RegionView.Place { name = "Aérodrome, vers les îles", position = new Vector3(AirfieldAt.x, Valley, AirfieldAt.y), icon = "plane" },
                new RegionView.Place { name = "Tunnel, vers la ville", position = new Vector3(MountainTerrain.Tunnel.x, Valley, MountainTerrain.Tunnel.y), icon = "signpost" }
            };
            Rect near = MountainTerrain.Near;
            region.Set("lowest", Valley - 0.8f).Define(Rect.MinMaxRect(near.xMin, near.yMin + 10f, near.xMax, near.yMax - 10f), places.ToArray());
        }

        private Transform Model(string id, GameObject parent, Vector3 position, float yaw = 0f, float scale = 1f, float width = 1f) => _outside.Model(id, parent, position, yaw, scale, width);

        private Transform Solid(string id, GameObject parent, Vector3 position, float yaw, Vector3 size, float scale = 1f)
        {
            Transform item = Model(id, parent, position, yaw, scale);
            Collider(item.gameObject, size, new Vector3(0f, size.y / 2f, 0f));
            return item;
        }

        // ---------- Relief ----------

        private void BuildLand(GameObject parent)
        {
            Material material = _art.Relief("Relief_Neige", "Ext_Neige", "Ext_Terre", "Ext_Rocher");
            material.SetColor("_GrassTint", new Color(0.86f, 0.9f, 0.97f));
            material.SetColor("_SoilTint", new Color(0.8f, 0.85f, 0.93f));
            material.SetColor("_RockTint", new Color(0.72f, 0.76f, 0.84f));
            material.SetColor("_SnowTint", new Color(0.86f, 0.9f, 0.97f));
            material.SetFloat("_SnowLine", 100000f);

            // Terrain fin, en carrés : on n'affiche que ceux que l'on regarde.
            const float step = 2f;
            const int size = 28;
            Rect area = MountainTerrain.Near;
            int columns = Mathf.RoundToInt(area.width / step), rows = Mathf.RoundToInt(area.height / step);
            var heights = new float[columns + 3, rows + 3];
            for (int x = 0; x < columns + 3; x++)
                for (int z = 0; z < rows + 3; z++) heights[x, z] = _land.Height(area.xMin + (x - 1) * step, area.yMin + (z - 1) * step);
            for (int cx = 0; cx < columns; cx += size)
                for (int cz = 0; cz < rows; cz += size)
                {
                    int wide = Mathf.Min(size, columns - cx), deep = Mathf.Min(size, rows - cz);
                    var points = new List<Vector3>();
                    var normals = new List<Vector3>();
                    var colors = new List<Color>();
                    var triangles = new List<int>();
                    for (int z = 0; z <= deep; z++)
                        for (int x = 0; x <= wide; x++)
                        {
                            int i = cx + x + 1, k = cz + z + 1;
                            float height = heights[i, k];
                            points.Add(new Vector3(area.xMin + (cx + x) * step, height, area.yMin + (cz + z) * step));
                            normals.Add(new Vector3(heights[i - 1, k] - heights[i + 1, k], 2f * step, heights[i, k - 1] - heights[i, k + 1]).normalized);
                            float hollow = Mathf.Clamp01(0.75f + (height - (heights[i - 1, k] + heights[i + 1, k] + heights[i, k - 1] + heights[i, k + 1]) / 4f) * 0.9f);
                            colors.Add(new Color(0f, Mathf.Lerp(0.55f, 1f, hollow), 0f));
                        }
                    for (int z = 0; z < deep; z++)
                        for (int x = 0; x < wide; x++)
                        {
                            int a = z * (wide + 1) + x, b = a + 1, c = a + wide + 1, d = c + 1;
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    GameObject part = Show(parent, $"Terrain_{cx / size + 1}_{cz / size + 1}", points, normals, colors, triangles, material, ShadowCastingMode.On);
                    part.AddComponent<MeshCollider>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                    Surface(part, SoundId.PasNeige);
                }

            // Au loin, des anneaux de plus en plus larges
            const int turns = 420;
            var rings = new List<float> { -4f };
            for (float at = 0f; at < 640f; at = Mathf.Max(at + 6f, at * 1.05f)) rings.Add(at);
            var far = new List<Vector3>();
            var shade = new List<Color>();
            var faces = new List<int>();
            foreach (float ring in rings)
                for (int i = 0; i <= turns; i++)
                {
                    Vector2 p = MountainTerrain.Around(i / (float)turns, ring);
                    float height = _land.Height(p.x, p.y), hollow = Mathf.Clamp01(0.5f + (height - (_land.Height(p.x + 14f, p.y) + _land.Height(p.x - 14f, p.y) + _land.Height(p.x, p.y + 14f) + _land.Height(p.x, p.y - 14f)) / 4f) * 0.07f);
                    far.Add(new Vector3(p.x, height - (ring < 0f ? 1.5f : 0f), p.y));
                    shade.Add(new Color(0f, Mathf.Lerp(0.5f, 1f, hollow), 0f));
                }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < turns; i++)
                {
                    int a = r * (turns + 1) + i, b = a + 1, c = a + turns + 1, d = c + 1;
                    faces.AddRange(new[] { a, b, c, b, d, c });
                }
            Show(parent, "Sommets", far, null, shade, faces, material, ShadowCastingMode.Off);
        }

        private GameObject Show(GameObject parent, string name, List<Vector3> points, List<Vector3> normals, List<Color> colors, List<int> triangles, Material material, ShadowCastingMode shadows, List<Vector2> uvs = null)
        {
            var mesh = new Mesh { name = "Montagne_" + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            if (colors != null) mesh.SetColors(colors);
            if (uvs != null) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (normals != null) mesh.SetNormals(normals);
            else mesh.RecalculateNormals();
            if (uvs != null) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            GameObject part = Part(parent, name, mesh, Vector3.zero, material);
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = shadows;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            return part;
        }

        // ---------- Plateau des joueurs ----------

        private void BuildPlateau(GameObject parent)
        {
            GameObject ground = Group(parent, "Sols");
            const float west = -46f, east = 49.4f;
            Surface(Box(ground, "Rue", new Vector3(east - west, 0.1f, HalfStreet * 2f), new Vector3((west + east) / 2f, RoadTop - 0.05f, RoadCenter), _road, 0f, true), SoundId.PasDur);
            foreach (float side in new[] { 1f, -1f })
            {
                const float walk = 1.8f, from = -43.2f, to = 49.6f;
                float z = RoadCenter + side * (HalfStreet + walk / 2f);
                Surface(Box(ground, side > 0f ? "Trottoir_Nord" : "Trottoir_Sud", new Vector3(to - from, 0.14f, walk), new Vector3((from + to) / 2f, Ground - 0.07f, z), _packed, 0.02f, true), SoundId.PasNeige);
                // Le terrain ne remonte qu'à deux mètres du trottoir : la neige tassée comble le creux.
                Surface(Box(ground, "Accotement", new Vector3(to - from, 0.36f, 2.6f), new Vector3((from + to) / 2f, Ground - 0.186f, RoadCenter + side * (HalfStreet + walk + 1.3f)), _packed, 0f, true), SoundId.PasNeige);
                for (int i = side > 0f ? 1 : 0; i < 7; i++) Lantern(parent, new Vector3(-46f + i * 14f + (side > 0f ? 0f : 7f), Ground, RoadCenter + side * (HalfStreet + 0.35f)), i % 2 == 0);
            }

            Roundabout(ground, ValleyPlan.PlateauTurn, RoadTop, Ground - 0.004f);
            foreach (float side in new[] { 1f, -1f }) Lantern(parent, new Vector3(-46.4f, Ground, RoadCenter + side * 7.7f), true);

            for (int plot = 0; plot < SharedGame.MaxPlayers; plot++)
            {
                GameObject house = Group(parent, "Chalet_Libre_" + (plot + 1), HomesView.PlotPosition(plot), HomesView.PlotYaw(plot));
                BuildFreeChalet(house, plot % 3 == 0 ? 2 : plot % 3 == 1 ? 5 : 1);
                FreeHouses.Add(house);
            }

            // Entre les terrains, une barrière de bois
            Material wood = _products.Material("BoisVieux");
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 14f, z0 = side > 0f ? -7.6f : -19.2f, z1 = side > 0f ? 6.4f : -33.2f;
                    _outside.Fence(parent, $"Barriere_{(side > 0f ? "Nord" : "Sud")}_{i + 1}", wood, new Vector3(x, Ground, Mathf.Min(z0, z1)), new Vector3(x, Ground, Mathf.Max(z0, z1)));
                }

            // Voisins, belvédère et bonhomme de neige
            int index = 0;
            foreach (float x in new[] { 30f, -31f })
                foreach (float side in new[] { 1f, -1f }) Chalet(parent, "Voisin_" + ++index, index % 5 + 1, new Vector3(x, Ground, side > 0f ? 1.2f : -28f), side > 0f ? 0f : 180f);
            GameObject view = Group(parent, "Belvedere", new Vector3(-60.5f, Ground, RoadCenter));
            Surface(Box(view, "Terrasse", new Vector3(7.4f, 0.12f, 15f), new Vector3(-0.4f, -0.06f, 0f), _paving, 0.02f, true), SoundId.PasDur);
            foreach (float z in new[] { -4.6f, 4.6f }) Solid("longue-vue", view, new Vector3(-2.6f, 0f, z), -90f, new Vector3(0.5f, 1.5f, 0.5f)).gameObject.AddComponent<InfoInteractable>()
                .Set("displayName", "Longue-vue").Set("actionText", "Regarder").Set("message", "Par temps clair, on voit Valcime et son clocher, tout en bas de la route.");
            foreach (float z in new[] { -1.6f, 1.6f }) Solid("banc", view, new Vector3(-1.2f, 0f, z), 90f, new Vector3(1.7f, 0.9f, 0.6f));
            Solid("bonhomme", parent, new Vector3(-40.6f, Ground, -7.4f), 150f, new Vector3(0.9f, 1.9f, 0.9f));
            Solid("bonhomme", parent, new Vector3(24.6f, Ground, -7.8f), 200f, new Vector3(0.9f, 1.9f, 0.9f), 0.8f);
        }

        /// <summary>Chalet vide, sur un terrain identique à celui du joueur.</summary>
        private void BuildFreeChalet(GameObject plot, int kind)
        {
            float depth = new[] { 8f, 8.6f, 7.4f, 9.2f, 7.6f }[kind - 1], width = new[] { 8.4f, 9.4f, 7.6f, 10.4f, 8f }[kind - 1];
            const float front = -2.1f, street = -8.6f;
            GameObject house = Chalet(plot, "Chalet", kind, new Vector3(0f, Ground, front + depth / 2f), 0f);
            float door = kind == 2 ? -width * 0.3f : 0f;
            Surface(Box(plot, "Allee", new Vector3(3f, 0.1f, front - street), new Vector3(kind == 2 ? width * 0.22f : 0f, Ground - 0.045f, (front + street) / 2f), _packed, 0f, true), SoundId.PasNeige);
            GameObject entrance = Group(house, "Porte", new Vector3(door, 0f, -depth / 2f - 0.05f));
            Collider(entrance, new Vector3(1f, 2.1f, 0.16f), new Vector3(0f, 1.1f, 0f));
            entrance.AddComponent<InfoInteractable>().Set("displayName", "Chalet libre").Set("actionText", "Regarder").Set("message", "Ce chalet est libre. En ligne, un autre joueur peut s'y installer.");
            Solid("boite-lettres", plot, new Vector3(-2.6f, Ground, street + 0.35f), 0f, new Vector3(0.3f, 1.4f, 0.44f));
            foreach (float x in new[] { -5.72f, -3.3f, 5.72f }) LowWall(plot, new Vector3(x, Ground, street + 1f), 0f);
            Solid("sapin-neige-3", plot, new Vector3(-5.4f, Ground, -5.4f), kind * 50f, new Vector3(0.6f, 3f, 0.6f), 0.7f);
        }

        /// <summary>Chalet où l'on n'entre pas, mais contre lequel on se cogne. Pignon et porte vers -Z.</summary>
        private GameObject Chalet(GameObject parent, string name, int kind, Vector3 position, float yaw)
        {
            float width = new[] { 8.4f, 9.4f, 7.6f, 10.4f, 8f }[kind - 1], depth = new[] { 8f, 8.6f, 7.4f, 9.2f, 7.6f }[kind - 1];
            GameObject house = Group(parent, name, position, yaw);
            Model("chalet-" + kind, house, Vector3.zero);
            Collider(house, new Vector3(width, 6f, depth), new Vector3(0f, 3f, 0f));
            return house;
        }

        /// <summary>Muret de pierres sèches coiffé de neige, le long de X.</summary>
        private void LowWall(GameObject parent, Vector3 foot, float yaw, float scale = 1f)
        {
            Transform wall = Solid("muret-" + (++_lowWalls % 2 + 1), parent, foot, yaw, new Vector3(2.44f, 0.84f, 0.5f), scale);
            OutsideBuilder.HideFarAway(wall, 0.008f);
        }

        private int _lowWalls;

        private void Lantern(GameObject parent, Vector3 foot, bool isLit)
        {
            Transform lamp = Solid("lanterne", parent, foot, 0f, new Vector3(0.24f, 3.8f, 0.24f));
            if (isLit) _outside.LightAtNight(PointLight(lamp.gameObject, "Lumiere", new Vector3(0f, 3.25f, 0f), new Color(1f, 0.74f, 0.44f), 9f, 13f, false));
        }

        // ---------- Route en colimaçon ----------

        private void BuildRoad(GameObject parent)
        {
            IReadOnlyList<Vector3> road = _land.Road;
            const int length = 24;
            for (int from = 0, part = 1; from < road.Count - 1; from += length, part++)
            {
                int to = Mathf.Min(road.Count - 1, from + length);
                float half = MountainTerrain.HalfRoad;
                GameObject lane = Ribbon(parent, "Chaussee_" + part, road, from, to, new[] { new Vector2(-half - 0.3f, 0f), new Vector2(-half * 0.5f, 0.03f), new Vector2(half * 0.5f, 0.03f), new Vector2(half + 0.3f, 0f) }, _road, 0f);
                lane.AddComponent<MeshCollider>().sharedMesh = lane.GetComponent<MeshFilter>().sharedMesh;
                Surface(lane, SoundId.PasDur);
                foreach (float side in new[] { 1f, -1f })
                {
                    // Neige repoussée par la chenillette
                    var bank = new[] { new Vector2(half - 0.25f, -0.04f), new Vector2(half + 0.15f, 0.16f), new Vector2(half + 0.6f, 0.46f), new Vector2(half + 1.2f, 0.56f), new Vector2(half + 1.9f, 0.34f), new Vector2(half + 3.2f, -0.5f) };
                    if (side < 0f) bank = bank.Select(point => new Vector2(-point.x, point.y)).Reverse().ToArray();
                    Ribbon(parent, $"Talus_{part}_{(side > 0f ? "Droite" : "Gauche")}", road, from, to, bank, _snow, 0.22f);
                }
            }
            // Du côté du vide : glissières. Jalons des deux côtés, et quelques lanternes.
            for (int i = 6; i < road.Count - 14; i++)
            {
                Vector3 along = (road[i + 1] - road[i]).normalized, right = new Vector3(along.z, 0f, -along.x).normalized;
                float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, tilt = Mathf.Asin(along.y) * Mathf.Rad2Deg;
                // La spirale tourne vers la gauche : le vide est à droite.
                Transform rail = Model("glissiere", parent, (road[i] + road[i + 1]) / 2f + right * (MountainTerrain.HalfRoad + 1.35f) + Vector3.up * 0.42f, 0f, 1f, 0.77f);
                rail.localRotation = Quaternion.Euler(-tilt, yaw, 0f) * Quaternion.Euler(0f, -90f, 0f);
                OutsideBuilder.HideFarAway(rail, 0.006f);
                if (i % 6 == 0)
                    foreach (float side in new[] { 1f, -1f }) OutsideBuilder.HideFarAway(Model("jalon", parent, road[i] + right * side * (MountainTerrain.HalfRoad + 0.85f) + Vector3.up * 0.3f, i * 40f), 0.01f);
                if (i % 26 == 13) Lantern(parent, road[i] - right * (MountainTerrain.HalfRoad + 1.5f) + Vector3.up * 0.3f, true);
            }
        }

        /// <summary>Ruban qui suit un tracé. « section » : écart à droite et hauteur de chaque bord.</summary>
        private GameObject Ribbon(GameObject parent, string name, IReadOnlyList<Vector3> path, int from, int to, Vector2[] section, Material material, float rough)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float way = 0f;
            for (int i = 0; i < from; i++) way += Vector3.Distance(path[i], path[i + 1]);
            int fine = rough > 0f ? 3 : 1;
            for (int step = 0; step <= (to - from) * fine; step++)
            {
                float at = from + step / (float)fine;
                int i = Mathf.Min((int)at, path.Count - 2);
                Vector3 place = Vector3.Lerp(path[i], path[i + 1], at - i), side = Vector3.Slerp(Right(path, i), Right(path, i + 1), at - i);
                float distance = way + (at - from) * Vector3.Distance(path[i], path[i + 1]);
                foreach (Vector2 edge in section)
                {
                    Vector3 point = place + side * edge.x + Vector3.up * edge.y;
                    if (rough > 0f && edge.y > 0.1f) point.y += (MountainTerrain.Noise(point.x, point.z, 5f, 3) - 0.5f) * rough * 4f * Mathf.InverseLerp(0f, 0.5f, edge.y);
                    // La neige repoussée s'amincit aux deux bouts de la route, jusque sous le sol.
                    if (rough > 0f) point.y = Mathf.Lerp(place.y - 0.35f, point.y, Mathf.SmoothStep(0f, 1f, Mathf.Min(at, path.Count - 1 - at) / 3f));
                    points.Add(point);
                    uvs.Add(new Vector2(edge.x, distance));
                }
            }
            int wide = section.Length, rows = points.Count / wide;
            for (int row = 0; row + 1 < rows; row++)
                for (int k = 0; k + 1 < wide; k++)
                {
                    int a = row * wide + k, b = a + 1, c = a + wide, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            return Show(parent, name, points, null, null, triangles, material, ShadowCastingMode.On, uvs);
        }

        private static Vector3 Right(IReadOnlyList<Vector3> path, int i)
        {
            Vector3 along = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(0, i - 1)];
            return new Vector3(along.z, 0f, -along.x).normalized;
        }

        /// <summary>Rond-point : chaussée, accotement et îlot planté d'un sapin.</summary>
        private void Roundabout(GameObject parent, Vector2 middle, float road, float verge)
        {
            GameObject turn = Group(parent, "Rond_Point");
            const float edge = ValleyPlan.TurnRadius, island = ValleyPlan.IslandRadius;
            GameObject lane = Ring(turn, "Rond_Chaussee", middle, _road, 0f, new Vector2(island - 0.2f, road), new Vector2(edge, road), new Vector2(edge + 0.3f, road - 0.03f));
            Surface(lane, SoundId.PasDur);
            // L'accotement s'interrompt là où la route arrive, par l'est.
            Surface(Ring(turn, "Rond_Accotement", middle, _packed, HalfStreet + 0.15f, new Vector2(edge - 0.02f, Mathf.Min(road - 0.02f, verge - 0.02f)), new Vector2(edge + 0.04f, verge), new Vector2(edge + 3f, verge), new Vector2(edge + 3.5f, verge - 0.5f)), SoundId.PasNeige);
            Surface(Ring(turn, "Rond_Bordure", middle, _products.Material("PierreGrise"), 0f, new Vector2(island, road - 0.05f), new Vector2(island, road + 0.24f), new Vector2(island - 0.28f, road + 0.26f)), SoundId.PasDur);
            Surface(Ring(turn, "Rond_Neige", middle, _snow, 0f, new Vector2(island - 0.24f, road + 0.24f), new Vector2(island - 0.6f, road + 0.38f), new Vector2(0.9f, road + 0.56f), new Vector2(0.02f, road + 0.62f)), SoundId.PasNeige);
            Transform tree = Model("sapin-neige-2", turn, new Vector3(middle.x, road + 0.4f, middle.y), 40f, 0.8f);
            Collider(tree.gameObject, new Vector3(0.7f, 4f, 0.7f), new Vector3(0f, 2f, 0f));
        }

        /// <summary>Anneau posé au sol. « opening » : demi-largeur laissée libre du côté est. « section » : rayon et hauteur, du centre vers le bord ou l'inverse.</summary>
        private GameObject Ring(GameObject parent, string name, Vector2 middle, Material material, float opening, params Vector2[] section)
        {
            const int sides = 96;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            bool isInward = section[section.Length - 1].x < section[0].x;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                foreach (Vector2 edge in section)
                {
                    var at = new Vector2(middle.x + Mathf.Cos(angle) * edge.x, middle.y + Mathf.Sin(angle) * edge.x);
                    points.Add(new Vector3(at.x, edge.y, at.y));
                    uvs.Add(at);
                }
            }
            int wide = section.Length;
            for (int i = 0; i < sides; i++)
                for (int k = 0; k + 1 < wide; k++)
                {
                    float middleAngle = (i + 0.5f) * 2f * Mathf.PI / sides;
                    if (Mathf.Cos(middleAngle) > 0f && Mathf.Abs(Mathf.Sin(middleAngle)) * section[1].x < opening) continue;
                    int a = i * wide + k, b = a + 1, c = a + wide, d = c + 1;
                    triangles.AddRange(isInward ? new[] { a, b, c, b, d, c } : new[] { a, c, b, b, c, d });
                }
            GameObject ring = Show(parent, name + "_" + (middle.y > 100f ? "Village" : "Plateau"), points, null, null, triangles, material, ShadowCastingMode.On, uvs);
            ring.AddComponent<MeshCollider>().sharedMesh = ring.GetComponent<MeshFilter>().sharedMesh;
            return ring;
        }

        // ---------- Neige sur les routes ----------

        /// <summary>Tapis de neige au-dessus des chaussées : SnowyRoads lui donne son épaisseur pendant les tempêtes.</summary>
        public SnowyRoads BuildSnowCovers()
        {
            var root = new GameObject("Neige_Des_Routes");
            Material material = _art.RoadSnow("Neige_Route", "Ext_Neige");
            var covers = new List<Object>();
            void Cover(string name, IReadOnlyList<Vector3> path, float half)
            {
                const int length = 30;
                for (int from = 0, part = 1; from < path.Count - 1; from += length, part++) covers.Add(Carpet(root, $"{name}_{part}", path, from, Mathf.Min(path.Count - 1, from + length), half, material));
            }
            float width = MountainTerrain.HalfRoad + 0.42f; // jusque sur l'accotement
            Cover("Tapis_Montee", _land.Road.Select(point => point + Vector3.up * 0.05f).ToArray(), width);
            for (int i = 0; i < _land.Streets.Count; i++) Cover("Tapis_Rue_" + (i + 1), Evenly(_land.Streets[i], Valley + 0.085f), width);
            Cover("Tapis_Plateau", Evenly(new[] { new Vector3(ValleyPlan.PlateauTurn.x + ValleyPlan.TurnRadius - 0.6f, 0f, RoadCenter), new Vector3(49.2f, 0f, RoadCenter) }, RoadTop + 0.02f), HalfStreet + 0.02f);
            foreach ((Vector2 middle, float height, string name) in new[] { (ValleyPlan.PlateauTurn, RoadTop + 0.02f, "Plateau"), (ValleyPlan.BelvedereTurn, Valley + 0.09f, "Village") })
            {
                var circle = new List<Vector3>();
                float radius = (ValleyPlan.TurnRadius + ValleyPlan.IslandRadius) / 2f;
                for (int i = 0; i <= 40; i++) circle.Add(new Vector3(middle.x + Mathf.Cos(i * Mathf.PI / 20f) * radius, height, middle.y + Mathf.Sin(i * Mathf.PI / 20f) * radius));
                covers.Add(Carpet(root, "Tapis_Rond_" + name, circle, 0, 40, (ValleyPlan.TurnRadius - ValleyPlan.IslandRadius) / 2f, material));
            }
            return root.AddComponent<SnowyRoads>().Set("area", Rect.MinMaxRect(-146f, -128f, 146f, 252f)).Set("covers", covers.ToArray());
        }

        private static Vector3[] Evenly(IReadOnlyList<Vector3> path, float height)
        {
            Vector3 from = path[0], to = path[path.Count - 1];
            from.y = to.y = height;
            int count = Mathf.CeilToInt(Vector3.Distance(from, to) / 1.2f);
            return Enumerable.Range(0, count + 1).Select(i => Vector3.Lerp(from, to, i / (float)count)).ToArray();
        }

        private Object Carpet(GameObject parent, string name, IReadOnlyList<Vector3> path, int from, int to, float half, Material material)
        {
            const int wide = 19;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = from; i <= to; i++)
                for (int k = 0; k < wide; k++)
                {
                    float side = Mathf.Lerp(-1f, 1f, k / (wide - 1f)) * half;
                    points.Add(path[i] + Right(path, i) * side);
                    uvs.Add(new Vector2(Mathf.Clamp01((half - Mathf.Abs(side)) / 0.5f), 0f)); // le bord s'amincit
                }
            for (int row = 0; row < to - from; row++)
                for (int k = 0; k + 1 < wide; k++)
                {
                    int a = row * wide + k, b = a + 1, c = a + wide, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            GameObject carpet = Show(parent, name, points, null, null, triangles, material, ShadowCastingMode.Off, uvs);
            var renderer = carpet.GetComponent<MeshRenderer>();
            renderer.enabled = false;
            return renderer;
        }

        /// <summary>Milieu de la montée, pour les voitures.</summary>
        public Vector3[] Road => _land.Road.ToArray();

        // ---------- Village ----------

        private static readonly Vector2 AirfieldAt = new Vector2(-26f, 289f);

        /// <summary>Aérodrome au bout de la rue principale, sur un replat déneigé.</summary>
        private void BuildAirfield(GameObject parent)
        {
            new AirfieldBuilder(_art, _outside).Build(Group(parent, "Aerodrome", new Vector3(AirfieldAt.x, Valley + 0.02f, AirfieldAt.y), -90f), "Avion_Montagne", Core.Region.Islands);
            Surface(Box(parent, "Allee_Aerodrome", new Vector3(5f, 0.2f, 26f), new Vector3(AirfieldAt.x, Valley - 0.04f, 261f), _packed, 0f, true), SoundId.PasNeige);
            foreach (float z in new[] { 254f, 266f }) Lantern(parent, new Vector3(AirfieldAt.x + 3.6f, Valley, z), true);
        }

        private void BuildVillage(GameObject parent)
        {
            BuildAirfield(parent);
            GameObject streets = Group(parent, "Rues");
            float half = MountainTerrain.HalfRoad;
            // Croisements : la seconde rue passe un cheveu plus haut, pour ne pas scintiller.
            for (int i = 0; i < _land.Streets.Count; i++)
            {
                Vector3[] path = _land.Streets[i].Select(point => point + Vector3.up * (0.045f + i * 0.004f)).ToArray();
                BuildVerges(streets, i, _land.Streets[i]);
                GameObject lane = Ribbon(streets, "Rue_" + (i + 1), path, 0, path.Length - 1, new[] { new Vector2(-half - 0.4f, -0.02f), new Vector2(-half, 0.012f), new Vector2(half, 0.012f), new Vector2(half + 0.4f, -0.02f) }, _road, 0f);
                lane.AddComponent<MeshCollider>().sharedMesh = lane.GetComponent<MeshFilter>().sharedMesh;
                Surface(lane, SoundId.PasDur);
            }
            // Passages piétons, peints au-dessus de la rue
            var stripes = new List<Block>();
            foreach (Rect zone in ValleyPlan.Crossings)
            {
                bool isAcross = zone.width > zone.height; // on traverse d'ouest en est
                for (float at = -3f; at <= 3.01f; at += 0.86f)
                    stripes.Add(new Block(isAcross ? new Vector3(0.46f, 0.006f, zone.height) : new Vector3(zone.width, 0.006f, 0.46f), new Vector3(zone.center.x + (isAcross ? at : 0f), Valley + 0.076f, zone.center.y + (isAcross ? 0f : at))));
            }
            Part(streets, "Passages", Blocks("Village_Passages", 0f, stripes.ToArray()), Vector3.zero, _art.Lit("Passage_Pieton", new Color32(226, 226, 220, 255), 0.3f));
            Roundabout(streets, ValleyPlan.BelvedereTurn, Valley + 0.066f, Valley + 0.036f);
            BuildSquare(Group(parent, "Place"));
            BuildRiver(Group(parent, "Torrent"));

            GameObject houses = Group(parent, "Chalets");
            foreach ((int kind, float x, float z, float yaw, string customer) in Chalets)
            {
                GameObject house = Chalet(houses, customer != null ? "Client_" + customer : $"Chalet_{x:0}_{z:0}", kind, new Vector3(x, Valley, z), yaw);
                if (customer != null) BuildCustomer(house, kind, customer);
                // Murets de part et d'autre de l'entrée, contre la maison : le bord de la rue reste libre pour les passants
                float front = new[] { 8f, 8.6f, 7.4f, 9.2f, 7.6f }[kind - 1] / 2f + 0.85f;
                foreach (float side in new[] { 1f, -1f })
                    if (kind != 2 || side < 0f) LowWall(house, new Vector3(side * 3.4f, 0f, -front), 0f);
            }

            foreach ((float x, float z) in new[] { (-21f, 134f), (-31f, 145f), (-51f, 155f), (-70f, 145f), (-88f, 155f), (-21f, 172f), (-31f, 190f), (-2f, 201f), (28f, 191f), (48f, 201f), (68f, 191f), (86f, 201f), (-78f, 249f), (-56f, 239f), (-31f, 237f), (0f, 249f), (24f, 239f), (48f, 249f), (78f, 239f) })
                Lantern(parent, new Vector3(x, Valley, z), true);
            GameObject tunnel = Model("tunnel", parent, new Vector3(MountainTerrain.Tunnel.x, Valley + 0.012f, MountainTerrain.Tunnel.y), -90f).gameObject;
            tunnel.AddComponent<TunnelView>().Set("leadsTo", Core.Region.Town);
            _outside.LightAtNight(PointLight(tunnel, "Lumiere", new Vector3(0f, 4.9f, 0.7f), new Color(1f, 0.7f, 0.36f), 6f, 14f, false));
            foreach (float side in new[] { 1f, -1f })
            {
                Lantern(parent, new Vector3(-105f, Valley, MountainTerrain.Tunnel.y + side * 5.6f), true);
                LowWall(parent, new Vector3(MountainTerrain.Tunnel.x + 3f, Valley, MountainTerrain.Tunnel.y + side * 8.2f), side * 28f, 1.15f);
            }
            Solid("panneau-ville", parent, new Vector3(-83.4f, Valley, 156.6f), -90f, new Vector3(2.7f, 2f, 0.3f));
            Solid("panneau-village", parent, new Vector3(-20.4f, Valley, 127f), 0f, new Vector3(2.7f, 2f, 0.3f));
            Solid("bonhomme", parent, new Vector3(-14f, Valley, 151.5f), 30f, new Vector3(0.9f, 1.9f, 0.9f));
            Solid("bonhomme", parent, new Vector3(30f, Valley, 236.5f), 160f, new Vector3(0.9f, 1.9f, 0.9f), 1.15f);
        }

        /// <summary>Accotements de neige tassée : ils comblent le creux entre la chaussée et le terrain. Le pont n'en a pas.</summary>
        private void BuildVerges(GameObject parent, int street, Vector3[] path)
        {
            const float half = MountainTerrain.HalfRoad, river = MountainTerrain.HalfRiver + 1.9f;
            float y = 0.026f + street * 0.002f;
            var flat = new[] { new Vector2(-half - 3.4f, -0.4f), new Vector2(-half - 2.9f, y), new Vector2(half + 2.9f, y), new Vector2(half + 3.4f, -0.4f) };
            bool crosses = path[0].z < MountainTerrain.RiverZ && path[path.Length - 1].z > MountainTerrain.RiverZ;
            var parts = new List<(Vector3 From, Vector3 To)>();
            if (crosses)
            {
                Vector3 On(float z) => new Vector3(path[0].x, Valley, z);
                parts.Add((path[0] + Vector3.forward * 0.6f, On(MountainTerrain.RiverZ - river))); // la montée s'arrête là : rien ne doit dépasser sur elle
                parts.Add((On(MountainTerrain.RiverZ + river), path[path.Length - 1]));
            }
            else
            {
                Vector3 end = path[path.Length - 1];
                end.x = Mathf.Max(end.x, MountainTerrain.Tunnel.x + 0.4f); // pas de neige dans le tunnel
                parts.Add((path[0], end));
            }
            for (int i = 0; i < parts.Count; i++)
            {
                GameObject verge = Ribbon(parent, $"Accotement_{street + 1}_{i + 1}", new[] { parts[i].From, parts[i].To }, 0, 1, flat, _packed, 0f);
                verge.AddComponent<MeshCollider>().sharedMesh = verge.GetComponent<MeshFilter>().sharedMesh;
                Surface(verge, SoundId.PasNeige);
            }
        }

        private const float FountainX = 5f, FountainZ = 164f;

        private void BuildSquare(GameObject square)
        {
            Rect area = Rect.MinMaxRect(-21.6f, 147f, 38f, 183f);
            Surface(Box(square, "Neige", new Vector3(area.width, 0.2f, area.height), new Vector3(area.center.x, Valley + WalkUp - 0.1f, area.center.y), _packed, 0.02f, true), SoundId.PasNeige);
            float y = Valley + WalkUp;
            // Allées déneigées : elles se croisent à la fontaine et mènent aux magasins, à l'église et à la rue.
            const float width = 5.4f, thick = 0.05f;
            Surface(Box(square, "Allee", new Vector3(area.width - 1f, thick, width), new Vector3(area.center.x, y, FountainZ), _paving, 0.01f, false), SoundId.PasDur);
            Surface(Box(square, "Allee", new Vector3(width, thick, area.yMax - FountainZ), new Vector3(FountainX, y, (area.yMax + FountainZ) / 2f), _paving, 0.01f, false), SoundId.PasDur);
            Surface(Box(square, "Allee", new Vector3(12f, thick, 12f), new Vector3(FountainX, y + 0.004f, FountainZ), _paving, 0.01f, false), SoundId.PasDur);
            Solid("fontaine", square, new Vector3(FountainX, y, FountainZ), 0f, new Vector3(3.9f, 1.2f, 3.9f));
            GameObject church = Group(square, "Eglise", new Vector3(47f, y - 0.05f, 165f), 90f);
            Model("eglise", church, Vector3.zero);
            Collider(church, new Vector3(8f, 12f, 13.4f), new Vector3(0f, 6f, 3.5f));
            Collider(church, new Vector3(3.8f, 16f, 3.8f), new Vector3(0f, 8f, -4.2f));
            foreach ((float x, float z, float yaw) in new[] { (0.4f, 164f, 90f), (9.6f, 164f, -90f), (5f, 159.4f, 0f), (5f, 168.6f, 180f) }) Solid("banc", square, new Vector3(x, y, z), yaw + 180f, new Vector3(1.7f, 0.9f, 0.6f));

            // Marché d'hiver : deux rangées d'échoppes face à face, sous les guirlandes.
            float[] stalls = { -15.5f, -10.5f, -5.5f, 15.5f, 20.5f, 25.5f };
            for (int i = 0; i < stalls.Length; i++)
            {
                Solid("echoppe-" + (i % 3 + 1), square, new Vector3(stalls[i], y, FountainZ + 5.2f), 0f, new Vector3(3f, 2.4f, 1.9f));
                Solid("echoppe-" + ((i + 1) % 3 + 1), square, new Vector3(stalls[i], y, FountainZ - 5.2f), 180f, new Vector3(3f, 2.4f, 1.9f));
            }
            for (int i = 0; i < 6; i++)
            {
                float x = -18f + i * 10f;
                foreach (float side in new[] { -3.4f, 3.4f }) if (i != 2 || side < 0f) Lantern(square, new Vector3(x, y, FountainZ + side), true);
                if (i == 5) continue;
                foreach (float side in new[] { -3.4f, 3.4f }) if (i != 1 && i != 2 || side < 0f) Model("guirlande", square, new Vector3(x + 5f, y + 3.1f, FountainZ + side));
            }
            foreach ((float x, float z) in new[] { (-17f, 151f), (31f, 151f), (31f, 178.5f), (18f, 151.5f) }) Solid("sapin-neige-3", square, new Vector3(x, y, z), x * 20f, new Vector3(0.6f, 3f, 0.6f), 0.9f);
        }

        private void BuildRiver(GameObject river)
        {
            const float level = Valley - 1.5f, half = MountainTerrain.HalfRiver + 1.4f, edge = MountainTerrain.HalfRiver + 2f, bridge = 5f, street = -26f;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (float x = -206f; x <= 206f; x += 4f)
            {
                float middle = MountainTerrain.RiverCenter(x);
                foreach (float side in new[] { -1f, 1f })
                {
                    points.Add(new Vector3(x, level, middle + side * half));
                    uvs.Add(new Vector2(x, side * half));
                }
                int n = points.Count;
                if (n > 2) triangles.AddRange(new[] { n - 4, n - 3, n - 2, n - 3, n - 1, n - 2 });
            }
            Show(river, "Eau", points, null, null, triangles, _art.Lit("Torrent", new Color32(44, 92, 112, 255), 0.93f, normalMap: "Enduit_Normales", normalScale: 0.5f, tiling: 0.35f), ShadowCastingMode.Off, uvs);
            Material ice = _products.Material("Glace");
            for (int i = 0; i < 60; i++)
            {
                float x = Next(-150f, 150f), side = Next(0f, 1f) < 0.5f ? -1f : 1f;
                Model("rocher-neige-1", river, new Vector3(x, level - 0.5f, MountainTerrain.RiverCenter(x) + side * Next(1.6f, 4.6f)), Next(0f, 360f), Next(0.4f, 0.9f));
            }
            foreach (float x in new[] { street, ValleyPlan.East })
            {
                Model("pont", river, new Vector3(x, Valley - 0.03f, MountainTerrain.RiverZ), 0f, 1f).localScale = new Vector3(1f, 1f, 1.36f);
                foreach (float side in new[] { 1f, -1f }) Collider(river, new Vector3(0.6f, 3f, 12.6f), new Vector3(x + side * 4.5f, Valley + 1.5f, MountainTerrain.RiverZ));
            }
            Material wood = _products.Material("BoisVieux");
            Rect village = MountainTerrain.Village;
            foreach (float side in new[] { 1f, -1f })
                foreach ((float from, float to) in new[] { (village.xMin, street - bridge), (street + bridge, ValleyPlan.East - bridge), (ValleyPlan.East + bridge, village.xMax) })
                {
                    float z = MountainTerrain.RiverZ + side * edge;
                    _outside.Fence(river, $"Barriere_{(side > 0f ? "Nord" : "Sud")}_{from:0}", wood, new Vector3(from, Valley, z), new Vector3(to, Valley, z));
                    Collider(river, new Vector3(to - from, 3f, 0.2f), new Vector3((from + to) / 2f, Valley + 1.5f, z));
                }
        }

        /// <summary>Porte d'un client : on lui remet son PC ici. Un faisceau la signale quand une livraison l'attend.</summary>
        private void BuildCustomer(GameObject house, int kind, string id)
        {
            CustomerDefinition customer = OrderCatalog.Find(id);
            float depth = new[] { 8f, 8.6f, 7.4f, 9.2f, 7.6f }[kind - 1];
            GameObject door = Group(house, "Livraison", new Vector3(0f, 0f, -depth / 2f - 0.06f));
            Collider(door, new Vector3(1.3f, 2.3f, 0.22f), new Vector3(0f, 1.15f, 0f));
            Box(house, "Plaque", new Vector3(0.5f, 0.3f, 0.03f), new Vector3(-0.95f, 1.55f, -depth / 2f - 0.05f), _products.Material("BoisMiel"), 0.01f);
            Box(house, "Paillasson", new Vector3(1.2f, 0.03f, 0.7f), new Vector3(0f, 0.03f, -depth / 2f - 0.6f), _art.Lit("Magasin_Paillasson", new Color32(52, 50, 50, 255), 0.03f), 0.006f);
            GameObject beacon = Group(door, "Signal", new Vector3(0f, 0f, -1.5f));
            Mesh column = Lathe("Signal_Livraison", 40, new Vector2(0.75f, 0f), new Vector2(0.75f, 22f));
            Part(beacon, "Faisceau", column, Vector3.zero, _art.Beacon("Signal_Livraison", new Color(1f, 0.62f, 0.2f, 0.5f))).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Part(beacon, "Anneau", Lathe("Signal_Anneau", 48, new Vector2(0.62f, 0.045f), new Vector2(0.8f, 0.045f)), Vector3.zero, _art.Emissive("Signal_Anneau", new Color32(255, 158, 52, 255), 2.4f));
            beacon.SetActive(false);
            door.AddComponent<CustomerView>().Set("displayName", customer.Name).Set("customerId", id).Set("beacon", beacon).Set("highlightRenderers", new Object[] { beacon.GetComponentInChildren<Renderer>(true) });
        }

        // ---------- Limites ----------

        private void BuildLimits(GameObject limits)
        {
            // Garde-fou autour du plateau, ouvert là où part la route
            const int sides = 96;
            var ends = new List<Vector3>();
            bool wasOpen = false;
            for (int i = 0; i <= sides; i++)
            {
                Vector3 At(float turn, float away)
                {
                    float angle = turn * 2f * Mathf.PI / sides;
                    return new Vector3(Mathf.Cos(angle) * (62f + away), Ground, RoadCenter + Mathf.Sin(angle) * (31f + away));
                }
                Vector3 a = At(i, 2.4f), b = At(i + 1, 2.4f), middle = (a + b) / 2f;
                bool isOpen = _land.ToRoad(middle.x, middle.z, out _) < MountainTerrain.HalfRoad + 2.6f;
                if (i > 0 && isOpen != wasOpen) ends.Add(a);
                wasOpen = isOpen;
                if (isOpen || i == sides) continue;
                Wall(limits, a, b, 6f);
                float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg - 90f;
                Model("glissiere", limits, middle, yaw, 1f, Vector3.Distance(a, b) / 4f);
            }
            // Le long de la route, des deux côtés
            IReadOnlyList<Vector3> road = _land.Road;
            bool isJoined = false;
            for (int i = 0; i + 2 < road.Count; i += 2)
            {
                if (MountainTerrain.FromPlateau(road[i].x, road[i].z) < 0.5f && i < 20) continue;
                foreach (float side in new[] { 1f, -1f })
                {
                    float away = side * (MountainTerrain.HalfRoad + 0.35f); // au pied de la neige repoussée : on bute dessus, on ne passe plus au travers
                    Vector3 start = road[i] + Right(road, i) * away;
                    Wall(limits, start, road[i + 2] + Right(road, i + 2) * away, 5f);
                    if (!isJoined) Wall(limits, ends.OrderBy(end => (end - start).sqrMagnitude).First(), start, 5f); // ferme l'angle entre le plateau et la route
                }
                isJoined = true;
            }
            // Autour du village
            Rect area = MountainTerrain.Village;
            float y = Valley, gap = MountainTerrain.HalfRoad + 1.2f;
            Wall(limits, new Vector3(area.xMin, y, area.yMin), new Vector3(-26f - gap, y, area.yMin), 6f);
            Wall(limits, new Vector3(-26f + gap, y, area.yMin), new Vector3(area.xMax, y, area.yMin), 6f);
            // Au nord, le mur contourne l'aérodrome.
            Rect field = MountainTerrain.Airfield;
            Wall(limits, new Vector3(area.xMin, y, area.yMax), new Vector3(field.xMin, y, area.yMax), 6f);
            Wall(limits, new Vector3(field.xMin, y, area.yMax), new Vector3(field.xMin, y, field.yMax - 4f), 6f);
            Wall(limits, new Vector3(field.xMin, y, field.yMax - 4f), new Vector3(field.xMax, y, field.yMax - 4f), 6f);
            Wall(limits, new Vector3(field.xMax, y, field.yMax - 4f), new Vector3(field.xMax, y, area.yMax), 6f);
            Wall(limits, new Vector3(field.xMax, y, area.yMax), new Vector3(area.xMax, y, area.yMax), 6f);
            // À l'ouest, la rue continue entre deux murs jusqu'au fond du tunnel.
            float street = MountainTerrain.Tunnel.y, back = MountainTerrain.Tunnel.x - TunnelView.Depth + 0.3f;
            foreach (float side in new[] { 1f, -1f })
            {
                float edge = street + side * (TunnelView.HalfWidth + 0.15f);
                Wall(limits, new Vector3(area.xMin, y, side > 0f ? area.yMax : area.yMin), new Vector3(area.xMin, y, edge), 6f);
                Wall(limits, new Vector3(area.xMin, y, edge), new Vector3(back, y, edge), 6f);
            }
            Wall(limits, new Vector3(back, y, street - TunnelView.HalfWidth), new Vector3(back, y, street + TunnelView.HalfWidth), 6f);
            Wall(limits, new Vector3(area.xMax, y, area.yMin), new Vector3(area.xMax, y, area.yMax), 6f);
            // Au bout des rues, une barrière : on comprend que la route est fermée.
            foreach ((float x, float z) in new[] { (area.xMax, 196f), (area.xMax, 244f) })
                for (int k = -1; k <= 1; k++) Solid("barrage", limits, new Vector3(x - Mathf.Sign(x) * 1.2f, y + 0.04f, z + k * 3f), Mathf.Sign(x) * 90f, new Vector3(2.9f, 1.4f, 0.4f));
        }

        /// <summary>Mur invisible entre deux points.</summary>
        private static void Wall(GameObject parent, Vector3 from, Vector3 to, float height)
        {
            Vector3 along = to - from;
            var wall = new GameObject("Mur");
            wall.transform.SetParent(parent.transform, false);
            wall.transform.SetLocalPositionAndRotation((from + to) / 2f + Vector3.up * (height / 2f - 1f), Quaternion.Euler(0f, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 0f));
            Collider(wall, new Vector3(0.3f, height + Mathf.Abs(along.y), new Vector2(along.x, along.z).magnitude + 0.3f), Vector3.zero);
            wall.layer = LayerMask.NameToLayer("Ignore Raycast"); // on peut viser à travers
        }

        // ---------- Forêt ----------

        /// <summary>Vrais sapins et rochers près de la route, du plateau et du village.</summary>
        private void PlantTrees(GameObject parent)
        {
            var taken = new List<Vector2>();
            bool Take(Vector2 p, float room)
            {
                if (taken.Exists(other => (other - p).sqrMagnitude < room * room)) return false;
                taken.Add(p);
                return true;
            }
            void Plant(Vector2 p)
            {
                int n = taken.Count;
                bool isRock = n % 8 == 0;
                float height = _land.Height(p.x, p.y);
                Transform item = Model(isRock ? "rocher-neige-" + (n % 16 / 8 + 1) : "sapin-neige-" + (n % 3 + 1), parent, new Vector3(p.x, height - 0.2f, p.y), Next(0f, 360f), isRock ? Next(0.6f, 1.3f) : Next(0.75f, 1.2f));
                OutsideBuilder.HideFarAway(item, 0.012f);
            }
            IReadOnlyList<Vector3> road = _land.Road;
            for (int tries = 0; tries < 3000 && taken.Count < 190; tries++)
            {
                int i = _random.Next(4, road.Count - 12);
                float side = Next(0f, 1f) < 0.6f ? -1f : 1f; // surtout côté montagne : le vide garde sa vue
                Vector3 p = road[i] + Right(road, i) * side * Next(9f, 19f);
                if (_land.ToRoad(p.x, p.z, out _) < 8.6f || MountainTerrain.FromPlateau(p.x, p.z) < 6f || !Take(new Vector2(p.x, p.z), 4.2f)) continue;
                Plant(new Vector2(p.x, p.z));
            }
            // Bords est et ouest du plateau
            for (int tries = 0; tries < 900 && taken.Count < 235; tries++)
            {
                var p = new Vector2(Next(-58f, 58f), Next(-42f, 15f));
                if (Mathf.Abs(p.x) < 38f && p.y > -41f && p.y < 12f || Mathf.Abs(p.y - RoadCenter) < 7.5f || (p - ValleyPlan.PlateauTurn).magnitude < 12f || MountainTerrain.FromPlateau(p.x, p.y) > -1f || _land.ToRoad(p.x, p.y, out _) < 9f || !Take(p, 4.4f)) continue;
                Plant(p);
                Collider(parent, new Vector3(0.6f, 3f, 0.6f), new Vector3(p.x, 1.4f, p.y));
            }
            // Entre les chalets et autour du village
            Rect area = MountainTerrain.Village;
            for (int tries = 0; tries < 4000 && taken.Count < 330; tries++)
            {
                var p = new Vector2(Next(area.xMin + 2f, area.xMax - 2f), Next(area.yMin + 2f, area.yMax - 2f));
                bool isFree = _land.ToRoad(p.x, p.y, out _) > 8f && !(Mathf.Abs(p.x - AirfieldAt.x) < 7f && p.y > 244f) && !(MountainTerrain.Airfield.xMin < p.x && p.x < MountainTerrain.Airfield.xMax && p.y > 266f) && (p - ValleyPlan.BelvedereTurn).magnitude > 11f && Mathf.Abs(p.y - MountainTerrain.RiverZ) > 8f && !Rect.MinMaxRect(-24f, 145f, 62f, 194f).Contains(p);
                foreach (var chalet in Chalets) isFree &= (new Vector2(chalet.X, chalet.Z) - p).magnitude > 8.4f;
                if (!isFree || !Take(p, 4f)) continue;
                Plant(p);
                Collider(parent, new Vector3(0.6f, 3f, 0.6f), new Vector3(p.x, Valley + 1.4f, p.y));
            }
        }

        /// <summary>Milliers de sapins lointains : trois images croisées chacun, réunis par secteur.</summary>
        private void PlantFarForest(GameObject parent)
        {
            const int sectors = 16, wanted = 11000;
            Material material = _art.Foliage("Foret_Enneigee", "Plante_ForetNeige", new Color32(236, 240, 250, 255), 0.3f);
            var points = Enumerable.Range(0, sectors).Select(_ => new List<Vector3>()).ToArray();
            var normals = points.Select(_ => new List<Vector3>()).ToArray();
            var uvs = points.Select(_ => new List<Vector2>()).ToArray();
            var colors = points.Select(_ => new List<Color>()).ToArray();
            var triangles = points.Select(_ => new List<int>()).ToArray();
            Rect near = MountainTerrain.Near;
            for (int planted = 0, tries = 0; planted < wanted && tries < wanted * 12; tries++)
            {
                Vector2 p = Next(0f, 1f) < 0.42f ? new Vector2(Next(near.xMin, near.xMax), Next(near.yMin, near.yMax)) : MountainTerrain.Around(Next(0f, 1f), Mathf.Lerp(0f, 300f, Mathf.Pow(Next(0f, 1f), 1.4f)));
                float height = _land.Height(p.x, p.y);
                if (Next(0f, 1f) > _land.Woods(p.x, p.y, height) || Mathf.Abs(_land.Height(p.x + 2f, p.y) - height) + Mathf.Abs(_land.Height(p.x, p.y + 2f) - height) > 3.8f) continue;
                planted++;
                int kind = _random.Next(2);
                float tall = (kind == 0 ? 12f : 9.4f) * Next(0.75f, 1.3f), wide = tall / 2f, yaw = Next(0f, Mathf.PI), shade = Next(0.62f, 1f);
                int s = (int)(Mathf.Repeat(Mathf.Atan2(p.y - 90f, p.x) / (2f * Mathf.PI), 0.9999f) * sectors);
                var foot = new Vector3(p.x, height - 0.5f, p.y);
                for (int plane = 0; plane < 3; plane++)
                {
                    float angle = yaw + plane * Mathf.PI / 3f;
                    Vector3 across = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (wide / 2f);
                    int first = points[s].Count;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        bool right = corner == 1 || corner == 2, up = corner >= 2;
                        points[s].Add(foot + across * (right ? 1f : -1f) + (up ? Vector3.up * tall : Vector3.zero));
                        normals[s].Add((across.normalized * (right ? 0.75f : -0.75f) + Vector3.up * (up ? 1f : 0.45f)).normalized);
                        uvs[s].Add(new Vector2((kind + (right ? 0.995f : 0.005f)) / 2f, up ? 1f : 0f));
                        colors[s].Add(new Color(shade * (up ? 1f : 0.66f), 0f, 0f));
                    }
                    triangles[s].AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }
            }
            for (int i = 0; i < sectors; i++) Show(parent, "Foret_" + (i + 1), points[i], normals[i], colors[i], triangles[i], material, ShadowCastingMode.Off, uvs[i]);
        }
    }
}
