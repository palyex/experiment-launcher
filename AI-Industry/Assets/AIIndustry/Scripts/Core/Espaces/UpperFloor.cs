namespace AIIndustry.Core
{
    /// <summary>
    /// Étage d'un grand local : une mezzanine au fond, et l'escalier qui y monte le long du mur ouest, du sud vers le nord.
    /// Repère du local, en mètres. Rien ne se pose sur l'escalier ni dans le vide.
    /// </summary>
    public sealed class UpperFloor
    {
        public UpperFloor(double height, double edge, double stairsX, double stairsStart, double stairsEnd)
        {
            Height = height;
            Edge = edge;
            StairsX = stairsX;
            StairsStart = stairsStart;
            StairsEnd = stairsEnd;
        }

        /// <summary>Hauteur de son sol.</summary>
        public double Height { get; }

        /// <summary>Le plancher va de ce Z jusqu'au mur du fond. L'escalier y laisse un trou.</summary>
        public double Edge { get; }

        /// <summary>L'escalier occupe tout ce qui est à l'ouest de ce X...</summary>
        public double StairsX { get; }

        /// <summary>... de sa première marche...</summary>
        public double StairsStart { get; }

        /// <summary>... à la dernière, en haut.</summary>
        public double StairsEnd { get; }

        /// <summary>1 à l'étage, 0 au rez-de-chaussée.</summary>
        public int Storey(double y) => y > Height - 0.5 ? 1 : 0;

        internal bool HasFloor(double x, double z, int storey) => !(x < StairsX && z > StairsStart && z < StairsEnd) && (storey == 0 || z >= Edge);
    }
}
