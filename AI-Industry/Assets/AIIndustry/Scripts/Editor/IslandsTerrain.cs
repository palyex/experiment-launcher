using AIIndustry.Gameplay;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Forme des îles : plages en pente douce, terrains plats au milieu, collines, lagon et volcan. Le fond descend jusqu'à disparaître sous la mer.</summary>
    internal static class IslandsTerrain
    {
        public const float Ground = -0.07f;
        private const float Deep = -9f, Beach = 13f;

        private static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        /// <summary>Mètres jusqu'au rivage de l'île principale : positif sur l'île, négatif en mer.</summary>
        public static float Inland(float x, float z)
        {
            Vector2 p = new Vector2(x, z) - IslandsPlan.Center;
            float away = p.magnitude, share = new Vector2(p.x / IslandsPlan.Half.x, p.y / IslandsPlan.Half.y).magnitude;
            float edge = share < 0.001f ? IslandsPlan.Half.y : away / share - away;
            // Anses et pointes, sauf au bout des terrains des joueurs, où sont les pontons.
            float calm = Mathf.Lerp(1f, 0.15f, Smooth(34f, 24f, Mathf.Abs(x)));
            return edge + (MountainTerrain.Noise(x, z, 26f, 3) - 0.5f) * 13f * calm * Smooth(0.6f, 0.85f, share);
        }

        /// <summary>Langue de sable plate de l'aérodrome, reliée au rond-point : mètres jusqu'à son rivage.</summary>
        private static float AirfieldInland(float x, float z)
        {
            Vector2 p = new Vector2(x, z) - (IslandsPlan.Airfield + new Vector2(0f, -4f)), beyond = new Vector2(Mathf.Abs(p.x) - 55f, Mathf.Abs(p.y) - 24f);
            float field = -(new Vector2(Mathf.Max(beyond.x, 0f), Mathf.Max(beyond.y, 0f)).magnitude + Mathf.Min(Mathf.Max(beyond.x, beyond.y), 0f));
            Vector2 from = IslandsPlan.Turn, along = IslandsPlan.Airfield + new Vector2(30f, -12f) - from, at = new Vector2(x, z) - from;
            float neck = 14f - (at - along * Mathf.Clamp01(Vector2.Dot(at, along) / along.sqrMagnitude)).magnitude;
            return Mathf.Max(field, neck) + (MountainTerrain.Noise(x, z, 19f, 2) - 0.5f) * 3f;
        }

        private static float Shore(float inland, float top, float x, float z)
        {
            if (inland < 0f) return Mathf.Max(Deep, SeaView.Level + inland * 0.15f + inland * inland * -0.0022f + (MountainTerrain.Noise(x, z, 9f, 2) - 0.5f) * 0.5f * Smooth(-3f, -9f, inland));
            float t = Mathf.Clamp01(inland / Beach);
            return Mathf.Lerp(SeaView.Level, top, 1f - (1f - t) * (1f - t) * (1f - 0.35f * t));
        }

        public static float Height(float x, float z)
        {
            float height = Mathf.Max(Shore(Inland(x, z), Ground, x, z), x < -30f ? Shore(AirfieldInland(x, z) * 1.6f, Ground, x, z) : Deep), aside = Mathf.Abs(z - IslandsPlan.RoadZ);
            // La rue et le rond-point sont creusés dans le sable, le port est assez profond pour le ferry.
            if (x > -58f && x < IslandsPlan.Ferry - 1f && aside < 4.7f) return -0.4f;
            if ((new Vector2(x, z) - IslandsPlan.Turn).magnitude < ValleyPlan.TurnRadius + 1.6f) return -0.6f;
            height = Mathf.Lerp(height, -7f, Smooth(IslandsPlan.Ferry - 5f, IslandsPlan.Ferry - 2f, x) * Smooth(19f, 12f, aside));
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets) height = Mathf.Max(height, Of(islet, x, z));
            return height;
        }

        private static float Of(IslandsPlan.Islet islet, float x, float z)
        {
            var p = new Vector2(x, z);
            Vector2 from = p - islet.Center;
            float away = from.magnitude;
            if (away > islet.Radius + 60f) return Deep;
            float front = Vector2.Dot(from.normalized, islet.Way); // le rivage est régulier du côté du ponton
            float inland = islet.Radius - away + (MountainTerrain.Noise(x + 300f, z, islet.Radius * 0.42f, 3) - 0.5f) * islet.Radius * 0.42f * Smooth(0.95f, 0.6f, front);
            float height = Shore(inland, 0.1f, x, z);
            if (islet.Customer == "pilotis")
            {
                // Atoll : un anneau de sable ouvert vers le large, et un lagon au milieu
                Vector2 lagoon = islet.Center - islet.Way * 7f;
                float inside = (p - lagoon).magnitude;
                return Mathf.Lerp(height, SeaView.Level - 1.5f, Smooth(20f, 14f, inside) + Smooth(0.86f, 0.97f, Vector2.Dot(from.normalized, -islet.Way)) * Smooth(12f, 16f, away) * 0.99f * Smooth(20f, 14f, inside));
            }
            if (inland <= 0f) return height;
            float top = (p - islet.Top).magnitude, reach = islet.Radius * (islet.Hill > 40f ? 0.78f : 0.52f), rise = Mathf.Clamp01(1f - top / reach);
            if (islet.Hill > 40f)
            {
                // Volcan : flancs de plus en plus raides, ravins, et un cratère
                float gully = Mathf.Abs(MountainTerrain.Noise(x, z, 17f, 4) - 0.5f) * 2f, cone = islet.Hill * Mathf.Pow(rise, 1.5f);
                cone += (gully - 0.3f) * 9f * Smooth(0.05f, 0.35f, rise) * Smooth(0.98f, 0.8f, rise);
                float crater = Smooth(12f, 5f, top) * 15f;
                return height + Mathf.Max(0f, Mathf.Min(cone, islet.Hill * 0.86f + 2f * gully) - crater);
            }
            return height + islet.Hill * Smooth(0f, 0.75f, rise) + (MountainTerrain.Noise(x, z, 7f, 2) - 0.45f) * 1.1f * Smooth(0.05f, 0.4f, rise);
        }

        /// <summary>Part de sable à cet endroit, de 0 (herbe) à 1.</summary>
        public static float Sand(float x, float z, float height)
        {
            float patches = Smooth(0.5f, 0.66f, MountainTerrain.Noise(x + 700f, z, 11f, 3)) * Smooth(1.4f, 0.3f, height) * 0.75f;
            return Mathf.Clamp01(Mathf.Max(1f - Smooth(-0.62f, -0.2f, height + (MountainTerrain.Noise(x, z, 4f, 2) - 0.5f) * 0.5f), patches));
        }
    }
}
