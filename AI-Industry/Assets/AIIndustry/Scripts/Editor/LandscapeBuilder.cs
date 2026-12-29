using System.Collections.Generic;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Ferme l'horizon : autour du quartier montent des collines boisées, puis des montagnes enneigées.
    /// La rue y entre par un tunnel, de chaque côté. Personne ne marche là : ce décor n'a pas de collision.
    /// </summary>
    internal sealed class LandscapeBuilder
    {
        /// <summary>Distance, depuis le bord du quartier, de l'entrée des tunnels.</summary>
        public const float TunnelAt = 30f;

        private const int Turns = 384;
        private const float Farthest = 560f, Corner = 30f;
        private readonly ArtLibrary _art;
        private readonly Rect _town;
        private readonly float _ground, _road;
        private readonly System.Func<string, GameObject, Vector3, float, float, Transform> _model;

        /// <param name="town">Partie plate, en x et z. Rien n'y est construit.</param>
        /// <param name="road">Milieu de la rue, en z.</param>
        public LandscapeBuilder(ArtLibrary art, Rect town, float ground, float road, System.Func<string, GameObject, Vector3, float, float, Transform> model)
        {
            _art = art;
            _town = town;
            _ground = ground;
            _road = road;
            _model = model;
        }

        public void Build(GameObject parent)
        {
            var material = _art.Relief("Relief", "Ext_Gazon", "Ext_Terre", "Ext_Rocher");
            Mesh land = _art.Save(BuildLand());
            Show(parent, "Relief", land, material);
            PlantFarForest(parent);
            PlantEdge(parent);
            foreach (float side in new[] { 1f, -1f }) // à l'est d'abord : c'est de là que l'on arrive
                _model("tunnel", parent, new Vector3(side > 0f ? _town.xMax + TunnelAt : _town.xMin - TunnelAt, _ground - 0.11f, _road), side * 90f, 1f).gameObject.AddComponent<TunnelView>().Set("leadsTo", side > 0f ? Core.Region.Mountain : Core.Region.Islands);
        }

        private static void Show(GameObject parent, string name, Mesh mesh, Material material)
        {
            var item = new GameObject(name) { isStatic = false };
            item.transform.SetParent(parent.transform, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // ---------- Forme du terrain ----------

        /// <summary>Distance au bord du quartier : 0 dedans.</summary>
        private float Away(float x, float z)
        {
            float dx = Mathf.Max(_town.xMin - x, 0f, x - _town.xMax), dz = Mathf.Max(_town.yMin - z, 0f, z - _town.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float Noise(float x, float z, float size, int octaves)
        {
            float sum = 0f, weight = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x / size + 137.3f + i * 31.7f, z / size + 71.9f + i * 17.3f) * weight;
                total += weight;
                weight *= 0.5f;
                size *= 0.49f;
            }
            return sum / total;
        }

        /// <summary>Bruit en arêtes : des crêtes vives, comme de vraies montagnes.</summary>
        private static float Ridges(float x, float z, float size)
        {
            float sum = 0f, weight = 0.55f, keep = 1f;
            for (int i = 0; i < 5; i++)
            {
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x / size + 211.1f + i * 13.1f, z / size + 93.7f + i * 41.9f) * 2f - 1f);
                ridge *= ridge * keep;
                sum += ridge * weight;
                keep = Mathf.Clamp01(ridge * 1.6f);
                weight *= 0.5f;
                size *= 0.47f;
            }
            return sum;
        }

        private float Height(float x, float z)
        {
            float away = Away(x, z);
            float across = Mathf.Abs(z - _road), along = Mathf.Max(_town.xMin - x, x - _town.xMax);
            // Sous la chaussée et les trottoirs, le terrain se creuse pour ne pas dépasser.
            float dip = along > -3f && along < TunnelAt + 5.3f ? 0.4f * Mathf.InverseLerp(5.9f, 4.6f, across) : 0f;
            if (away <= 0f) return _ground - 0.05f - dip;
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 95f, away)) * (5f + 30f * Noise(x, z, 74f, 4));
            float mountains = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(80f, 330f, away)) * (20f + 150f * Mathf.Pow(Ridges(x, z, 250f), 1.25f));
            float height = hills + mountains;

            // La rue suit une vallée jusqu'au tunnel ; ensuite la colline passe par-dessus.
            if (along > 0f)
            {
                float over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TunnelAt + 5.2f, TunnelAt + 8f, along));
                float valley = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8.5f, 38f, across));
                float hill = Mathf.Max(height, 9.4f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(10f, 30f, across)));
                height = Mathf.Lerp(height * valley, hill, over);
            }
            return _ground - 0.05f + height + 0.05f * Mathf.Clamp01(away) - dip;
        }

        /// <summary>Point du tour « turn » (0 à 1), à « away » mètres du bord. À l'est et à l'ouest, x vaut exactement le bord plus « away ».</summary>
        private Vector2 Around(float turn, float away)
        {
            float angle = turn * Mathf.PI * 2f, round = Mathf.Min(Corner + away * 0.9f, away * 1.2f);
            var half = new Vector2(_town.width / 2f + away, _town.height / 2f + away);
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float reach = Mathf.Min(half.x / Mathf.Max(1e-5f, Mathf.Abs(way.x)), half.y / Mathf.Max(1e-5f, Mathf.Abs(way.y)));
            Vector2 p = way * reach, inner = half - Vector2.one * round;
            var beyond = new Vector2(Mathf.Abs(p.x) - inner.x, Mathf.Abs(p.y) - inner.y);
            if (round > 0f && beyond.x > 0f && beyond.y > 0f)
            {
                beyond = beyond.normalized * round;
                p = new Vector2(Mathf.Sign(p.x) * (inner.x + beyond.x), Mathf.Sign(p.y) * (inner.y + beyond.y));
            }
            return p + _town.center;
        }

        private Mesh BuildLand()
        {
            var rings = new List<float> { -1.5f, 0f, 1.5f, 4f, 7f, 10.5f, 14f, 18f, 22f, 26f, TunnelAt, TunnelAt + 5.2f, TunnelAt + 6.6f, TunnelAt + 8f };
            for (float at = TunnelAt + 11f; at < Farthest; at *= 1.045f) rings.Add(at);
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            foreach (float ring in rings)
                for (int i = 0; i <= Turns; i++)
                {
                    Vector2 p = Around((float)i / Turns, ring);
                    float height = Height(p.x, p.y);
                    points.Add(new Vector3(p.x, height, p.y));
                    float hollow = Mathf.Clamp01(0.5f + (height - (Height(p.x + 14f, p.y) + Height(p.x - 14f, p.y) + Height(p.x, p.y + 14f) + Height(p.x, p.y - 14f)) / 4f) * 0.09f);
                    colors.Add(new Color(Woods(p.x, p.y), ring < 14f ? 1f : Mathf.Lerp(0.35f, 1f, hollow), 0f));
                }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < Turns; i++)
                {
                    int a = r * (Turns + 1) + i, b = a + 1, c = a + Turns + 1, d = c + 1;
                    triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            var mesh = new Mesh { name = "Relief", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // Le premier et le dernier rayon se touchent : même normale, donc aucun trait de lumière.
            Vector3[] normals = mesh.normals;
            for (int r = 0; r < rings.Count; r++)
            {
                int first = r * (Turns + 1), last = first + Turns;
                normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------- Forêt ----------

        /// <summary>Densité de la forêt : 0 clairière, 1 sous-bois serré.</summary>
        private float Woods(float x, float z)
        {
            float away = Away(x, z), height = Height(x, z);
            float dense = Mathf.InverseLerp(0.36f, 0.5f, Noise(x + 400f, z, 62f, 3)) * Mathf.InverseLerp(2f, 16f, away) * Mathf.InverseLerp(82f, 56f, height);
            if (Mathf.Max(_town.xMin - x, x - _town.xMax) > -4f) dense *= Mathf.InverseLerp(10f, 17f, Mathf.Abs(z - _road) + Mathf.Max(0f, Mathf.Max(_town.xMin - x, x - _town.xMax) - TunnelAt - 12f));
            return Mathf.Clamp01(dense);
        }

        /// <summary>Milliers d'arbres lointains : trois images croisées chacun, réunis par secteur pour ne dessiner que ce qu'on regarde.</summary>
        private void PlantFarForest(GameObject parent)
        {
            const int sectors = 12, wanted = 9000;
            var random = new System.Random(2024);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Material material = _art.Foliage("Foret_Lointaine", "Plante_Foret", new Color32(222, 230, 214, 255), 0.4f);
            var points = new List<Vector3>[sectors];
            var normals = new List<Vector3>[sectors];
            var uvs = new List<Vector2>[sectors];
            var colors = new List<Color>[sectors];
            var triangles = new List<int>[sectors];
            for (int i = 0; i < sectors; i++) (points[i], normals[i], uvs[i], colors[i], triangles[i]) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Color>(), new List<int>());

            for (int planted = 0, tries = 0; planted < wanted && tries < wanted * 8; tries++)
            {
                float turn = Next(0f, 1f), away = Mathf.Lerp(15f, 330f, Mathf.Pow(Next(0f, 1f), 1.55f));
                Vector2 p = Around(turn, away);
                float height = Height(p.x, p.y);
                if (Next(0f, 1f) > Woods(p.x, p.y) || Mathf.Abs(Height(p.x + 2f, p.y) - height) + Mathf.Abs(Height(p.x, p.y + 2f) - height) > 3.6f) continue;
                planted++;
                // Plus on monte, plus il y a de sapins.
                int kind = Next(0f, 1f) < Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(8f, 40f, height)) ? random.Next(2) : 2 + random.Next(2);
                float tall = new[] { 12f, 9.4f, 8.8f, 11.4f }[kind] * Next(0.8f, 1.35f), wide = tall / 2f, yaw = Next(0f, Mathf.PI), shade = Next(0.55f, 1f);
                int s = Mathf.Min(sectors - 1, (int)(turn * sectors));
                var foot = new Vector3(p.x, height - 0.35f, p.y);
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
                        uvs[s].Add(new Vector2((kind + (right ? 0.995f : 0.005f)) / 4f, up ? 1f : 0f));
                        colors[s].Add(new Color(shade * (up ? 1f : 0.6f), 0f, 0f));
                    }
                    triangles[s].AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }
            }
            for (int i = 0; i < sectors; i++)
            {
                var mesh = new Mesh { name = "Foret_" + (i + 1), indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(points[i]);
                mesh.SetNormals(normals[i]);
                mesh.SetUVs(0, uvs[i]);
                mesh.SetColors(colors[i]);
                mesh.SetTriangles(triangles[i], 0);
                mesh.RecalculateBounds();
                Show(parent, mesh.name, _art.Save(mesh), material);
            }
        }

        /// <summary>Lisière : vrais arbres, rochers et buissons au pied des collines.</summary>
        private void PlantEdge(GameObject parent)
        {
            var random = new System.Random(77);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var taken = new List<Vector2>();
            string[] trees = { "sapin-1", "sapin-2", "sapin-3", "sapin-1", "arbre-2", "arbre-4", "sapin-2" };
            for (int tries = 0; tries < 4000 && taken.Count < 210; tries++)
            {
                Vector2 p = Around(Next(0f, 1f), Next(2.5f, 19f));
                float along = Mathf.Max(_town.xMin - p.x, p.x - _town.xMax);
                if (along > -6f && Mathf.Abs(p.y - _road) < 11f) continue;
                if (taken.Exists(other => (other - p).sqrMagnitude < 13f)) continue;
                taken.Add(p);
                int n = taken.Count;
                bool isRock = n % 9 == 0, isBush = n % 5 == 0;
                string id = isRock ? "rocher-" + (n % 2 + 1) : isBush ? "buisson-1" : trees[n % trees.Length];
                float scale = isRock ? Next(0.7f, 1.5f) : isBush ? Next(1f, 1.7f) : Next(0.8f, 1.2f);
                _model(id, parent, new Vector3(p.x, Height(p.x, p.y) - 0.12f, p.y), Next(0f, 360f), scale);
            }
        }
    }
}
