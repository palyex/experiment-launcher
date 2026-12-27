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
        public SocketDefinition(string id, SocketKind kind, double x, double y, double z, int extraRank = 0)
        {
            Id = id;
            Kind = kind;
            X = x;
            Y = y;
            Z = z;
            ExtraRank = extraRank;
        }

        /// <summary>0 : déjà là en arrivant. Sinon, la première que l'électricien ajoutera porte le numéro 1, la suivante 2...</summary>
        public int ExtraRank { get; }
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

        public SpaceLayout(double width, double depth, IReadOnlyList<SocketDefinition> sockets, IReadOnlyList<Placement> computerSpots = null)
        {
            _computerSpots = computerSpots ?? Array.Empty<Placement>();
            _halfX = width / 2;
            _halfZ = depth / 2;
            Sockets = sockets;
        }

        /// <summary>Taille de la chambre, sans prise.</summary>
        public static SpaceLayout Default { get; } = new SpaceLayout(4.4, 3.8, Array.Empty<SocketDefinition>());

        public IReadOnlyList<SocketDefinition> Sockets { get; }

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

        public bool IsInstalled(SocketDefinition socket, int extraSockets) => socket.ExtraRank <= extraSockets;

        /// <summary>Où les déménageurs posent ce PC : une place prévue, sinon une rangée au milieu du local.</summary>
        public Placement ComputerSpot(int index) => index < _computerSpots.Count ? _computerSpots[index]
            : new Placement(Math.Min(_halfX - 0.4, -_halfX + 0.6 + index % 5 * 0.7), 0, Math.Max(-_halfZ + 0.4, _halfZ - 0.6 - index / 5 * 0.7), 0);

        // Écrit pour que « pas un nombre » soit refusé aussi.
        public bool Contains(Placement place) =>
            Math.Abs(place.X) <= _halfX && Math.Abs(place.Z) <= _halfZ && place.Y >= -0.05 && place.Y <= MaxHeight && Math.Abs(place.Yaw) <= 100000;

        /// <summary>Prise utilisable la plus proche qu'un câble de cette longueur peut atteindre, ou null.</summary>
        /// <param name="isUsable">Dit si une prise est installée et libre, ou null pour les accepter toutes.</param>
        /// <param name="wanted">Prise choisie par le joueur, ou null pour la plus proche.</param>
        public SocketDefinition Reach(SocketKind kind, Placement from, int lengthMm, Func<SocketDefinition, bool> isUsable = null, string wanted = null)
        {
            SocketDefinition best = null;
            double bestDistance = lengthMm / 1000.0;
            foreach (SocketDefinition socket in Sockets)
            {
                if (socket.Kind != kind || wanted != null && socket.Id != wanted || isUsable != null && !isUsable(socket)) continue;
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
