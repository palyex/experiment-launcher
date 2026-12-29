using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Endroit où un objet est posé, dans le repère du local : mètres et degrés.</summary>
    public readonly struct Placement
    {
        public Placement(double x, double y, double z, double yaw)
        {
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
        }

        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        public double Yaw { get; }
    }

    public enum SocketKind
    {
        /// <summary>Prise de courant.</summary>
        Power = 0,
        /// <summary>Port de la box internet.</summary>
        Network
    }

    /// <summary>Endroit où l'on branche un câble : prise murale ou box internet.</summary>
    public sealed class SocketDefinition
    {
        public SocketDefinition(string id, SocketKind kind, double x, double y, double z, int extraRank = 0, int outlets = 1)
        {
            Id = id;
            Kind = kind;
            X = x;
            Y = y;
            Z = z;
            ExtraRank = extraRank;
            Outlets = outlets;
        }

        /// <summary>0 : déjà là en arrivant. Sinon, la première que l'électricien ajoutera porte le numéro 1, la suivante 2...</summary>
        public int ExtraRank { get; }

        /// <summary>Nombre de PC qu'elle peut alimenter : un pour une prise murale, plusieurs pour une multiprise.</summary>
        public int Outlets { get; }
        public string Id { get; }
        public SocketKind Kind { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
    }

    /// <summary>
    /// Limites d'un local et emplacement de ses prises. C'est la partie qui les connaît, pas le joueur :
    /// rien ne peut être posé dehors ou chez quelqu'un d'autre.
    /// </summary>
    public sealed class SpaceLayout
    {
        /// <summary>Plus haut, on ne pourrait plus atteindre l'objet.</summary>
        public const double MaxHeight = 1.7;

        private readonly double _halfX;
        private readonly double _halfZ;
        private readonly IReadOnlyList<Placement> _computerSpots;
        private readonly IReadOnlyList<Placement> _serverSpots;

        /// <param name="computerSpots">Où les déménageurs posent les PC.</param>
        /// <param name="serverSpots">Où ils posent les serveurs.</param>
        /// <param name="docks">Quai : où arrivent les baies commandées. Vide si ce local n'en reçoit pas.</param>
        /// <param name="showcases">Murs où le menuisier peut poser une vitrine.</param>
        /// <param name="top">Second étage, ou null.</param>
        public SpaceLayout(double width, double depth, IReadOnlyList<SocketDefinition> sockets, IReadOnlyList<Placement> computerSpots = null, UpperFloor upper = null, IReadOnlyList<Placement> serverSpots = null, IReadOnlyList<Placement> docks = null, UpperFloor top = null, LiftShaft lift = null, IReadOnlyList<ShowcaseSpot> showcases = null)
        {
            _computerSpots = computerSpots ?? Array.Empty<Placement>();
            _serverSpots = serverSpots ?? Array.Empty<Placement>();
            Docks = docks ?? Array.Empty<Placement>();
            Showcases = showcases ?? Array.Empty<ShowcaseSpot>();
            Upper = upper;
            Top = top;
            Lift = lift;
            _halfX = width / 2;
            _halfZ = depth / 2;
            Sockets = sockets;
        }

        /// <summary>Taille de la chambre, sans prise.</summary>
        public static SpaceLayout Default { get; } = new SpaceLayout(4.4, 3.8, Array.Empty<SocketDefinition>());

        public IReadOnlyList<SocketDefinition> Sockets { get; }
        public IReadOnlyList<Placement> Docks { get; }

        /// <summary>Murs où le menuisier peut poser une vitrine.</summary>
        public IReadOnlyList<ShowcaseSpot> Showcases { get; }

        /// <summary>Étage, ou null.</summary>
        public UpperFloor Upper { get; }

        /// <summary>Second étage, ou null.</summary>
        public UpperFloor Top { get; }

        /// <summary>Ascenseur, ou null.</summary>
        public LiftShaft Lift { get; }

        /// <summary>0 au rez-de-chaussée, 1 à l'étage, 2 au second.</summary>
        public int Storey(double y) => Top != null && y > Top.Height - 0.5 ? 2 : Upper != null && y > Upper.Height - 0.5 ? 1 : 0;

        /// <summary>Hauteur du sol sur lequel on se trouve.</summary>
        public double FloorAt(double y) => FloorOf(Storey(y))?.Height ?? 0;

        private UpperFloor FloorOf(int storey) => storey == 2 ? Top : storey == 1 ? Upper : null;

        /// <summary>Nombre de prises que l'électricien peut ajouter dans ce local.</summary>
        public int MaxExtraSockets
        {
            get
            {
                int count = 0;
                foreach (SocketDefinition socket in Sockets) count = Math.Max(count, socket.ExtraRank);
                return count;
            }
        }

        public static bool IsInstalled(SocketDefinition socket, Func<int, bool> isAdded) => socket.ExtraRank == 0 || isAdded(socket.ExtraRank);

        /// <summary>Rangs des prises que l'électricien peut ajouter à cet étage, dans l'ordre.</summary>
        public IEnumerable<int> ExtraRanks(int storey)
        {
            var ranks = new SortedSet<int>();
            foreach (SocketDefinition socket in Sockets)
                if (socket.ExtraRank > 0 && Storey(socket.Y) == storey) ranks.Add(socket.ExtraRank);
            return ranks;
        }

        /// <summary>Où les déménageurs posent ce PC : une place prévue, sinon une rangée au milieu du local.</summary>
        public Placement ComputerSpot(int index) => index < _computerSpots.Count ? _computerSpots[index] : FreeSpot(index, Upper?.Height ?? 0);

        /// <summary>La même chose pour une baie, toujours au rez-de-chaussée.</summary>
        public Placement ServerSpot(int index) => index < _serverSpots.Count ? _serverSpots[index] : FreeSpot(index, 0);

        private Placement FreeSpot(int index, double floor) =>
            new Placement(Math.Min(_halfX - 0.4, -_halfX + 0.6 + index % 5 * 0.7), floor, Math.Max(-_halfZ + 0.4, _halfZ - 0.6 - index / 5 * 0.7), 0);

        // Écrit pour que « pas un nombre » soit refusé aussi.
        public bool Contains(Placement place) =>
            Math.Abs(place.X) <= _halfX && Math.Abs(place.Z) <= _halfZ && place.Y - FloorAt(place.Y) >= -0.05 && place.Y - FloorAt(place.Y) <= MaxHeight && Math.Abs(place.Yaw) <= 100000
            && HasFloor(place) && (Lift == null || !Lift.Covers(place.X, place.Z));

        private bool HasFloor(Placement place) => FloorOf(Storey(place.Y)) is UpperFloor floor ? floor.HasFloor(place.X, place.Z) : Upper == null || !Upper.IsStairs(place.X, place.Z);

        /// <summary>Prise utilisable la plus proche qu'un câble de cette longueur peut atteindre, ou null.</summary>
        /// <param name="isUsable">Dit si une prise est installée et libre, ou null pour les accepter toutes.</param>
        /// <param name="wanted">Prise choisie par le joueur, ou null pour la plus proche.</param>
        /// <param name="sockets">Prises parmi lesquelles chercher, ou null pour celles du local.</param>
        public SocketDefinition Reach(SocketKind kind, Placement from, int lengthMm, Func<SocketDefinition, bool> isUsable = null, string wanted = null, IEnumerable<SocketDefinition> sockets = null)
        {
            SocketDefinition best = null;
            double bestDistance = lengthMm / 1000.0;
            foreach (SocketDefinition socket in sockets ?? Sockets)
            {
                if (socket.Kind != kind || wanted != null && socket.Id != wanted || isUsable != null && !isUsable(socket)) continue;
                if (Storey(socket.Y) != Storey(from.Y)) continue; // un câble ne traverse pas le plancher
                double distance = Distance(socket, from);
                if (distance > bestDistance) continue;
                best = socket;
                bestDistance = distance;
            }
            return best;
        }

        public static double Distance(SocketDefinition socket, Placement from)
        {
            double x = socket.X - from.X, y = socket.Y - from.Y, z = socket.Z - from.Z;
            return Math.Sqrt(x * x + y * y + z * z);
        }
    }
}
