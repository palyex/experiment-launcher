using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Écran des watercoolings : réglage, refus et sauvegarde.</summary>
    public class CoolerScreenTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) }, new SpaceLayout(12, 10, new SocketDefinition[0]))).ToArray();

        private GameSession _session;
        private PlayerProfile _alice;

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        private static PlayerSave With(string cooler)
        {
            var save = new PlayerSave { hardware = new HardwareSave { format = 2 } };
            save.hardware.computers.Add(new ComputerSave());
            // Un refroidisseur de mini PC ne tient que dans un mini PC.
            IEnumerable<string> parts = (cooler.StartsWith("mini-") ? ProductKit.Minis[0] : ProductKit.All[0]).ProductIds.Where(id => ProductCatalog.TryGet(id, out ProductDefinition product) && product.Category != ComponentCategory.Cooler);
            foreach (string part in parts.Append(cooler)) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed });
            return save;
        }

        private IReadOnlyComputer Pc => _alice.Hardware.Computers[0];
        private RejectionReason Set(ScreenFace face, ScreenTint tint) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(new SetScreenCommand(Pc.Id, face, tint)))).Reason;

        [Test]
        public void Tous_les_watercoolings_ont_un_ecran_reglable_et_sauvegarde()
        {
            string[] coolers = ProductCatalog.All.Where(product => product.HasScreen).Select(product => product.Id).ToArray();
            Assert.AreEqual(ProductCatalog.All.Count(product => product.Id.StartsWith("watercooling") || product.Id == "mini-froid-eau"), coolers.Length);
            foreach (string cooler in coolers)
            {
                Start(With(cooler));
                Assert.AreEqual(ScreenFace.Temperature, Pc.ScreenFace);
                Assert.AreEqual(RejectionReason.None, Set(ScreenFace.Eyes, ScreenTint.Violet), cooler);
                Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));
                Assert.AreEqual(ScreenFace.Eyes, Pc.ScreenFace);
                Assert.AreEqual(ScreenTint.Violet, Pc.ScreenTint);
            }
        }

        [Test]
        public void Un_ventirad_na_pas_decran()
        {
            Start(With("refroidisseur-m"));
            Assert.AreEqual(RejectionReason.MissingCooler, Set(ScreenFace.Clock, ScreenTint.Red));
            Assert.AreEqual(ScreenFace.Temperature, Pc.ScreenFace);
        }

        [Test]
        public void Une_sauvegarde_modifiee_ne_casse_rien()
        {
            PlayerSave save = With("watercooling-240");
            save.hardware.computers[0].screen = 99;
            save.hardware.computers[0].screenTint = -4;
            Start(save);
            Assert.AreEqual(ScreenFace.Temperature, Pc.ScreenFace);
            Assert.AreEqual(ScreenTint.Ice, Pc.ScreenTint);
        }
    }
}
