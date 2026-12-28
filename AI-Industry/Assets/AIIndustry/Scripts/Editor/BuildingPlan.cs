using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Ouverture dans un mur nord ou sud, en mètres depuis le milieu du mur et depuis le sol.</summary>
    internal readonly struct Opening
    {
        public Opening(float center, float width, float bottom, float top)
        {
            Center = center;
            Width = width;
            Bottom = bottom;
            Top = top;
        }

        public float Center { get; }
        public float Width { get; }
        public float Bottom { get; }
        public float Top { get; }
        public float Left => Center - Width / 2f;
        public float Right => Center + Width / 2f;
    }

    internal enum FacadeStyle { Plaster, Brick, Steel, Glass, SmallChalet, LargeChalet, Refuge, Observatory }

    /// <summary>Dimensions et ouvertures d'un bâtiment, communes à l'intérieur et à l'extérieur.</summary>
    internal sealed class BuildingPlan
    {
        public const float Wall = 0.16f;

        /// <summary>Tous les bâtiments ont leur mur de façade à cette distance du centre de leur terrain.</summary>
        public const float FrontWall = -1.9f;

        public Premises Premises;
        public string Name, FileName;
        public float HalfX, HalfZ, Height;
        /// <summary>Hauteur du sol de l'étage, ou 0. Sépare aussi les ouvertures du bas et du haut d'un même mur.</summary>
        public float Storey;
        public Vector3 Plot;
        public float Yaw;
        public FacadeStyle Style;
        /// <summary>Vrai à la montagne : toit et cour enneigés.</summary>
        public bool IsSnowy => Style >= FacadeStyle.SmallChalet;
        public Opening? Gate;
        public Opening[] FrontWindows = System.Array.Empty<Opening>(), Back = System.Array.Empty<Opening>();

        /// <summary>Décalage du coin bureau et de la porte par rapport à la chambre.</summary>
        public float Shift => HalfX - 2.2f;
        public Opening Door => new Opening(Shift - 0.9f, 0.86f, 0f, 2.06f);

        /// <summary>Position du centre du sol intérieur.</summary>
        public Vector3 Origin => Plot + Quaternion.Euler(0f, Yaw, 0f) * new Vector3(0f, 0f, HalfZ + FrontWall);

        public IReadOnlyList<Opening> Front
        {
            get
            {
                var openings = new List<Opening>(FrontWindows) { Door };
                if (Gate is Opening gate) openings.Add(gate);
                return openings;
            }
        }
    }
}
