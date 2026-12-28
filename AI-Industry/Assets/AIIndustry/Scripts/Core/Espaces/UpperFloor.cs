namespace AIIndustry.Core
{
    /// <summary>
    /// Étage d'un grand local : un plancher au fond, l'escalier qui y monte le long du mur ouest, du sud vers le nord,
    /// et parfois une chambre au sud-est, au-dessus de l'entrée. Repère du local, en mètres. Rien ne se pose sur l'escalier ni dans le vide.
    /// </summary>
    public sealed class UpperFloor
    {
        /// <param name="roomX">À l'est de ce X, le plancher continue jusqu'à la façade. Infini s'il n'y a pas de chambre.</param>
        public UpperFloor(double height, double edge, double stairsX, double stairsStart, double stairsEnd, double roomX = double.PositiveInfinity)
        {
            Height = height;
            Edge = edge;
            StairsX = stairsX;
            StairsStart = stairsStart;
            StairsEnd = stairsEnd;
            RoomX = roomX;
        }

        /// <summary>Étage plein, où l'on arrive seulement par l'ascenseur.</summary>
        public static UpperFloor Full(double height) => new UpperFloor(height, double.NegativeInfinity, double.NegativeInfinity, 0, 0);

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
        public double RoomX { get; }

        /// <summary>Vrai si ce point est sur l'escalier ou au-dessus de lui.</summary>
        internal bool IsStairs(double x, double z) => x < StairsX && z > StairsStart && z < StairsEnd;

        internal bool HasFloor(double x, double z) => !IsStairs(x, z) && (z >= Edge || x >= RoomX);
    }

    /// <summary>Gaine d'ascenseur : elle traverse tous les étages, et rien ne s'y pose, ni devant sa porte.</summary>
    public sealed class LiftShaft
    {
        public LiftShaft(double x, double z, double halfX, double halfZ)
        {
            X = x;
            Z = z;
            HalfX = halfX;
            HalfZ = halfZ;
        }

        public double X { get; }
        public double Z { get; }
        public double HalfX { get; }
        public double HalfZ { get; }

        internal bool Covers(double x, double z) => System.Math.Abs(x - X) < HalfX && System.Math.Abs(z - Z) < HalfZ;
    }
}
