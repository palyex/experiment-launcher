using System;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Animaux de compagnie : adoption, compagnon du moment et sauvegarde.</summary>
    public class PetTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(new PlayerSave { moneyCents = 100000 });

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Array.Empty<DeviceDefinition>(), save);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;

        [Test]
        public void Le_catalogue_a_plus_de_vingt_animaux_differents()
        {
            Assert.Greater(PetCatalog.All.Count, 20);
            Assert.AreEqual(PetCatalog.All.Count, PetCatalog.All.Select(pet => pet.Id).Distinct().Count());
            Assert.IsTrue(PetCatalog.All.Any(pet => pet.RequiredLevel == 1 && pet.Price <= Money.FromEuros(100)), "Un premier animal dès le début.");
        }

        [Test]
        public void On_adopte_une_fois_puis_on_change_de_compagnon_gratuitement()
        {
            int changes = 0;
            _session.LookChanged += change => changes += change.Part == LookPart.Pet ? 1 : 0;
            Assert.AreEqual(RejectionReason.None, Do(new CallPetCommand("poussin")));
            Assert.AreEqual(RejectionReason.None, Do(new CallPetCommand("lapin")));
            Assert.AreEqual(RejectionReason.None, Do(new CallPetCommand("poussin")));
            Assert.AreEqual(Money.FromEuros(1000 - 90 - 180), _alice.Wallet.Balance);
            Assert.AreEqual("poussin", _alice.Pets.Current.Id);
            Assert.AreEqual(RejectionReason.None, Do(new CallPetCommand("")));
            Assert.IsNull(_alice.Pets.Current);
            Assert.AreEqual(2, _alice.Pets.Owned.Count);
            Assert.AreEqual(4, changes);
        }

        [Test]
        public void On_n_adopte_ni_trop_tot_ni_a_credit()
        {
            Assert.AreEqual(RejectionReason.LevelTooLow, Do(new CallPetCommand("dragon")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new CallPetCommand("dinosaure")));
            Start(new PlayerSave { moneyCents = 5000 });
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new CallPetCommand("lapin")));
            Assert.IsNull(_alice.Pets.Current);
            Assert.AreEqual(Money.FromEuros(50), _alice.Wallet.Balance);
        }

        [Test]
        public void Ils_reviennent_avec_la_sauvegarde()
        {
            Do(new CallPetCommand("hamster"));
            Do(new CallPetCommand("lapin"));
            string json = JsonUtility.ToJson(_session.CreateSave(Alice));
            Assert.IsTrue(SafeJson.IsSafe(json));
            Start(JsonUtility.FromJson<PlayerSave>(json));
            Assert.AreEqual("lapin", _alice.Pets.Current.Id);
            Assert.AreEqual(2, _alice.Pets.Owned.Count);

            Start(new PlayerSave { pets = null });
            Assert.IsEmpty(_alice.Pets.Owned);
            Start(new PlayerSave { pets = new PetsSave { owned = { "dinosaure", "lapin", "lapin" }, current = "dragon" } });
            Assert.AreEqual(1, _alice.Pets.Owned.Count);
            Assert.IsNull(_alice.Pets.Current, "Jamais adopté.");
        }
    }
}
