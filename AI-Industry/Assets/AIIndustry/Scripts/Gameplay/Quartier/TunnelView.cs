using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Entrée d'un tunnel qui mène à une autre région, à pied comme au volant. L'ouverture est vers -Z, l'origine au milieu de la chaussée.
    /// GameBootstrap regarde si le joueur y entre.
    /// </summary>
    public sealed class TunnelView : MonoBehaviour
    {
        /// <summary>Demi-largeur du passage, trottoirs compris, et profondeur jusqu'au fond.</summary>
        public const float HalfWidth = 4.8f, Depth = 5f;
        private const float ArrivalAt = -7.5f, Lane = 1.5f, Walk = 3.9f;

        [SerializeField] private Region leadsTo;

        [Tooltip("Où commence le voyage, en mètres depuis l'entrée. À bord d'un ferry, il faut être monté tout entier.")]
        [SerializeField] private float entrance = -0.4f;
        [Tooltip("Fond du passage.")]
        [SerializeField] private float depth = Depth;

        public Region LeadsTo => leadsTo;

        /// <summary>Direction de celui qui en sort, en degrés.</summary>
        public float ExitYaw => transform.eulerAngles.y + 180f;

        /// <summary>Volume couvert par la voûte.</summary>
        public Bounds Inside
        {
            get
            {
                var inside = new Bounds(transform.TransformPoint(new Vector3(-HalfWidth, -0.5f, Mathf.Min(entrance, 6.6f) + 0.3f)), Vector3.zero);
                inside.Encapsulate(transform.TransformPoint(new Vector3(HalfWidth, 6f, 40f)));
                return inside;
            }
        }

        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < HalfWidth + 0.5f && local.z > entrance && local.z < depth + 1f && local.y > -1f && local.y < 6f;
        }

        /// <summary>Là où l'on ressort : sur la voie de droite en véhicule, sur le trottoir à pied. Toujours hors du tunnel, sinon on y rentrerait aussitôt.</summary>
        public Vector3 Exit(bool drives) => transform.TransformPoint(new Vector3(drives ? -Lane : -Walk, drives ? 0f : 0.25f, ArrivalAt));
    }
}
