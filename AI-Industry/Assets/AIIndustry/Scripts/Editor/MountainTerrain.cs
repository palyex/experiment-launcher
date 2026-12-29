using System;
using System.Collections.Generic;
using AIIndustry.Gameplay;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Forme de la montagne : un plateau où vivent les joueurs, une route qui en descend en tournant autour, et une vallée au nord.
    /// Mêmes repères que la ville : les terrains et leur rue sont exactement aux mêmes endroits.
    /// </summary>
    internal sealed class MountainTerrain
    {
        /// <summary>Hauteur du sol de la vallée.</summary>
        public const float Valley = -55f;

        /// <summary>Demi-largeur de la chaussée.</summary>
        public const float HalfRoad = 3.6f;

        private const float Ground = -0.07f, HalfX = 62f, HalfZ = 31f, CenterZ = -13.4f, FirstLoop = 10f, LastLoop = 80f, Turns = 1.25f, Step = 3f;

        /// <summary>Village, en x et z : plat, et entouré de murs invisibles.</summary>
        public static readonly Rect Village = Rect.MinMaxRect(-106f, 121f, 106f, 278f);

        /// <summary>Terrain fin, où l'on marche. Au-delà commence le décor.</summary>
        public static readonly Rect Near = Rect.MinMaxRect(-168f, -128f, 168f, 320f);

        /// <summary>Terrain plat de l'aérodrome, au nord du village.</summary>
        public static readonly Rect Airfield = Rect.MinMaxRect(-76f, 262f, 24f, 306f);

        /// <summary>Entrée du tunnel vers la ville, au bout de la montée des Sapins. Il s'enfonce vers l'ouest.</summary>
        public static readonly Vector2 Tunnel = new Vector2(-112f, 150f);

        /// <summary>Milieu du torrent, en z.</summary>
        public const float RiverZ = 222f, HalfRiver = 4.2f;

        /// <summary>Milieu de la route, du plateau au village, un point tous les trois mètres environ.</summary>
        public IReadOnlyList<Vector3> Road => _road;

        /// <summary>Rues du village, sur terrain plat.</summary>
        public IReadOnlyList<Vector3[]> Streets { get; }

        private readonly List<Vector3> _road = new List<Vector3>();
        private readonly Dictionary<Vector2Int, List<(Vector3 A, Vector3 B, bool IsStreet)>> _cells = new Dictionary<Vector2Int, List<(Vector3, Vector3, bool)>>();
        private const float Cell = 20f, Reach = 18f;

        public MountainTerrain(IReadOnlyList<Vector3[]> streets)
        {
            Streets = streets;
            BuildRoad();
            for (int i = 0; i + 1 < _road.Count; i++) Remember(_road[i], _road[i + 1], false);
            foreach (Vector3[] street in streets)
                for (int i = 0; i + 1 < street.Length; i++) Remember(street[i], street[i + 1], true);
        }

        // ---------- Route ----------

        /// <summary>Point de la spirale. « turn » : 0 à l'est, un quart au nord, en tours.</summary>
        private static Vector3 Spiral(float turn)
        {
            float angle = turn * 2f * Mathf.PI, away = Mathf.Lerp(FirstLoop, LastLoop, turn / Turns);
            var place = new Vector3(Mathf.Cos(angle) * (HalfX + away), 0f, CenterZ + Mathf.Sin(angle) * (HalfZ + away));
            return place;
        }

        private void BuildRoad()
        {
            var plan = new List<Vector3>();
            const float join = 0.055f; // la rue du plateau rejoint la spirale par un virage
            Vector3 onto = Spiral(join), ahead = (Spiral(join + 0.004f) - onto).normalized;
            Bezier(plan, new Vector3(49f, 0f, CenterZ), new Vector3(66f, 0f, CenterZ), onto - ahead * 10f, onto);
            for (float turn = join + 0.002f; turn < Turns; turn += 0.002f) plan.Add(Spiral(turn));
            Vector3 end = plan[plan.Count - 1];
            Bezier(plan, end, end + Vector3.left * 17f, new Vector3(-26f, 0f, 104f), new Vector3(-26f, 0f, 124f));

            // Points réguliers, puis pente régulière : adoucie en haut et en bas.
            var even = new List<Vector3> { plan[0] };
            float left = Step;
            for (int i = 0; i + 1 < plan.Count; i++)
            {
                Vector3 from = plan[i], to = plan[i + 1];
                while (Vector3.Distance(from, to) >= left)
                {
                    from = Vector3.MoveTowards(from, to, left);
                    even.Add(from);
                    left = Step;
                }
                left -= Vector3.Distance(from, to);
            }
            even.Add(plan[plan.Count - 1]);
            float top = -0.17f, soft = 0.05f;
            for (int i = 0; i < even.Count; i++)
            {
                float t = i / (even.Count - 1f), eased = t < soft ? t * t / (2f * soft) : t > 1f - soft ? 1f - soft - (1f - t) * (1f - t) / (2f * soft) : t - soft / 2f;
                _road.Add(new Vector3(even[i].x, Mathf.Lerp(top, Valley, eased / (1f - soft)), even[i].z));
            }
        }

        private static void Bezier(List<Vector3> points, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f, u = 1f - t;
                points.Add(u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d);
            }
        }

        private void Remember(Vector3 a, Vector3 b, bool isStreet)
        {
            int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - Reach) / Cell), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + Reach) / Cell);
            int z0 = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - Reach) / Cell), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z) + Reach) / Cell);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<(Vector3, Vector3, bool)>();
                    list.Add((a, b, isStreet));
                }
        }

        /// <summary>Distance à la chaussée la plus proche et sa hauteur à cet endroit.</summary>
        public float ToRoad(float x, float z, out float height)
        {
            float best = Reach;
            height = 0f;
            if (!_cells.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out var list)) return best;
            var p = new Vector2(x, z);
            foreach ((Vector3 a, Vector3 b, bool _) in list)
            {
                Vector2 from = new Vector2(a.x, a.z), along = new Vector2(b.x, b.z) - from;
                float t = Mathf.Clamp01(Vector2.Dot(p - from, along) / along.sqrMagnitude), away = (from + along * t - p).magnitude;
                if (away >= best) continue;
                best = away;
                height = Mathf.Lerp(a.y, b.y, t);
            }
            return best;
        }

        // ---------- Relief ----------

        /// <summary>Distance au plateau, comptée comme pour la spirale : 0 sur son bord, négative dessus.</summary>
        public static float FromPlateau(float x, float z)
        {
            float dz = z - CenterZ, low = -HalfZ + 1f, high = 900f;
            for (int i = 0; i < 22; i++)
            {
                float middle = (low + high) / 2f, a = x / (HalfX + middle), b = dz / (HalfZ + middle);
                if (a * a + b * b > 1f) low = middle;
                else high = middle;
            }
            return (low + high) / 2f;
        }

        public static float Noise(float x, float z, float size, int octaves)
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
            for (int i = 0; i < 6; i++)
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

        private static float Outside(Rect area, float x, float z)
        {
            float dx = Mathf.Max(area.xMin - x, 0f, x - area.xMax), dz = Mathf.Max(area.yMin - z, 0f, z - area.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        /// <summary>Hauteur du terrain, route creusée comprise.</summary>
        public float Height(float x, float z)
        {
            float away = FromPlateau(x, z), village = Outside(Village, x, z);
            // Flanc du plateau, à la même pente que la route qui l'entoure
            float down = Mathf.InverseLerp(5f, LastLoop + 2f, away), height = Mathf.Lerp(Ground, Valley, down);
            float rough = Smooth(4f, 24f, away) * Smooth(2f, 34f, village);
            height += rough * ((Noise(x, z, 34f, 4) - 0.46f) * 15f + (Ridges(x, z, 46f) - 0.35f) * 5f * (1f - Smooth(60f, 110f, away)));
            // Au loin, les grands sommets ferment la vallée
            float range = Outside(Rect.MinMaxRect(-150f, -110f, 150f, 292f), x, z);
            height += Smooth(0f, 60f, range) * 16f * Noise(x + 90f, z, 70f, 3) + Smooth(10f, 330f, range) * (46f + 262f * Mathf.Pow(Ridges(x + 60f, z - 40f, 270f), 1.3f));
            if (village <= 0f) height = Valley + 0.02f;
            else height = Mathf.Lerp(Valley + 0.02f, height, Smooth(0f, 34f, Outside(Airfield, x, z)));
            // Rue du plateau : le terrain passe dessous
            if (x > -58f && x < 51f && Mathf.Abs(z - CenterZ) < 4.7f) return -0.4f;

            if ((new Vector2(x, z) - ValleyPlan.PlateauTurn).magnitude < ValleyPlan.TurnRadius + 1.6f) return -0.6f;

            // Le torrent creuse son lit
            float river = Mathf.Abs(z - RiverCenter(x)), bed = Smooth(HalfRiver + 1.6f, HalfRiver - 0.8f, river) * Smooth(210f, 150f, Mathf.Abs(x));
            height = Mathf.Lerp(height, Mathf.Min(height, Valley - 2.6f), bed);

            // Tunnel : la rue suit un vallon jusqu'à l'entrée, puis la colline passe par-dessus.
            float along = Tunnel.x - x, across = Mathf.Abs(z - Tunnel.y);
            if (x < Village.xMin && across < 40f && along < 60f)
            {
                float hill = Mathf.Max(height, Valley + 9.6f * Smooth(30f, 10f, across) * Smooth(60f, 25f, along));
                float valley = Mathf.Lerp(Valley + 0.02f, height, Smooth(9f, 34f, across)) - 0.32f * Smooth(HalfRoad + 2.2f, HalfRoad + 0.6f, across);
                return Mathf.Lerp(valley, hill, Smooth(5.2f, 7.9f, along));
            }

            // La route : un replat, puis le terrain rejoint sa pente naturelle
            float toRoad = ToRoad(x, z, out float road);
            if (toRoad >= Reach) return height;
            float under = road - 0.3f, edge = road + 0.02f;
            if (bed > 0.01f) return height; // le pont passe au-dessus
            bool flat = village <= 0f;
            float beside = Mathf.Lerp(under, edge, Smooth(HalfRoad + 1.2f, HalfRoad + 2.8f, toRoad));
            if ((new Vector2(x, z) - ValleyPlan.BelvedereTurn).magnitude < ValleyPlan.TurnRadius + 1.2f) return under;
            return flat ? Mathf.Lerp(under, height, Smooth(HalfRoad + 0.4f, HalfRoad + 2.4f, toRoad)) : Mathf.Lerp(beside, height, Smooth(HalfRoad + 3f, Reach, toRoad));
        }

        /// <summary>Milieu du torrent : droit dans le village, sinueux au-delà.</summary>
        public static float RiverCenter(float x)
        {
            float beyond = Mathf.Max(0f, Mathf.Abs(x) - Village.xMax);
            return RiverZ + Mathf.Sin(beyond * 0.045f) * 9f * Smooth(0f, 30f, beyond);
        }

        /// <summary>Densité de la forêt : 0 clairière, 1 sous-bois serré.</summary>
        public float Woods(float x, float z, float height)
        {
            float dense = Mathf.InverseLerp(0.4f, 0.54f, Noise(x + 400f, z, 58f, 3)) * Mathf.InverseLerp(62f, 28f, height);
            dense *= Mathf.InverseLerp(22f, 42f, FromPlateau(x, z)) * Mathf.InverseLerp(5f, 16f, Outside(Village, x, z)) * Mathf.InverseLerp(4f, 18f, Outside(Airfield, x, z)) * Mathf.InverseLerp(HalfRoad + 13f, HalfRoad + 20f, ToRoad(x, z, out _)) * Mathf.InverseLerp(5f, 9f, Mathf.Abs(z - RiverCenter(x)));
            return Mathf.Clamp01(dense);
        }

        /// <summary>Point du tour « turn » (0 à 1), à « away » mètres du terrain fin.</summary>
        public static Vector2 Around(float turn, float away)
        {
            float angle = turn * Mathf.PI * 2f, round = Mathf.Min(60f + away * 0.9f, away * 1.2f);
            var half = new Vector2(Near.width / 2f + away, Near.height / 2f + away);
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float reach = Mathf.Min(half.x / Mathf.Max(1e-5f, Mathf.Abs(way.x)), half.y / Mathf.Max(1e-5f, Mathf.Abs(way.y)));
            Vector2 p = way * reach, inner = half - Vector2.one * round;
            var beyond = new Vector2(Mathf.Abs(p.x) - inner.x, Mathf.Abs(p.y) - inner.y);
            if (round > 0f && beyond.x > 0f && beyond.y > 0f)
            {
                beyond = beyond.normalized * round;
                p = new Vector2(Mathf.Sign(p.x) * (inner.x + beyond.x), Mathf.Sign(p.y) * (inner.y + beyond.y));
            }
            return p + Near.center;
        }
    }
}
