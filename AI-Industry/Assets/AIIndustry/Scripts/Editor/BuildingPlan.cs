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

    /// <summary>Balcon sur la mer, au milieu du mur nord, de plain-pied avec un étage. On y sort par une baie.</summary>
    internal readonly struct Balcony
    {
        public Balcony(float floor, float width, float depth)
        {
            Floor = floor;
            Width = width;
            Depth = depth;
        }

        public float Floor { get; }
        public float Width { get; }
        public float Depth { get; }
    }

    internal enum FacadeStyle { Plaster, Brick, Steel, Glass, SmallChalet, LargeChalet, Refuge, Observatory, SmallVilla, LargeVilla, Marina, LagoonPalace }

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
        /// <summary>Hauteur du sol du second étage, ou 0.</summary>
        public float TopStorey;
        /// <summary>À l'est de ce X, l'étage continue jusqu'à la façade. 0 s'il n'y a pas d'étage.</summary>
        public float RoomX;
        /// <summary>Étage de la chambre et du bureau : le plus haut.</summary>
        public float HomeFloor => TopStorey > 0f ? TopStorey : Storey;
        /// <summary>Sols des étages, du plus bas au plus haut.</summary>
        public float[] Storeys => TopStorey > 0f ? new[] { Storey, TopStorey } : Storey > 0f ? new[] { Storey } : System.Array.Empty<float>();
        /// <summary>Hauteur du plafond au-dessus de ce point.</summary>
        public float CeilingOver(float y)
        {
            foreach (float floor in Storeys) if (y < floor) return floor - 0.2f;
            return Height;
        }
        public Vector3 Plot;
        public float Yaw;
        public FacadeStyle Style;
        /// <summary>Vrai à la montagne : toit et cour enneigés.</summary>
        public bool IsSnowy => Style >= FacadeStyle.SmallChalet && Style <= FacadeStyle.Observatory;
        /// <summary>Vrai aux îles : terrasse, jardin de palmiers et ponton.</summary>
        public bool IsTropical => Style >= FacadeStyle.SmallVilla;
        /// <summary>Aux îles : baie du mur nord, toujours ouverte sur la terrasse. Elle fait aussi partie de « Back ».</summary>
        public Opening? Bay;
        public Balcony[] Balconies = System.Array.Empty<Balcony>();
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
