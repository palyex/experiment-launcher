using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// La mer des îles. Les vagues sont calculées ici et dans Mer.shader avec les mêmes nombres : les bateaux montent sur celles que l'on voit.
    /// </summary>
    public sealed class SeaView : MonoBehaviour
    {
        /// <summary>Hauteur moyenne de l'eau.</summary>
        public const float Level = -1.5f;

        /// <summary>Un bateau ne va pas plus loin du milieu de la carte.</summary>
        public const float Limit = 430f;

        public static readonly Vector2 Middle = new Vector2(20f, -13.4f);

        // Direction (x, z), longueur d'onde en mètres, hauteur en mètres et vitesse en mètres par seconde. À changer aussi dans Mer.shader.
        private static readonly (Vector2 Way, float Length, float Height, float Speed)[] s_waves =
        {
            (new Vector2(0.86f, 0.51f), 31f, 0.11f, 3.4f), (new Vector2(-0.42f, 0.91f), 17f, 0.06f, 2.6f), (new Vector2(0.97f, -0.24f), 9.5f, 0.035f, 2f)
        };

        private static readonly int Clock = Shader.PropertyToID("_MerTemps"), Surge = Shader.PropertyToID("_MerRaz");

        /// <summary>Milieu et demi-axes de l'île : le raz-de-marée s'y affaiblit. Mêmes nombres dans Mer.shader.</summary>
        private static readonly Vector2 s_island = new Vector2(20f, -13.4f), s_shore = new Vector2(100f, 58f);
        private static SeaView s_current;

        /// <summary>Vrai si le joueur est dans une région où l'on nage et navigue.</summary>
        public static bool IsHere => s_current != null;

        private void OnEnable() => s_current = this;

        private void OnDisable()
        {
            SetSurge(Vector2.up, 0f, 0f);
            if (s_current == this) s_current = null;
        }

        private void Update() => Shader.SetGlobalFloat(Clock, Time.time);

        /// <summary>Hauteur de l'eau à cet endroit, vagues comprises.</summary>
        public static float HeightAt(Vector3 point)
        {
            float height = Level;
            foreach ((Vector2 way, float length, float tall, float speed) in s_waves)
                height += tall * Mathf.Sin((point.x * way.x + point.z * way.y - speed * Time.time) * (2f * Mathf.PI / length));
            return height + SurgeAt(new Vector2(point.x, point.z));
        }

        private static Vector4 s_surge;

        /// <summary>Force du raz-de-marée en cours, en mètres. Zéro la plupart du temps.</summary>
        public static float SurgeHeight => s_surge.w;

        /// <param name="way">Sens dans lequel la vague avance.</param>
        /// <param name="front">Position de la crête, en mètres le long de ce sens, depuis le milieu de l'île.</param>
        internal static void SetSurge(Vector2 way, float front, float height) => Shader.SetGlobalVector(Surge, s_surge = new Vector4(way.x, way.y, front, height));

        /// <summary>La mer se retire un peu, la crête passe, puis l'eau redescend lentement derrière elle.</summary>
        public static float SurgeAt(Vector2 at)
        {
            if (s_surge.w <= 0f) return 0f;
            Vector2 from = at - s_island;
            float ahead = Vector2.Dot(from, new Vector2(s_surge.x, s_surge.y)) - s_surge.z, wide = ahead > 0f ? 8f : 34f;
            float shape = Mathf.Exp(-ahead * ahead / (wide * wide)) - 0.22f * Mathf.Exp(-(ahead - 30f) * (ahead - 30f) / 200f);
            float open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.7f, new Vector2(from.x / s_shore.x, from.y / s_shore.y).magnitude));
            return s_surge.w * shape * Mathf.Lerp(0.45f, 1f, open);
        }

        /// <summary>Profondeur d'eau sous ce point. Zéro ou moins sur une plage.</summary>
        public static float DepthAt(Vector3 point) =>
            Physics.Raycast(new Vector3(point.x, Level + 0.4f, point.z), Vector3.down, out RaycastHit hit, 12f, 1, QueryTriggerInteraction.Ignore) ? Level - hit.point.y : 12f;
    }
}
