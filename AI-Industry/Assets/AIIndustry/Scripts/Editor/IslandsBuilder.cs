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
    /// Construit l'archipel : la mer, l'île des joueurs avec sa rue, ses plages et son port, puis six petites îles que l'on rejoint en bateau.
    /// Les modèles viennent d'Outils/blender/tropiques.py, les places d'IslandsPlan et le relief d'IslandsTerrain.
    /// </summary>
    internal sealed class IslandsBuilder : SceneBuilder
    {
        private const float Ground = -0.06f, RoadTop = TownLife.RoadY, RoadZ = IslandsPlan.RoadZ, HalfStreet = 3f, Walk = 1.8f, RoadWest = -46f, RoadEast = IslandsPlan.Ferry - 7.9f, Deck = IslandsPlan.Deck;

        public static readonly Vector3 ClothesFront = new Vector3(48f, Ground, -6.4f), PetFront = new Vector3(70f, Ground, -6.4f);

        /// <summary>Bungalows : largeur, profondeur et hauteur de la terrasse, comme dans tropiques.py. La terrasse occupe 2,2 m devant.</summary>
        private static readonly Dictionary<string, (float Width, float Depth, float Floor)> s_houses = new Dictionary<string, (float, float, float)>
        {
            ["bungalow-1"] = (7.4f, 6.2f, 0.5f), ["bungalow-2"] = (8.6f, 6.8f, 0.5f), ["bungalow-3"] = (6.6f, 5.8f, 0.5f), ["bungalow-4"] = (7.8f, 6.4f, 0.5f), ["bungalow-eau"] = (6.4f, 5.6f, 0.02f)
        };

        private readonly OutsideBuilder _outside;
        private readonly ProductBuilder _products;
        private readonly CustomerRoomBuilder _rooms;
        private readonly Material _road, _walk, _drive;
        private readonly System.Random _random = new System.Random(2035);
        private readonly List<(Vector2 At, float Room)> _taken = new List<(Vector2, float)>();

        public IslandsBuilder(ArtLibrary art, ProductBuilder products, OutsideBuilder outside) : base(art)
        {
            _outside = outside;
            _products = products;
            _rooms = new CustomerRoomBuilder(art, products, outside);
            _road = outside.Textured("Bitume", new Color32(214, 206, 194, 255), 0.2f, 0.4f, "Route_Des_Iles");
            _walk = outside.Textured("Corail", new Color32(244, 236, 222, 255), 0.15f, 0.35f, "Trottoir_Corail");
            _drive = outside.Textured("Sable", new Color32(238, 230, 214, 255), 0.08f, 0.5f, "Sable_Tasse");
        }

        /// <summary>Bungalows vides, un par terrain de joueur.</summary>
        public List<GameObject> FreeHouses { get; } = new List<GameObject>();

        private float Next(float from, float to) => from + (float)_random.NextDouble() * (to - from);

        public GameObject Build()
        {
            var root = new GameObject("Iles");
            BuildLand(Group(root, "Relief"));
            BuildStreet(Group(root, "Rue"));
            BuildPlots(Group(root, "Terrains"));
            BuildPort(Group(root, "Port"));
            BuildCentre(Group(root, "Quai_Du_Lagon"));
            BuildBeaches(Group(root, "Plages"));
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets) BuildIslet(Group(root, "Ilot_" + islet.Customer, new Vector3(islet.Center.x, 0f, islet.Center.y), islet.Dock), islet);
            Plant(Group(root, "Palmiers"));
            BuildJungle(Group(root, "Jungle"));
            Finish(root);
            // Ce qui bouge n'est pas figé avec le décor.
            BuildSea(Group(root, "Mer"));
            BuildAirfield(Group(root, "Aerodrome", new Vector3(IslandsPlan.Airfield.x, Ground, IslandsPlan.Airfield.y), -90f));
            BuildBuoys(Group(root, "Balises"));
            BuildSeagulls(Group(root, "Mouettes"));
            BuildSmoke(Group(root, "Fumee_Du_Volcan"));
            _storm = new StormBuilder(_art).Build(root);
            return root;
        }

        private SeaStorm _storm;

        /// <summary>Coiffe les deux magasins de chaume et place les repères de la carte.</summary>
        public void Dress(RegionView region)
        {
            region.Set("storm", _storm);
            foreach (GameObject shop in new[] { region.Shop.gameObject, region.PetShop.gameObject }) Model("boutique", shop, new Vector3(0f, 0f, 0f));
            var places = new List<RegionView.Place>
            {
                new RegionView.Place { name = "Fil Rouge, vêtements", position = ClothesFront, icon = "shirt" }, new RegionView.Place { name = "Patte Douce, animalerie", position = PetFront, icon = "paw-print" },
                new RegionView.Place { name = "Aérodrome, vers la ville et la montagne", position = new Vector3(IslandsPlan.Airfield.x, 0f, IslandsPlan.Airfield.y), icon = "plane" },
                new RegionView.Place { name = "Ferry, vers la ville", position = new Vector3(IslandsPlan.Ferry, 0f, RoadZ), icon = "ship" }
            };
            places.AddRange(IslandsPlan.Islets.Select(islet => new RegionView.Place { name = islet.Name, position = new Vector3(islet.Center.x, 0f, islet.Center.y), icon = "tree-palm" }));
            region.Set("lowest", SeaView.Level - 3.2f).Define(Rect.MinMaxRect(-360f, -290f, 320f, 240f), places.ToArray());
        }

        private Transform Model(string id, GameObject parent, Vector3 position, float yaw = 0f, float scale = 1f) => _outside.Model(id, parent, position, yaw, scale);

        private Transform Solid(string id, GameObject parent, Vector3 position, float yaw, Vector3 size, float scale = 1f)
        {
            Transform item = Model(id, parent, position, yaw, scale);
            Collider(item.gameObject, size, new Vector3(0f, size.y / 2f, 0f));
            return item;
        }

        private void Take(Transform place, float room) => _taken.Add((new Vector2(place.position.x, place.position.z), room));

        // ---------- Relief et mer ----------

        private void BuildLand(GameObject parent)
        {
            Material Land(string name, Color rock)
            {
                Material material = _art.Relief(name, "Ext_Gazon", "Ext_Sable", "Ext_Rocher");
                material.SetColor("_GrassTint", new Color(0.86f, 0.98f, 0.62f));
                material.SetColor("_SoilTint", new Color(1.02f, 0.97f, 0.88f));
                material.SetColor("_RockTint", rock);
                material.SetFloat("_SnowLine", 100000f);
                return material;
            }
            Material sand = Land("Relief_Iles", new Color(0.92f, 0.86f, 0.78f)), lava = Land("Relief_Volcan", new Color(0.42f, 0.36f, 0.34f));
            Vector2 half = IslandsPlan.Half + new Vector2(42f, 42f);
            Relief(parent, "Ile_Principale", Rect.MinMaxRect(IslandsPlan.Center.x - half.x - 86f, IslandsPlan.Center.y - half.y, IslandsPlan.Center.x + half.x, IslandsPlan.Center.y + half.y), 2f, sand);
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets)
            {
                float reach = islet.Radius + 36f;
                Relief(parent, "Ile_" + islet.Customer, new Rect(islet.Center.x - reach, islet.Center.y - reach, reach * 2f, reach * 2f), islet.Radius > 60f ? 2.5f : 1.8f, islet.Radius > 60f ? lava : sand);
            }
        }

        private void Relief(GameObject parent, string name, Rect area, float step, Material material)
        {
            const int size = 30;
            int columns = Mathf.CeilToInt(area.width / step), rows = Mathf.CeilToInt(area.height / step);
            var heights = new float[columns + 3, rows + 3];
            for (int x = 0; x < columns + 3; x++)
                for (int z = 0; z < rows + 3; z++) heights[x, z] = IslandsTerrain.Height(area.xMin + (x - 1) * step, area.yMin + (z - 1) * step);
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
                            var at = new Vector3(area.xMin + (cx + x) * step, height, area.yMin + (cz + z) * step);
                            points.Add(at);
                            normals.Add(new Vector3(heights[i - 1, k] - heights[i + 1, k], 2f * step, heights[i, k - 1] - heights[i, k + 1]).normalized);
                            // Le sable que la vague vient de mouiller est plus sombre.
                            float wet = Mathf.InverseLerp(SeaView.Level + 0.34f, SeaView.Level + 0.05f, height), shade = Mathf.Lerp(1f, 0.35f, wet);
                            colors.Add(new Color(IslandsTerrain.Sand(at.x, at.z, height), shade, 0f));
                        }
                    for (int z = 0; z < deep; z++)
                        for (int x = 0; x < wide; x++)
                        {
                            int a = z * (wide + 1) + x, b = a + 1, c = a + wide + 1, d = c + 1;
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    if (points.All(point => point.y < SeaView.Level - 6f)) continue; // trop profond pour se voir
                    GameObject part = Show(parent, $"{name}_{cx / size + 1}_{cz / size + 1}", points, normals, colors, triangles, material, ShadowCastingMode.On);
                    part.AddComponent<MeshCollider>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                    Surface(part, SoundId.PasSable);
                }
        }

        private GameObject Show(GameObject parent, string name, List<Vector3> points, List<Vector3> normals, List<Color> colors, List<int> triangles, Material material, ShadowCastingMode shadows, List<Vector2> uvs = null)
        {
            var mesh = new Mesh { name = "Iles_" + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            if (colors != null) mesh.SetColors(colors);
            if (uvs != null) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (normals != null) mesh.SetNormals(normals);
            else mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject part = Part(parent, name, mesh, Vector3.zero, material);
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = shadows;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            return part;
        }

        /// <summary>Une grille fine autour des îles, dont les mailles s'élargissent jusqu'à l'horizon.</summary>
        private void BuildSea(GameObject sea)
        {
            var steps = new List<float>();
            const float fine = 460f;
            for (float at = 0f; at < fine; at += 4f) steps.Add(at);
            for (float at = fine; at < 5200f; at *= 1.22f) steps.Add(at);
            float[] line = steps.Skip(1).Select(at => -at).Reverse().Concat(steps).ToArray();
            int count = line.Length;
            var points = new List<Vector3>();
            foreach (float z in line)
                foreach (float x in line) points.Add(new Vector3(IslandsPlan.Center.x + x, SeaView.Level, IslandsPlan.Center.y + z));
            // En carrés : la caméra n'en dessine que ce qu'elle voit.
            const int size = 58;
            Material material = _art.Sea("Mer");
            for (int cx = 0; cx < count - 1; cx += size)
                for (int cz = 0; cz < count - 1; cz += size)
                {
                    int wide = Mathf.Min(size, count - 1 - cx), deep = Mathf.Min(size, count - 1 - cz);
                    var part = new List<Vector3>();
                    var triangles = new List<int>();
                    for (int z = 0; z <= deep; z++)
                        for (int x = 0; x <= wide; x++) part.Add(points[(cz + z) * count + cx + x]);
                    for (int z = 0; z < deep; z++)
                        for (int x = 0; x < wide; x++)
                        {
                            int a = z * (wide + 1) + x, b = a + 1, c = a + wide + 1, d = c + 1;
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    Show(sea, $"Eau_{cx / size + 1}_{cz / size + 1}", part, null, null, triangles, material, ShadowCastingMode.Off);
                }
            sea.AddComponent<SeaView>();
        }

        /// <summary>Piste sur une langue de sable, à l'ouest du rond-point.</summary>
        private void BuildAirfield(GameObject field)
        {
            new AirfieldBuilder(_art, _outside).Build(field, "Avion_Iles", Core.Region.Town, Core.Region.Mountain);
            for (float x = -168f; x <= -62f; x += 6f)
                foreach (float z in new[] { -12f, -4f, 4f, 12f }) _taken.Add((new Vector2(x, z), 6f));
            // Allée depuis le rond-point
            Vector2 from = IslandsPlan.Turn + new Vector2(-6.6f, 2f), to = IslandsPlan.Airfield + new Vector2(28f, -15f), along = to - from;
            GameObject path = Group(field.transform.parent.gameObject, "Allee_Aerodrome", new Vector3((from.x + to.x) / 2f, 0f, (from.y + to.y) / 2f), Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg);
            Surface(Box(path, "Dalle", new Vector3(4.4f, 0.3f, along.magnitude + 3f), new Vector3(0f, Ground - 0.12f, 0f), _drive, 0f, true), SoundId.PasSable);
        }

        private void BuildBuoys(GameObject parent)
        {
            // Un chenal part du port, et chaque île a la sienne.
            foreach ((float x, float z, bool isRed) in new[] { (96f, 62f, true), (106f, 58f, false), (112f, 96f, true), (122f, 92f, false), (150f, -52f, true), (144f, -62f, false), (-92f, -50f, true), (-94f, -40f, false), (-30f, 80f, true), (-20f, 82f, false), (0f, -96f, true), (10f, -96f, false) })
                Buoy(x, z, isRed);
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets)
            {
                Vector2 way = islet.Way, side = new Vector2(way.y, -way.x), gate = islet.Center + way * (islet.Radius + 32f);
                Buoy(gate.x + side.x * 7f, gate.y + side.y * 7f, true);
                Buoy(gate.x - side.x * 7f, gate.y - side.y * 7f, false);
            }

            void Buoy(float x, float z, bool isRed)
            {
                Transform buoy = Model(isRed ? "balise-rouge" : "balise-verte", parent, new Vector3(x, SeaView.Level, z), x * 31f);
                Collider(buoy.gameObject, new Vector3(1.2f, 2.2f, 1.2f), new Vector3(0f, 0.8f, 0f));
                buoy.gameObject.AddComponent<Buoy>();
                _outside.LightAtNight(PointLight(buoy.gameObject, "Feu", new Vector3(0f, 2.5f, 0f), isRed ? new Color(1f, 0.2f, 0.14f) : new Color(0.2f, 1f, 0.4f), 5f, 9f, false));
            }
        }

        private void BuildSeagulls(GameObject parent)
        {
            foreach ((float x, float z, float y, float radius) in new[] { (14f, 44f, 11f, 26f), (52f, 40f, 15f, 32f), (100f, 10f, 12f, 22f), (118f, -30f, 17f, 28f), (-40f, 34f, 13f, 24f), (0f, -72f, 12f, 27f), (60f, -66f, 16f, 30f), (130f, 176f, 20f, 26f), (-62f, 156f, 12f, 24f), (188f, -176f, 14f, 26f), (250f, 40f, 12f, 24f), (-22f, -212f, 13f, 28f) })
            {
                Transform bird = Model("mouette", parent, new Vector3(x, y, z), 0f, 1.25f);
                bird.gameObject.AddComponent<Seagull>().Set("left", bird.Find("Piece_AileG")).Set("right", bird.Find("Piece_AileD")).Set("radius", radius).Set("speed", 6f + radius * 0.06f);
            }
        }

        private void BuildSmoke(GameObject parent)
        {
            IslandsPlan.Islet volcano = IslandsPlan.Islets.First(islet => islet.Hill > 40f);
            parent.transform.position = new Vector3(volcano.Top.x, IslandsTerrain.Height(volcano.Top.x, volcano.Top.y) + 1f, volcano.Top.y);
            Part(parent, "Lave", Lathe("Volcan_Lave", 28, new Vector2(0.01f, 0.4f), new Vector2(6f, 0f)), Vector3.zero, _art.Emissive("Volcan_Lave", new Color32(255, 92, 24, 255), 3f)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObject holder = Group(parent, "Fumee", new Vector3(0f, 6f, 0f));
            holder.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var smoke = holder.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(22f, 30f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(9f, 15f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.7f, 0.7f, 0.42f), new Color(0.92f, 0.9f, 0.88f, 0.3f));
            main.maxParticles = 90;
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = 2.6f;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 3f;
            ParticleSystem.ForceOverLifetimeModule wind = smoke.forceOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = 0.13f;
            wind.z = 0.05f;
            ParticleSystem.SizeOverLifetimeModule grows = smoke.sizeOverLifetime;
            grows.enabled = true;
            grows.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.2f));
            ParticleSystem.ColorOverLifetimeModule fade = smoke.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.colorKeys = new[] { new GradientColorKey(new Color(1f, 0.82f, 0.7f), 0f), new GradientColorKey(Color.white, 0.12f), new GradientColorKey(Color.white, 1f) };
            gradient.alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) };
            fade.color = gradient;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _art.SnowDust("Neige_Poudre");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.maxParticleSize = 3f;
        }

        // ---------- Rue et terrains ----------

        private void BuildStreet(GameObject parent)
        {
            Surface(Box(parent, "Chaussee", new Vector3(RoadEast - RoadWest, 0.1f, HalfStreet * 2f), new Vector3((RoadWest + RoadEast) / 2f, RoadTop - 0.05f, RoadZ), _road, 0f, true), SoundId.PasDur);
            foreach (float side in new[] { 1f, -1f })
            {
                const float from = -43.2f;
                float to = RoadEast, z = RoadZ + side * (HalfStreet + Walk / 2f);
                Surface(Box(parent, side > 0f ? "Trottoir_Nord" : "Trottoir_Sud", new Vector3(to - from, 0.14f, Walk), new Vector3((from + to) / 2f, Ground - 0.07f, z), _walk, 0.02f, true), SoundId.PasDur);
                Surface(Box(parent, "Accotement", new Vector3(to - from, 0.36f, 2.6f), new Vector3((from + to) / 2f, Ground - 0.186f, RoadZ + side * (HalfStreet + Walk + 1.3f)), _drive, 0f, true), SoundId.PasSable);
                for (int i = side > 0f ? 1 : 0; i < 11; i++) Torch(parent, new Vector3(-46f + i * 14f + (side > 0f ? 0f : 7f), Ground, RoadZ + side * (HalfStreet + 0.35f)), true);
            }
            // Ligne peinte, à demi effacée par le sable
            var dashes = new List<Block>();
            for (float x = RoadWest + 6f; x < RoadEast - 4f; x += 5.4f) dashes.Add(new Block(new Vector3(2.2f, 0.004f, 0.12f), new Vector3(x, RoadTop + 0.003f, RoadZ)));
            for (float z = -2.6f; z <= 2.61f; z += 0.86f) dashes.Add(new Block(new Vector3(2.6f, 0.004f, 0.46f), new Vector3(62f, RoadTop + 0.004f, RoadZ + z)));
            Part(parent, "Peinture", Blocks("Iles_Peinture", 0f, dashes.ToArray()), Vector3.zero, _art.Lit("Peinture_Usee", new Color32(232, 226, 210, 255), 0.2f));

            // Rond-point, avec un grand palmier au milieu
            Vector2 middle = IslandsPlan.Turn;
            const float edge = ValleyPlan.TurnRadius, island = ValleyPlan.IslandRadius;
            Disc(parent, "Rond_Chaussee", middle, _road, new Vector2(island - 0.2f, RoadTop), new Vector2(edge, RoadTop), new Vector2(edge + 0.3f, RoadTop - 0.03f));
            Disc(parent, "Rond_Bord", middle, _drive, new Vector2(edge - 0.02f, RoadTop - 0.02f), new Vector2(edge + 0.2f, Ground - 0.02f), new Vector2(edge + 3f, Ground - 0.02f), new Vector2(edge + 3.6f, Ground - 0.3f));
            Disc(parent, "Rond_Ilot", middle, _drive, new Vector2(0.02f, RoadTop + 0.5f), new Vector2(1.6f, RoadTop + 0.4f), new Vector2(island - 0.2f, RoadTop + 0.2f), new Vector2(island, RoadTop - 0.05f));
            Palm(parent, new Vector3(middle.x, RoadTop + 0.4f, middle.y), 2, 1.15f, 60f);
            for (int i = 0; i < 5; i++) Model("hibiscus", parent, new Vector3(middle.x + Mathf.Cos(i * 1.26f) * 1.3f, RoadTop + 0.35f, middle.y + Mathf.Sin(i * 1.26f) * 1.3f), i * 70f, 0.6f);
            Solid("totem", parent, new Vector3(middle.x + edge + 1.5f, Ground, middle.y + 6.2f), 90f, new Vector3(0.3f, 2.6f, 0.3f));
            _taken.Add((middle, edge + 5f));
        }

        private void Disc(GameObject parent, string name, Vector2 middle, Material material, params Vector2[] section)
        {
            const int sides = 72;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
                foreach (Vector2 edge in section)
                {
                    float angle = i * 2f * Mathf.PI / sides;
                    var at = new Vector2(middle.x + Mathf.Cos(angle) * edge.x, middle.y + Mathf.Sin(angle) * edge.x);
                    points.Add(new Vector3(at.x, edge.y, at.y));
                    uvs.Add(at);
                }
            int wide = section.Length;
            for (int i = 0; i < sides; i++)
                for (int k = 0; k + 1 < wide; k++)
                {
                    int a = i * wide + k, b = a + 1, c = a + wide, d = c + 1;
                    // Le bord laisse passer la rue, à l'est.
                    float turn = (i + 0.5f) * 2f * Mathf.PI / sides;
                    if (name == "Rond_Bord" && Mathf.Cos(turn) > 0f && Mathf.Abs(Mathf.Sin(turn)) * section[1].x < HalfStreet + 0.1f) continue;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            GameObject disc = Show(parent, name, points, null, null, triangles, material, ShadowCastingMode.On, uvs);
            disc.AddComponent<MeshCollider>().sharedMesh = disc.GetComponent<MeshFilter>().sharedMesh;
            Surface(disc, SoundId.PasDur);
        }

        private void Torch(GameObject parent, Vector3 foot, bool isLit, float power = 7f)
        {
            Transform torch = Solid("torche", parent, foot, 0f, new Vector3(0.16f, 2.2f, 0.16f));
            if (isLit) _outside.LightAtNight(PointLight(torch.gameObject, "Lumiere", new Vector3(0f, 2.3f, 0f), new Color(1f, 0.66f, 0.32f), power, 11f, false));
        }

        private void BuildPlots(GameObject parent)
        {
            Material fence = _products.Material("BoisFlotte");
            for (int plot = 0; plot < SharedGame.MaxPlayers; plot++)
            {
                GameObject home = Group(parent, "Terrain_" + (plot + 1), HomesView.PlotPosition(plot), HomesView.PlotYaw(plot));
                GameObject house = Group(home, "Bungalow_Libre");
                BuildFreeHouse(house, "bungalow-" + (plot % 4 + 1), plot);
                FreeHouses.Add(house);
                // Le ponton reste : un voisin peut arriver, et son bateau y sera.
                GameObject pier = Group(home, "Ponton", new Vector3(0f, Deck, IslandsPlan.PierFrom));
                BuildPier(pier, Mathf.RoundToInt((IslandsPlan.PierTo - IslandsPlan.PierFrom) / 4f));
                _taken.Add((new Vector2(home.transform.position.x, (plot % 2 == 0 ? 1f : -1f) * IslandsPlan.PierFrom + (plot % 2 == 0 ? 0f : -26.8f)), 3.6f));
            }
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 14f, z0 = side > 0f ? -7.6f : -19.2f, z1 = side > 0f ? 14f : -40.8f;
                    _outside.Fence(parent, $"Barriere_{(side > 0f ? "Nord" : "Sud")}_{i + 1}", fence, new Vector3(x, Ground, Mathf.Min(z0, z1)), new Vector3(x, Ground, Mathf.Max(z0, z1)));
                }
            // Voisins
            int index = 0;
            foreach (float x in new[] { 29f, -29.5f })
                foreach (float side in new[] { 1f, -1f }) House(parent, "bungalow-" + (index++ % 4 + 1), new Vector3(x, Ground, side > 0f ? 0.4f : -27.2f), side > 0f ? 0f : 180f);
        }

        private void BuildFreeHouse(GameObject plot, string kind, int index)
        {
            (float width, float depth, float floor) = s_houses[kind];
            const float front = -2.1f, street = -8.6f;
            Transform house = House(plot, kind, new Vector3(0f, Ground, front + depth / 2f + 1.1f), 0f, false);
            Surface(Box(plot, "Allee", new Vector3(2.2f, 0.08f, front - street), new Vector3(0f, Ground - 0.035f, (front + street) / 2f), _drive, 0f, true), SoundId.PasSable);
            GameObject door = Group(house.gameObject, "Porte", new Vector3(0f, floor, -depth / 2f + 1.02f));
            Collider(door, new Vector3(1.7f, 2.2f, 0.12f), new Vector3(0f, 1.1f, 0f));
            door.AddComponent<InfoInteractable>().Set("displayName", "Villa libre").Set("actionText", "Regarder").Set("message", "Cette villa est libre. En ligne, un autre joueur peut s'y installer.");
            Palm(plot, new Vector3(-5.2f, Ground, -5.2f), index % 3 + 1, 0.85f, index * 70f);
            Model("hibiscus", plot, new Vector3(4.6f, Ground, -4.2f), index * 50f, 0.9f);
            Model("bananier-1", plot, new Vector3(5.4f, Ground, 3.2f), index * 90f);
        }

        /// <summary>Bungalow où l'on n'entre pas, mais dont on monte sur la terrasse. Façade vers -Z.</summary>
        /// <param name="isOpen">Vrai si on y entre : murs et pièce sont alors l'affaire de CustomerRoomBuilder.</param>
        private Transform House(GameObject parent, string kind, Vector3 position, float yaw, bool takes = true, bool isOpen = false)
        {
            (float width, float depth, float floor) = s_houses[kind];
            Transform house = Model(isOpen ? kind.Replace("bungalow", "visite") : kind, parent, position, yaw);
            float wall = -depth / 2f + 1.1f, edge = -depth / 2f - 1.1f;
            if (isOpen) CustomerRoomBuilder.Enclose(house.gameObject, width, depth, floor);
            else Collider(house.gameObject, new Vector3(width, 6f, depth / 2f - wall), new Vector3(0f, 3f, (wall + depth / 2f) / 2f));
            GameObject terrace = Group(house.gameObject, "Terrasse");
            Collider(terrace, new Vector3(width + 0.3f, 0.2f, 2.2f), new Vector3(0f, floor - 0.1f, (wall + edge) / 2f));
            Surface(terrace, SoundId.PasBois);
            if (floor > 0.1f)
            {
                GameObject steps = Group(house.gameObject, "Marches", new Vector3(0f, floor / 2f, edge - 0.55f));
                steps.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(floor, 1.1f) * Mathf.Rad2Deg, 0f, 0f);
                Collider(steps, new Vector3(2f, 0.1f, 1.25f), new Vector3(0f, -0.05f, 0f));
                Surface(steps, SoundId.PasBois);
            }
            foreach (float side in new[] { 1f, -1f })
            {
                Collider(house.gameObject, new Vector3(width * 0.33f, 0.9f, 0.1f), new Vector3(side * width * 0.33f, floor + 0.45f, edge + 0.14f));
                Collider(house.gameObject, new Vector3(0.1f, 0.9f, 2f), new Vector3(side * (width / 2f - 0.12f), floor + 0.45f, (wall + edge) / 2f));
            }
            _outside.LightAtNight(PointLight(house.gameObject, "Lumiere", new Vector3(0f, floor + 2f, wall - 0.6f), new Color(1f, 0.72f, 0.42f), 6f, 8f, false));
            if (takes) Take(house, Mathf.Max(width, depth) * 0.5f + 2.6f);
            return house;
        }

        /// <summary>Ponton le long de Z, à partir de l'origine, tablier à la hauteur de l'origine.</summary>
        private void BuildPier(GameObject pier, int count, bool isLit = true)
        {
            for (int i = 0; i < count; i++) Model("ponton", pier, new Vector3(0f, 0f, 2f + i * 4f));
            float length = count * 4f;
            Collider(pier, new Vector3(2.4f, 0.3f, length), new Vector3(0f, -0.15f, length / 2f));
            Surface(pier, SoundId.PasBois);
            Model("echelle-ponton", pier, new Vector3(-1.2f, 0f, length - 5.5f), 180f);
            // Rampe d'accès : le sable est un peu plus haut ou plus bas que le tablier.
            GameObject ramp = Group(pier, "Acces", new Vector3(0f, -0.16f, -0.78f));
            ramp.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
            Box(ramp, "Planches", new Vector3(2.2f, 0.06f, 1.7f), Vector3.zero, _products.Material("BoisPonton"), 0.01f, true);
            foreach ((float x, float z) in new[] { (-1f, length - 0.4f), (1f, length - 0.4f), (-1f, length / 2f) }) Torch(pier, new Vector3(x, 0f, z), isLit && x < 0f, 6f);
        }

        // ---------- Port ----------

        private void BuildPort(GameObject port)
        {
            // Trois quais côte à côte. Celui du milieu prolonge la rue jusqu'à la rampe du ferry.
            for (int i = -1; i <= 1; i++)
            {
                Transform quay = Model("quai", port, new Vector3(IslandsPlan.Ferry - 4f, i == 0 ? RoadTop : Ground, RoadZ + i * 9f), 90f);
                Collider(quay.gameObject, new Vector3(9f, 3f, 8f), new Vector3(0f, -1.5f, 0f));
                Surface(quay.gameObject, SoundId.PasDur);
            }
            Transform ferry = Model("ferry", port, new Vector3(IslandsPlan.Ferry, RoadTop + 0.02f, RoadZ), 90f);
            GameObject hull = ferry.gameObject;
            Transform ramp = ferry.Find("Piece_Rampe");
            Collider(ramp.gameObject, new Vector3(5.6f, 0.2f, 3.7f), new Vector3(0f, -0.03f, -1.7f));
            Collider(hull, new Vector3(9f, 0.3f, 21f), new Vector3(0f, -0.18f, 13.7f));
            foreach (float side in new[] { 1f, -1f }) Collider(hull, new Vector3(2.6f, 2.8f, 0.3f), new Vector3(side * 4.2f, 1.3f, 3.3f));
            foreach (float side in new[] { 1f, -1f }) Collider(hull, new Vector3(0.4f, 7f, 34f), new Vector3(side * 5.2f, 1.5f, 20f));
            Collider(hull, new Vector3(10f, 8f, 0.4f), new Vector3(0f, 2f, 19.6f)); // le rideau de lanières
            hull.AddComponent<TunnelView>().Set("leadsTo", Core.Region.Town).Set("entrance", 8.5f).Set("depth", 19f);
            hull.AddComponent<FerryView>().Set("ramp", ramp);
            _outside.LightAtNight(PointLight(hull, "Cale", new Vector3(0f, 4.4f, 9f), new Color(1f, 0.88f, 0.7f), 9f, 16f, false));
            foreach (float side in new[] { 1f, -1f })
            {
                Torch(port, new Vector3(IslandsPlan.Ferry - 1f, Ground, RoadZ + side * 12.6f), true, 9f);
                Solid("casiers", port, new Vector3(IslandsPlan.Ferry - 3f, Ground, RoadZ + side * 8.4f), side * 40f, new Vector3(2f, 1.1f, 1f));
            }
            House(port, "bungalow-4", new Vector3(94f, Ground, 0.2f), 0f);
            Solid("totem", port, new Vector3(101f, Ground, RoadZ + 5.6f), 0f, new Vector3(0.3f, 2.6f, 0.3f));
        }

        // ---------- Magasins et clients de la rue ----------

        private void BuildCentre(GameObject parent)
        {
            foreach (Vector3 front in new[] { ClothesFront, PetFront })
            {
                Surface(Box(parent, "Parvis", new Vector3(13.4f, 0.12f, 3.4f), new Vector3(front.x, Ground - 0.056f, front.z - 1.3f), _walk, 0.02f, true), SoundId.PasDur);
                _taken.Add((new Vector2(front.x, front.z + 4f), 9f));
            }
            Solid("surf", parent, new Vector3(59f, Ground, -4.2f), 0f, new Vector3(3.5f, 2f, 0.6f));
            Model("hibiscus", parent, new Vector3(59f, Ground, -1.8f), 20f, 1.1f);

            // La paillote de Moana : on la livre au comptoir.
            Transform bar = Model("paillote-bar", parent, new Vector3(47f, Ground, -23.6f), 180f);
            Collider(bar.gameObject, new Vector3(8.2f, 0.2f, 5.8f), new Vector3(0f, 0.04f, 0f));
            Collider(bar.gameObject, new Vector3(5.2f, 1.25f, 0.75f), new Vector3(0f, 0.62f, -0.34f));
            Collider(bar.gameObject, new Vector3(5.4f, 2f, 0.4f), new Vector3(0f, 1f, 2.3f));
            Surface(bar.gameObject, SoundId.PasBois);
            Take(bar, 7.5f);
            Customer(Group(bar.gameObject, "Livraison", new Vector3(0f, 0.14f, -0.8f)), "paillote", new Vector3(4.4f, 0.9f, 0.3f), -1.4f,
                _rooms.BuildCounter(bar.gameObject, "paillote", new Vector3(0.1f, 1.247f, -0.36f), new Vector3(1.35f, 0.14f, 0.55f)));
            _outside.LightAtNight(PointLight(bar.gameObject, "Lumiere", new Vector3(0f, 2.2f, -0.6f), new Color(1f, 0.7f, 0.4f), 8f, 9f, false));

            // L'école de voile
            HouseOf(parent, "bungalow-3", "voile", new Vector3(71f, Ground, -24.6f), 180f);
            Solid("surf", parent, new Vector3(78.6f, Ground, -21.4f), 150f, new Vector3(3.5f, 2f, 0.6f));
            Solid("casiers", parent, new Vector3(63.8f, Ground, -21.6f), 20f, new Vector3(2f, 1.1f, 1f));
        }

        private Transform HouseOf(GameObject parent, string kind, string customer, Vector3 position, float yaw)
        {
            (float width, float depth, float floor) = s_houses[kind];
            Transform house = House(parent, kind, position, yaw, isOpen: true);
            CustomerRoom room = _rooms.BuildHouse(house.gameObject, kind, customer, width, depth, floor);
            Customer(Group(house.gameObject, "Livraison", new Vector3(0f, floor, -depth / 2f + 1.02f)), customer, new Vector3(1.7f, 2.2f, 0.16f), -1f, room);
            return house;
        }

        /// <summary>Endroit où l'on remet son PC à un client. Un faisceau le signale quand une livraison l'attend.</summary>
        private void Customer(GameObject door, string id, Vector3 size, float beaconZ, CustomerRoom room)
        {
            CustomerDefinition customer = OrderCatalog.Find(id);
            Collider(door, size, new Vector3(0f, size.y / 2f, 0f));
            GameObject beacon = Group(door, "Signal", new Vector3(0f, 0.02f, beaconZ));
            Mesh column = Lathe("Signal_Livraison", 40, new Vector2(0.75f, 0f), new Vector2(0.75f, 22f));
            GameObject beam = Part(beacon, "Faisceau", column, Vector3.zero, _art.Beacon("Signal_Livraison", new Color(1f, 0.62f, 0.2f, 0.5f)));
            beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            beam.transform.localScale = new Vector3(1f, 2.6f, 1f); // il doit se voir depuis le large
            Part(beacon, "Anneau", Lathe("Signal_Anneau", 48, new Vector2(0.62f, 0.045f), new Vector2(0.8f, 0.045f)), Vector3.zero, _art.Emissive("Signal_Anneau", new Color32(255, 158, 52, 255), 2.4f));
            beacon.SetActive(false);
            door.AddComponent<CustomerView>().Set("displayName", customer.Name).Set("customerId", id).Set("room", room).Set("beacon", beacon).Set("highlightRenderers", new Object[] { beacon.GetComponentInChildren<Renderer>(true) });
        }

        // ---------- Plages ----------

        private void BuildBeaches(GameObject parent)
        {
            float At(float x, float z) => IslandsTerrain.Height(x, z);
            // La longue plage du nord, derrière les magasins, et celle du sud
            int index = 0;
            foreach ((float x, float z, float yaw) in new[] { (38f, 25f, 180f), (45f, 26.5f, 172f), (52f, 24.5f, 186f), (66f, 23f, 178f), (73f, 20.5f, 190f), (40f, -52f, 0f), (48f, -51f, 8f), (62f, -49f, -6f) })
            {
                Transform shade = Model("parasol-" + (index++ % 3 + 1), parent, new Vector3(x, At(x, z) - 0.05f, z), yaw);
                Collider(shade.gameObject, new Vector3(0.12f, 2.4f, 0.12f), new Vector3(0f, 1.2f, 0f));
                foreach (float side in new[] { 1f, -1f }) Collider(shade.gameObject, new Vector3(0.66f, 0.4f, 1.9f), new Vector3(side * 0.95f, 0.2f, 0.15f));
                Take(shade, 2.6f);
            }
            foreach ((float x, float z, float yaw) in new[] { (59f, 24f, 180f), (55f, -51f, 0f) })
            {
                Transform post = Model("secours", parent, new Vector3(x, At(x, z), z), yaw);
                Collider(post.gameObject, new Vector3(2.6f, 4.4f, 2.6f), new Vector3(0f, 2.2f, 0f));
                Take(post, 3.4f);
            }
            foreach ((float x, float z) in new[] { (80f, 10f), (30f, -48f) })
            {
                Transform fire = Solid("feu-camp", parent, new Vector3(x, At(x, z), z), x, new Vector3(1.3f, 0.4f, 1.3f));
                Take(fire, 3.6f);
                _outside.LightAtNight(PointLight(fire.gameObject, "Braises", new Vector3(0f, 0.7f, 0f), new Color(1f, 0.5f, 0.18f), 9f, 9f, false));
            }
            Transform hut = Model("paillote-abri", parent, new Vector3(84f, At(84f, -32f), -32f), 200f);
            Collider(hut.gameObject, new Vector3(4.8f, 0.2f, 4.2f), new Vector3(0f, 0.04f, 0f));
            Surface(hut.gameObject, SoundId.PasBois);
            Take(hut, 4.6f);
        }

        // ---------- Petites îles ----------

        /// <summary>« ground » est tourné : son axe Z va vers le ponton.</summary>
        private void BuildIslet(GameObject ground, IslandsPlan.Islet islet)
        {
            float On(float x, float z)
            {
                Vector3 at = ground.transform.TransformPoint(new Vector3(x, 0f, z));
                return IslandsTerrain.Height(at.x, at.z);
            }
            Transform Put(string id, float x, float z, float yaw, Vector3 size, float room)
            {
                Transform item = Model(id, ground, new Vector3(x, On(x, z), z), yaw);
                if (size != default) Collider(item.gameObject, size, new Vector3(0f, size.y / 2f, 0f));
                if (room > 0f) Take(item, room);
                return item;
            }

            // Le ponton commence sur le sable, là où il passe sous le tablier.
            float shore = islet.Radius - 3.5f;
            while (shore > islet.Radius * 0.5f && On(0f, shore) < Deck - 0.05f) shore -= 0.5f;
            while (shore < islet.Radius && On(0f, shore) > Deck + 0.05f) shore += 0.5f;
            BuildPier(Group(ground, "Ponton", new Vector3(0f, Deck, shore)), 6);
            _taken.Add((new Vector2(ground.transform.TransformPoint(new Vector3(0f, 0f, shore)).x, ground.transform.TransformPoint(new Vector3(0f, 0f, shore)).z), 3.6f));

            float home = islet.Radius * (islet.Radius > 60f ? 0.72f : 0.34f);
            HouseOf(ground, islet.Customer == "phare" ? "bungalow-2" : islet.Customer == "volcan" ? "bungalow-1" : islet.Customer == "tortues" ? "bungalow-3" : islet.Customer == "pilotis" ? "bungalow-2" : "bungalow-4", islet.Customer, new Vector3(0f, On(0f, islet.Customer == "pilotis" ? shore - 11f : home) + 0.02f, islet.Customer == "pilotis" ? shore - 11f : home), 180f);
            foreach (float side in new[] { 1f, -1f }) Torch(ground, new Vector3(side * 1.9f, On(side * 1.9f, home + 6f), home + 6f), true);
            Vector3 top = ground.transform.InverseTransformPoint(new Vector3(islet.Top.x, 0f, islet.Top.y));
            switch (islet.Customer)
            {
                case "phare":
                    Transform tower = Put("phare", top.x, top.z, 180f, new Vector3(5.4f, 20f, 5.4f), 6f);
                    tower.position += Vector3.down * 0.7f;
                    Light beam = PointLight(tower.gameObject, "Feu", new Vector3(0f, 20f, 0f), new Color(1f, 0.93f, 0.75f), 60f, 60f, false);
                    _outside.LightAtNight(beam);
                    break;
                case "tortues":
                    // Enclos de sable où grandissent les bébés tortues
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -9.5f + i * 0.6f, z = -2f + i * 5f;
                        Material wood = _products.Material("BoisFlotte");
                        GameObject pen = Group(ground, "Enclos_" + (i + 1), new Vector3(x, On(x, z) + 0.12f, z));
                        foreach (float side in new[] { 1f, -1f })
                        {
                            Box(pen, "Bord", new Vector3(3.4f, 0.4f, 0.09f), new Vector3(0f, 0f, side * 1.5f), wood, 0.01f, true);
                            Box(pen, "Bord", new Vector3(0.09f, 0.4f, 3.1f), new Vector3(side * 1.65f, 0f, 0f), wood, 0.01f, true);
                        }
                        for (int k = 0; k < 4; k++)
                        {
                            Transform turtle = _products.Place("animal-tortue", pen).transform;
                            Object.DestroyImmediate(turtle.GetComponent<ProductModel>());
                            turtle.SetLocalPositionAndRotation(new Vector3(-1f + k * 0.65f, -0.1f, Mathf.Sin(k * 2.4f + i) * 0.9f), Quaternion.Euler(0f, k * 97f + i * 40f, 0f));
                            turtle.localScale = Vector3.one * 0.62f;
                        }
                        Take(pen.transform, 3f);
                    }
                    break;
                case "plongee":
                    Transform hut = Put("paillote-abri", 9.5f, home + 1f, 200f, default, 4.4f);
                    Collider(hut.gameObject, new Vector3(4.8f, 0.2f, 4.2f), new Vector3(0f, 0.04f, 0f));
                    Put("casiers", 9.5f, home + 1.4f, 20f, new Vector3(2f, 1.1f, 1f), 0f).position += Vector3.up * 0.14f;
                    Put("parasol-2", -8.5f, home + 5f, 0f, default, 2.6f);
                    break;
                case "surf":
                    Put("surf", 7.6f, home + 3.4f, 165f, new Vector3(3.5f, 2f, 0.6f), 2.6f);
                    Put("surf", -7.6f, home + 3.4f, 195f, new Vector3(3.5f, 2f, 0.6f), 2.6f);
                    Put("feu-camp", 8f, home + 8.5f, 30f, new Vector3(1.3f, 0.4f, 1.3f), 3f);
                    Put("secours", -9.5f, home + 8f, 0f, new Vector3(2.6f, 4.4f, 2.6f), 3f);
                    break;
                case "pilotis":
                    BuildLagoon(ground, islet);
                    break;
            }
        }

        /// <summary>Hôtel des Pilotis : une allée de bois au-dessus du lagon, et cinq bungalows posés sur l'eau.</summary>
        private void BuildLagoon(GameObject ground, IslandsPlan.Islet islet)
        {
            GameObject lagoon = Group(ground, "Lagon", new Vector3(0f, Deck, -21f));
            BuildPier(lagoon, 7);
            foreach ((float x, float z, float yaw) in new[] { (-7.6f, 6.5f, 90f), (7.6f, 6.5f, -90f), (-7.6f, 17.5f, 90f), (7.6f, 17.5f, -90f), (0f, -5.4f, 0f) })
            {
                // Les façades regardent l'allée : yaw 0 tourne la porte vers -Z, on retourne donc celles du fond.
                House(lagoon, "bungalow-eau", new Vector3(x, 0f, z), x == 0f ? 180f : yaw + 180f, false);
                GameObject bridge = Group(lagoon, "Passerelle", new Vector3(x * 0.32f, 0f, x == 0f ? -0.8f : z), x == 0f ? 0f : 90f);
                Surface(Box(bridge, "Planches", new Vector3(1.5f, 0.12f, x == 0f ? 1.8f : 3.2f), new Vector3(0f, -0.06f, 0f), _products.Material("BoisPonton"), 0.01f, true), SoundId.PasBois);
            }
        }

        // ---------- Végétation ----------

        private Transform Palm(GameObject parent, Vector3 foot, int kind, float scale, float yaw)
        {
            Transform palm = Model("palmier-" + kind, parent, foot, yaw, scale);
            Collider(palm.gameObject, new Vector3(0.44f, 3f, 0.44f), new Vector3(0.15f, 1.4f, 0f));
            return palm;
        }

        private void Plant(GameObject parent)
        {
            bool IsFree(Vector2 p, float room)
            {
                if (Mathf.Abs(p.y - RoadZ) < 7.6f && p.x > -48f && p.x < 116f && IslandsTerrain.Inland(p.x, p.y) > -4f) return false;
                if (Mathf.Abs(p.x) < 21.5f && p.y > -46f && p.y < 19f) return false; // terrains des joueurs
                return !_taken.Exists(item => (item.At - p).sqrMagnitude < (item.Room + room) * (item.Room + room));
            }

            void Scatter(int wanted, Rect area, float low, float high, System.Action<Vector3> put, float room)
            {
                for (int tries = 0, done = 0; tries < wanted * 30 && done < wanted; tries++)
                {
                    var p = new Vector2(Next(area.xMin, area.xMax), Next(area.yMin, area.yMax));
                    float height = IslandsTerrain.Height(p.x, p.y);
                    if (height < low || height > high || !IsFree(p, room)) continue;
                    if (Mathf.Abs(IslandsTerrain.Height(p.x + 1f, p.y) - height) + Mathf.Abs(IslandsTerrain.Height(p.x, p.y + 1f) - height) > 1f) continue;
                    _taken.Add((p, room));
                    put(new Vector3(p.x, height, p.y));
                    done++;
                }
            }

            int n = 0;
            void PutPalm(Vector3 at) => Palm(parent, at + Vector3.down * 0.08f, n++ % 5 == 0 ? 4 : n % 3 + 1, Next(0.85f, 1.2f), Next(0f, 360f));
            void Bush(Vector3 at)
            {
                string[] kinds = { "hibiscus", "bananier-1", "bananier-2", "oyat-2", "hibiscus" };
                OutsideBuilder.HideFarAway(Model(kinds[n++ % kinds.Length], parent, at + Vector3.down * 0.05f, Next(0f, 360f), Next(0.8f, 1.35f)), 0.008f);
            }
            void Grass(Vector3 at) => OutsideBuilder.HideFarAway(Model(n++ % 2 == 0 ? "oyat" : "oyat-2", parent, at, Next(0f, 360f), Next(0.7f, 1.3f)), 0.012f);
            void Stone(Vector3 at)
            {
                float scale = Next(0.5f, 1.25f);
                Solid(n++ % 3 == 0 ? "roche-cote-2" : "roche-cote-1", parent, at + Vector3.down * (0.35f * scale), Next(0f, 360f), new Vector3(1.8f, 1.1f, 1.5f), scale);
            }

            Vector2 half = IslandsPlan.Half;
            var main = new Rect(IslandsPlan.Center - half, half * 2f);
            Scatter(105, main, -1.02f, 0.4f, PutPalm, 1.9f);
            Scatter(90, main, -0.5f, 0.4f, Bush, 1.1f);
            Scatter(170, main, -1f, -0.1f, Grass, 0.5f);
            Scatter(22, main, -2.4f, -1.2f, Stone, 2f);
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets)
            {
                var area = new Rect(islet.Center - Vector2.one * islet.Radius, Vector2.one * (islet.Radius * 2f));
                bool isVolcano = islet.Radius > 60f;
                Scatter(isVolcano ? 70 : 20, area, -0.95f, isVolcano ? 12f : 9f, PutPalm, 2f);
                Scatter(isVolcano ? 50 : 16, area, -0.4f, isVolcano ? 16f : 9f, Bush, 1.2f);
                Scatter(isVolcano ? 60 : 34, area, -1f, 1.4f, Grass, 0.5f);
                Scatter(isVolcano ? 34 : islet.Customer == "phare" ? 26 : 9, area, -2.6f, -1.1f, Stone, 1.8f);
            }
        }

        /// <summary>Forêt des pentes du volcan et des collines : trois images croisées par arbre.</summary>
        private void BuildJungle(GameObject parent)
        {
            Material material = _art.Foliage("Jungle", "Plante_Jungle", new Color32(226, 244, 200, 255), 0.4f);
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets.Where(item => item.Hill > 5f))
            {
                List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var colors = new List<Color>();
                var triangles = new List<int>();
                int wanted = islet.Hill > 40f ? 1700 : 80;
                for (int tries = 0, planted = 0; tries < wanted * 12 && planted < wanted; tries++)
                {
                    var p = islet.Center + new Vector2(Next(-1f, 1f), Next(-1f, 1f)) * islet.Radius;
                    float height = IslandsTerrain.Height(p.x, p.y);
                    if (height < 0.5f || height > islet.Hill * 0.6f + 2f || Next(0f, 1f) < height / islet.Hill || _taken.Exists(item => (item.At - p).magnitude < item.Room + 1f)) continue;
                    planted++;
                    float tall = Next(4.6f, 8.2f), wide = tall * 0.95f, yaw = Next(0f, Mathf.PI), shade = Next(0.6f, 1f), slot = Next(0f, 1f) < 0.5f ? 0f : 0.5f;
                    for (int plane = 0; plane < 3; plane++)
                    {
                        float angle = yaw + plane * Mathf.PI / 3f;
                        Vector3 across = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (wide / 2f), foot = new Vector3(p.x, height - 0.5f, p.y);
                        int first = points.Count;
                        for (int corner = 0; corner < 4; corner++)
                        {
                            bool right = corner == 1 || corner == 2, up = corner >= 2;
                            points.Add(foot + across * (right ? 1f : -1f) + (up ? Vector3.up * tall : Vector3.zero));
                            normals.Add((across.normalized * (right ? 0.75f : -0.75f) + Vector3.up * (up ? 1f : 0.45f)).normalized);
                            uvs.Add(new Vector2(slot + (right ? 0.495f : 0.005f), up ? 1f : 0f));
                            colors.Add(new Color(shade * (up ? 1f : 0.66f), 0f, 0f));
                        }
                        triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                    }
                }
                if (points.Count > 0) Show(parent, "Jungle_" + islet.Customer, points, normals, colors, triangles, material, ShadowCastingMode.On, uvs);
            }
        }
    }
}
