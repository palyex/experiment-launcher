using System;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>Epic limite la taille d'un envoi : les grands messages voyagent en morceaux.</summary>
    public class MessagePartsTests
    {
        [TestCase(1, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(5000, 51)]
        public void Un_message_decoupe_revient_identique(int size, int parts)
        {
            byte[] message = Enumerable.Range(0, size).Select(i => (byte)(i * 7)).ToArray();
            byte[][] sent = MessageParts.Split(message, 100).ToArray();
            Assert.AreEqual(parts, sent.Length);
            Assert.IsTrue(sent.All(part => part.Length <= 100));
            var joiner = new MessageJoiner(6000);
            byte[] whole = null;
            for (int i = 0; i < sent.Length; i++)
            {
                Assert.IsNull(whole);
                joiner.Add(sent[i], sent[i].Length, out whole);
            }
            CollectionAssert.AreEqual(message, whole);
        }

        [Test]
        public void Un_message_trop_grand_est_refuse()
        {
            var joiner = new MessageJoiner(150);
            bool isFine = true;
            foreach (byte[] part in MessageParts.Split(new byte[500], 100)) isFine &= joiner.Add(part, part.Length, out _);
            Assert.IsFalse(isFine);
        }
    }
}
