using System;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Véhicules et vêtements : achats, améliorations et sauvegarde.</summary>
    public class LookTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(new PlayerSave { moneyCents = 2000000, experience = 60L * 20 * 19 });

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Array.Empty<DeviceDefinition>(), save);
        }

        /// <summary>Passe par le format réseau, comme en ligne.</summary>
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;

        [Test]
        public void Un_vehicule_achete_arrive_sur_le_parking_et_s_ameliore()
        {
            Assert.AreEqual(RejectionReason.UnknownVehicle, Do(new CallVehicleCommand("voiture")));
            Assert.AreEqual(RejectionReason.None, Do(new BuyVehicleCommand("voiture")));
            Assert.AreEqual(Money.FromEuros(17200), _alice.Wallet.Balance);
            Assert.AreEqual("voiture", _alice.Garage.Out.Definition.Id);
            Assert.AreEqual(1, _alice.Garage.Calls);
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new BuyVehicleCommand("voiture")));

            float speed = _alice.Garage.Out.TopSpeed;
            for (int i = 0; i < VehicleCatalog.MaxUpgrade; i++) Assert.AreEqual(RejectionReason.None, Do(new UpgradeVehicleCommand("voiture", VehiclePart.Engine)));
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new UpgradeVehicleCommand("voiture", VehiclePart.Engine)));
            Assert.Greater(_alice.Garage.Out.TopSpeed, speed * 1.3f);
            Assert.AreEqual(Money.FromEuros(17200 - 700 - 1260 - 2240), _alice.Wallet.Balance);

            Assert.AreEqual(RejectionReason.None, Do(new BuyVehicleCommand("quad")));
            Assert.AreEqual("quad", _alice.Garage.Out.Definition.Id, "Un seul véhicule sorti à la fois.");
            Assert.AreEqual(RejectionReason.None, Do(new StoreVehicleCommand()));
            Assert.IsNull(_alice.Garage.Out);
            Assert.AreEqual(RejectionReason.UnknownVehicle, Do(new StoreVehicleCommand()));
        }

        [Test]
        public void Une_peinture_se_paie_une_fois_par_vehicule()
        {
            Do(new BuyVehicleCommand("voiture"));
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.None, Do(new CustomizeVehicleCommand("voiture", "peinture-rouge")));
            Assert.AreEqual(RejectionReason.None, Do(new CustomizeVehicleCommand("voiture", "peinture-bleue")));
            Assert.AreEqual(RejectionReason.None, Do(new CustomizeVehicleCommand("voiture", "peinture-rouge")));
            Assert.AreEqual(before - Money.FromEuros(120), _alice.Wallet.Balance, "Celle d'origine est offerte, le rouge n'est payé qu'une fois.");
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new CustomizeVehicleCommand("voiture", "peinture-magique")));
            Assert.AreEqual(RejectionReason.UnknownVehicle, Do(new CustomizeVehicleCommand("quad", "peinture-rouge")));
        }

        [Test]
        public void On_s_habille_et_on_retrouve_son_armoire()
        {
            Assert.AreEqual("peau-jaune", _alice.Avatar.Current(AvatarSlot.Skin).Id);
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.None, Do(new WearCommand("peau-bleue")));
            Assert.AreEqual(before, _alice.Wallet.Balance, "Les couleurs de peau sont gratuites.");
            Assert.AreEqual(RejectionReason.None, Do(new WearCommand("tete-casquette")));
            Assert.AreEqual(RejectionReason.None, Do(new WearCommand("tete-aucun")));
            Assert.AreEqual(RejectionReason.None, Do(new WearCommand("tete-casquette")));
            Assert.AreEqual(before - Money.FromEuros(55), _alice.Wallet.Balance);
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new WearCommand("tete-couronne")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new WearCommand("tete-inconnue")));
        }

        [Test]
        public void Tout_revient_avec_la_sauvegarde()
        {
            Do(new BuyVehicleCommand("camion"));
            Do(new UpgradeVehicleCommand("camion", VehiclePart.Tyres));
            Do(new CustomizeVehicleCommand("camion", "neon-bleu"));
            Do(new WearCommand("haut-sweat"));
            string json = JsonUtility.ToJson(_session.CreateSave(Alice));
            Assert.IsTrue(SafeJson.IsSafe(json), "Elle doit pouvoir voyager en ligne.");
            Start(JsonUtility.FromJson<PlayerSave>(json));
            IReadOnlyVehicle camion = _alice.Garage.Out;
            Assert.AreEqual("camion", camion.Definition.Id);
            Assert.AreEqual(1, camion.Level(VehiclePart.Tyres));
            Assert.AreEqual("neon-bleu", camion.Current(VehicleSlot.Glow).Id);
            Assert.AreEqual("haut-sweat", _alice.Avatar.Current(AvatarSlot.Top).Id);
        }

        [Test]
        public void Une_sauvegarde_trafiquee_ou_ancienne_ne_derange_pas()
        {
            Start(new PlayerSave { garage = null, avatar = null });
            Assert.IsEmpty(_alice.Garage.Vehicles);
            var garage = new GarageSave { current = "quad" };
            garage.vehicles.Add(new VehicleSave { id = "fusee" });
            garage.vehicles.Add(new VehicleSave { id = "quad", engine = 99, tyres = -4, current = { "neon-bleu" } });
            garage.vehicles.Add(new VehicleSave { id = "quad" });
            Start(new PlayerSave { garage = garage, avatar = new AvatarSave { current = { "tete-couronne" } } });
            IReadOnlyVehicle quad = _alice.Garage.Vehicles.Single();
            Assert.AreEqual(VehicleCatalog.MaxUpgrade, quad.Level(VehiclePart.Engine));
            Assert.AreEqual(0, quad.Level(VehiclePart.Tyres));
            Assert.AreEqual(VehicleCatalog.NoGlow, quad.Current(VehicleSlot.Glow).Id, "Jamais acheté.");
            Assert.AreEqual("tete-aucun", _alice.Avatar.Current(AvatarSlot.Hat).Id);
        }
    }
}
