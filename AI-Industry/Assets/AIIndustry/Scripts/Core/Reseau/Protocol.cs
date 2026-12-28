using System;
using System.IO;
using System.Text;

namespace AIIndustry.Core
{
    /// <summary>Pourquoi l'entrée dans une partie est refusée, ou pourquoi elle s'arrête.</summary>
    public enum FarewellReason : byte
    {
        /// <summary>L'hôte a fermé la partie, ou la connexion est coupée.</summary>
        Closed,
        OtherVersion,
        WrongCode,
        Full,
        Kicked,
        /// <summary>Personne ne répond à cette adresse.</summary>
        Unreachable,
        /// <summary>Les deux ordinateurs ne sont plus d'accord sur l'état de la partie.</summary>
        OutOfStep,
        /// <summary>La partie de l'invité est illisible.</summary>
        BadSave
    }

    /// <summary>Où se trouve le véhicule sorti d'un joueur, conduit ou garé.</summary>
    public readonly struct VehiclePose
    {
        public VehiclePose(float x, float y, float z, float yaw, float steering, bool isDriven, bool isTrunkOpen = false)
        {
            IsTrunkOpen = isTrunkOpen;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Steering = steering;
            IsDriven = isDriven;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float Yaw { get; }

        /// <summary>Angle des roues avant, en degrés.</summary>
        public float Steering { get; }
        public bool IsDriven { get; }
        public bool IsTrunkOpen { get; }
    }

    /// <summary>Où se tient un joueur et où il regarde. Purement visuel : aucune règle n'en dépend.</summary>
    public readonly struct PlayerPose
    {
        public PlayerPose(float x, float y, float z, float yaw, float pitch, Region region = Region.Town, VehiclePose? vehicle = null, VehiclePose? borrowed = null)
        {
            Borrowed = borrowed;
            Region = region;
            Vehicle = vehicle;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Pitch = pitch;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float Yaw { get; }
        public float Pitch { get; }

        /// <summary>Carte où il se promène, qui n'est pas toujours celle où il habite.</summary>
        public Region Region { get; }

        /// <summary>Null si aucun véhicule n'est sorti.</summary>
        public VehiclePose? Vehicle { get; }

        /// <summary>Véhicule d'un autre joueur qu'il est en train de conduire, ou null.</summary>
        public VehiclePose? Borrowed { get; }

        internal void Write(BinaryWriter writer)
        {
            foreach (float value in new[] { X, Y, Z, Yaw, Pitch }) writer.Write(value);
            writer.Write((byte)Region);
            Write(writer, Vehicle);
            Write(writer, Borrowed);
        }

        private static void Write(BinaryWriter writer, VehiclePose? pose)
        {
            writer.Write(pose.HasValue);
            if (!(pose is VehiclePose vehicle)) return;
            foreach (float value in new[] { vehicle.X, vehicle.Y, vehicle.Z, vehicle.Yaw, vehicle.Steering }) writer.Write(value);
            writer.Write(vehicle.IsDriven);
            writer.Write(vehicle.IsTrunkOpen);
        }

        internal static PlayerPose Read(BinaryReader reader)
        {
            float Number()
            {
                float value = reader.ReadSingle();
                return Math.Abs(value) < 10000f ? value : throw new InvalidDataException("Position invalide."); // écarte aussi NaN
            }
            Region Place()
            {
                byte value = reader.ReadByte();
                return value < RegionCatalog.All.Count ? (Region)value : throw new InvalidDataException("Région inconnue.");
            }
            VehiclePose? Car() => reader.ReadBoolean() ? new VehiclePose(Number(), Number(), Number(), Number(), Number(), reader.ReadBoolean(), reader.ReadBoolean()) : (VehiclePose?)null;
            return new PlayerPose(Number(), Number(), Number(), Number(), Number(), Place(), Car(), Car());
        }
    }

    /// <summary>Messages échangés entre l'hôte et ses invités.</summary>
    internal static class Protocol
    {
        public const int MaxName = 20, MaxChat = 160, MaxKey = 64, MaxGuestMessage = 8192, MaxHello = 256 * 1024;

        public enum FromGuest : byte { Hello, Command, Pose, Chat }
        public enum FromHost : byte { Welcome, Farewell, Entries, Rejected, Pose, Chat, Check }

        public static byte[] Message(byte kind, Action<BinaryWriter> write)
        {
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(kind);
                write(writer);
            }
            return stream.ToArray();
        }

        public static string ReadText(BinaryReader reader, int max)
        {
            string text = ReadText(reader);
            return text.Length <= max ? text : throw new InvalidDataException("Texte trop long.");
        }

        /// <summary>
        /// Remplace BinaryReader.ReadString, qui réserve la mémoire annoncée avant de vérifier que le texte est là :
        /// quelques octets trafiqués suffiraient à prendre plusieurs Go.
        /// </summary>
        public static string ReadText(BinaryReader reader)
        {
            int length = 0;
            for (int shift = 0; ; shift += 7)
            {
                if (shift > 28) throw new InvalidDataException("Longueur de texte invalide.");
                byte part = reader.ReadByte();
                length |= (part & 0x7F) << shift;
                if ((part & 0x80) == 0) break;
            }
            if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position) throw new InvalidDataException("Texte incomplet.");
            return Encoding.UTF8.GetString(reader.ReadBytes(length));
        }

        /// <summary>Retire ce qui pourrait dérégler l'affichage : balises, retours à la ligne, caractères invisibles.</summary>
        public static string Clean(string text, int max)
        {
            var clean = new StringBuilder();
            foreach (char letter in text ?? "")
                if (!char.IsControl(letter) && char.GetUnicodeCategory(letter) != System.Globalization.UnicodeCategory.Format && letter != '<' && letter != '>') clean.Append(letter);
            string result = clean.ToString().Trim();
            return result.Length > max ? result.Substring(0, max).Trim() : result;
        }
    }
}
