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

        private static readonly int Clock = Shader.PropertyToID("_MerTemps");
        private static SeaView s_current;

        /// <summary>Vrai si le joueur est dans une région où l'on nage et navigue.</summary>
        public static bool IsHere => s_current != null;

        private void OnEnable() => s_current = this;

        private void OnDisable()
        {
            if (s_current == this) s_current = null;
        }

        private void Update() => Shader.SetGlobalFloat(Clock, Time.time);

        /// <summary>Hauteur de l'eau à cet endroit, vagues comprises.</summary>
        public static float HeightAt(Vector3 point)
        {
            float height = Level;
            foreach ((Vector2 way, float length, float tall, float speed) in s_waves)
                height += tall * Mathf.Sin((point.x * way.x + point.z * way.y - speed * Time.time) * (2f * Mathf.PI / length));
            return height;
        }

        /// <summary>Profondeur d'eau sous ce point. Zéro ou moins sur une plage.</summary>
        public static float DepthAt(Vector3 point) =>
            Physics.Raycast(new Vector3(point.x, Level + 0.4f, point.z), Vector3.down, out RaycastHit hit, 12f, 1, QueryTriggerInteraction.Ignore) ? Level - hit.point.y : 12f;
    }
}
