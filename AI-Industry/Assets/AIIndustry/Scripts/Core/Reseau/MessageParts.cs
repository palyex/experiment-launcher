using System;
using System.Collections.Generic;
using System.IO;

namespace AIIndustry.Core
{
    /// <summary>Découpe un message pour les réseaux qui ne transportent que de petits paquets. Le premier octet de chaque morceau dit s'il est le dernier.</summary>
    public static class MessageParts
    {
        internal const byte Middle = 0, Last = 1;

        public static IEnumerable<byte[]> Split(byte[] message, int maxPart)
        {
            int start = 0;
            do
            {
                int length = Math.Min(maxPart - 1, message.Length - start);
                var part = new byte[length + 1];
                part[0] = start + length >= message.Length ? Last : Middle;
                Buffer.BlockCopy(message, start, part, 1, length);
                start += length;
                yield return part;
            } while (start < message.Length);
        }
    }

    /// <summary>Recolle les morceaux, reçus dans l'ordre.</summary>
    public sealed class MessageJoiner
    {
        private readonly int _maxMessage;
        private readonly MemoryStream _parts = new MemoryStream();

        public MessageJoiner(int maxMessage) => _maxMessage = maxMessage;

        /// <param name="message">Le message entier si ce morceau le termine, sinon null.</param>
        /// <returns>Faux si le correspondant ne respecte pas les règles.</returns>
        public bool Add(byte[] part, int size, out byte[] message)
        {
            message = null;
            if (size < 1 || part[0] > MessageParts.Last || _parts.Length + size - 1 > _maxMessage) return false;
            _parts.Write(part, 1, size - 1);
            if (part[0] != MessageParts.Last) return true;
            message = _parts.ToArray();
            _parts.SetLength(0);
            return true;
        }
    }
}
