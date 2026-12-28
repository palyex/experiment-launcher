using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Apparence de l'IA.</summary>
    public sealed class AiLookTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        [Test]
        public void L_IA_garde_son_visage_dans_la_sauvegarde_et_sur_le_reseau()
        {
            var session = new GameSession(false);
            PlayerProfile alice = session.AddPlayer(Alice, Money.Zero, new DeviceDefinition[0]);
            var look = new AiLook(AiShape.Drop, AiEyes.Star, AiTint.Red, AiAura.Orbit, AiMood.Joker);
            Assert.AreEqual(RejectionReason.UnknownModel, session.Execute(Alice, new DressModelCommand(look)).Reason);
            session.Execute(Alice, new CreateModelCommand("Nova", AiKind.Text));
            Assert.AreEqual(default(AiLook), alice.Lab.Model.Look);
            Assert.IsTrue(session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(new DressModelCommand(look)))).IsAccepted);
            Assert.IsFalse(session.Execute(Alice, new DressModelCommand(look.With((AiTint)99))).IsAccepted);

            PlayerSave save = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(alice.CreateSave()));
            Assert.AreEqual(look, new GameSession(false).AddPlayer(Alice, Money.Zero, new DeviceDefinition[0], save).Lab.Model.Look);
            save.lab.model.look = new[] { 1, 2, 99, 0, 0 };
            Assert.AreEqual(default(AiLook), new GameSession(false).AddPlayer(Alice, Money.Zero, new DeviceDefinition[0], save).Lab.Model.Look);
        }
    }
}
