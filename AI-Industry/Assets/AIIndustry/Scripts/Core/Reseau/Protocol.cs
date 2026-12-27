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

    /// <summary>Où se tient un joueur et où il regarde. Purement visuel : aucune règle n'en dépend.</summary>
    public readonly struct PlayerPose
    {
        public PlayerPose(PlayerId street, float x, float y, float z, float yaw, float pitch)
        {
            Street = street;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Pitch = pitch;
        }

        /// <summary>Joueur chez qui il se trouve.</summary>
        public PlayerId Street { get; }
        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float Yaw { get; }
        public float Pitch { get; }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Street.Value);
            foreach (float value in new[] { X, Y, Z, Yaw, Pitch }) writer.Write(value);
        }

        internal static PlayerPose Read(BinaryReader reader)
        {
            float Number()
            {
                float value = reader.ReadSingle();
                return Math.Abs(value) < 10000f ? value : throw new InvalidDataException("Position invalide."); // écarte aussi NaN
            }
            return new PlayerPose(new PlayerId(reader.ReadUInt64()), Number(), Number(), Number(), Number(), Number());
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
