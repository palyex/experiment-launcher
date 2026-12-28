using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Bois ou laque d'une vitrine.</summary>
    public enum ShowcaseFinish { Walnut = 0, Oak, Black, White, Navy, Brass }

    /// <summary>Couleur de ses lumières.</summary>
    public enum ShowcaseLight { Warm = 0, White, Blue, Violet, Pink, Red, Green, Rainbow, Off }

    /// <summary>Fond, derrière les PC.</summary>
    public enum ShowcaseBack { Slats = 0, Felt, Mirror, Hexagons }

    /// <summary>Morceau de mur assez large pour une vitrine. Son placement est le milieu de la tablette du bas, dos au mur.</summary>
    public sealed class ShowcaseSpot
    {
        public ShowcaseSpot(string id, Placement placement, int slots)
        {
            Id = id;
            Placement = placement;
            Slots = slots;
        }

        public string Id { get; }
        public Placement Placement { get; }

        /// <summary>Nombre de PC qu'elle peut montrer.</summary>
        public int Slots { get; }

        /// <summary>Où se pose le PC de ce rang : le côté vitré vers la pièce.</summary>
        public Placement Slot(int index)
        {
            double along = (index - (Slots - 1) / 2.0) * ShowcaseCatalog.SlotWidth, turn = Placement.Yaw * Math.PI / 180;
            const double inward = ShowcaseCatalog.ShelfDepth / 2; // la vitrine est repérée au ras du mur, le PC se pose au milieu de la profondeur
            return new Placement(Placement.X + along * Math.Cos(turn) - inward * Math.Sin(turn), Placement.Y, Placement.Z - along * Math.Sin(turn) - inward * Math.Cos(turn), Placement.Yaw);
        }
    }

    /// <summary>Vitrines murales du menuisier.</summary>
    public static class ShowcaseCatalog
    {
        /// <summary>Place d'un PC, en mètres.</summary>
        public const double SlotWidth = 0.66;

        /// <summary>Profondeur de l'étagère, du mur à la porte vitrée, en mètres.</summary>
        public const double ShelfDepth = 0.44;

        /// <summary>Temps que met le menuisier à venir, et durée de la pose une fois sur place.</summary>
        public const double CarpenterSeconds = 24, WorkSeconds = 14;

        /// <summary>Une vitrine coûte plus cher qu'une prise, et la suivante plus cher que la première.</summary>
        private const int SocketsPerSlot = 2;

        public static Money Price(Premises premises, int slots, int installed) =>
            Money.FromCents(PremisesCatalog.Get(premises).SocketPrice.Cents * SocketsPerSlot * slots * (installed + 1));

        public static readonly IReadOnlyList<ShowcaseFinish> Finishes = (ShowcaseFinish[])Enum.GetValues(typeof(ShowcaseFinish));
        public static readonly IReadOnlyList<ShowcaseLight> Lights = (ShowcaseLight[])Enum.GetValues(typeof(ShowcaseLight));
        public static readonly IReadOnlyList<ShowcaseBack> Backs = (ShowcaseBack[])Enum.GetValues(typeof(ShowcaseBack));

        public static bool Exists(ShowcaseFinish finish, ShowcaseLight light, ShowcaseBack back) =>
            Enum.IsDefined(typeof(ShowcaseFinish), finish) && Enum.IsDefined(typeof(ShowcaseLight), light) && Enum.IsDefined(typeof(ShowcaseBack), back);
    }
}
