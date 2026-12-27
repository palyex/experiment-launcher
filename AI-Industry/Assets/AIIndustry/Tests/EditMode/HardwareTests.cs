using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    public class HardwareTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly PlayerId Bob = new PlayerId(2);
        private static readonly string[] Starter = { "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256" };

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(5000);

        /// <summary>Par défaut le niveau est assez haut pour ne pas gêner les tests de montage.</summary>
        private void Start(long euros, PlayerSave save = null, int level = 13)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(euros), new DeviceDefinition[0], save ?? new PlayerSave { moneyCents = euros * 100, experience = 60L * level * (level - 1) });
            _session.AddPlayer(Bob, Money.FromEuros(500), new DeviceDefinition[0]);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);

        /// <summary>Achète des produits, attend la livraison et range le contenu des cartons.</summary>
        private void Buy(params string[] products)
        {
            Ok(new OrderCommand(products));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new UnpackCarriedCommand());
        }

        private RejectionReason TryInstall(string product)
        {
            if (Stored(product) == null) Buy(product);
            return Do(new InstallItemCommand(Stored(product).Id));
        }

        private IReadOnlyHardwareItem Stored(string product) => _alice.Hardware.Items.FirstOrDefault(item => item.Place == ItemPlace.Stored && item.Product.Id == product);

        private void Build(params string[] products)
        {
            Buy(products);
            Mount(products);
        }

        private void Mount(params string[] products)
        {
            foreach (string product in products) Assert.AreEqual(RejectionReason.None, TryInstall(product), product);
            while (_alice.Hardware.Computer.NextCable != null) Ok(new ConnectCableCommand());
        }

        [Test]
        public void Un_premier_PC_complet_coute_100_euros_et_demarre()
        {
            Start(500, null, 1);
            ProductKit kit = ProductKit.All[0];
            Assert.AreEqual(Money.FromEuros(100), kit.Price);
            Build(kit.ProductIds.ToArray());
            Ok(new ToggleComputerCommand());
            Assert.IsTrue(_alice.Hardware.HasBuiltComputer);
            Assert.AreEqual(Money.FromEuros(400), _alice.Wallet.Balance);

            Buy("graphique-2");
            Assert.AreEqual(RejectionReason.ComputerRunning, TryInstall("graphique-2"), "On ne monte rien dans une machine allumée.");
            Ok(new ToggleComputerCommand());
            Assert.AreEqual(RejectionReason.None, TryInstall("graphique-2"));
            Assert.AreEqual(RejectionReason.CableMissing, Do(new ToggleComputerCommand()));
            Ok(new ConnectCableCommand());
            Ok(new ToggleComputerCommand());
        }

        [Test]
        public void Chaque_kit_de_la_boutique_se_monte_et_demarre()
        {
            foreach (ProductKit kit in ProductKit.All)
            {
                Start(20000);
                Assert.AreEqual(kit.ProductIds.Count, kit.Products.Count(), $"{kit.Name} : un produit n'existe pas.");
                Assert.LessOrEqual(kit.ProductIds.Count, PlayerHardware.ParcelSlots);
                Build(kit.ProductIds.ToArray());
                CollectionAssert.IsEmpty(_alice.Hardware.Computer.FindFaults(), kit.Name);
                Ok(new ToggleComputerCommand());
            }
        }

        [Test]
        public void Un_achat_est_debite_puis_livre_apres_le_delai()
        {
            Ok(new OrderCommand("stockage-256"));
            Assert.AreEqual(Money.FromEuros(4971), _alice.Wallet.Balance);
            _session.Advance(PlayerHardware.DeliverySeconds - 0.1);
            Assert.AreEqual(ItemPlace.InTransit, _alice.Hardware.Items[0].Place);
            _session.Advance(0.2);
            Assert.AreEqual(ItemPlace.Parcel, _alice.Hardware.Items[0].Place);
        }

        [Test]
        public void Un_panier_passe_en_entier_ou_pas_du_tout()
        {
            Start(40);
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new OrderCommand("stockage-256", "stockage-256")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new OrderCommand("stockage-256", "gratuit")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new OrderCommand((string)null)));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new OrderCommand()));
            Assert.AreEqual(0, _alice.Hardware.Items.Count);
            Assert.AreEqual(Money.FromEuros(40), _alice.Wallet.Balance);
        }

        [Test]
        public void Le_niveau_et_le_local_verrouillent_le_materiel()
        {
            Start(20000, null, 1);
            Assert.AreEqual(RejectionReason.LevelTooLow, Do(new OrderCommand("graphique-6")));
            Assert.AreEqual(RejectionReason.LevelTooLow, Do(new OrderCommand("stockage-256", "graphique-6")), "Un article verrouillé bloque tout le panier.");
            Start(20000);
            Ok(new OrderCommand("graphique-6"));
            Assert.AreEqual(RejectionReason.PremisesMissing, Do(new OrderCommand("graphique-pro-96")));
        }

        [Test]
        public void Les_cartons_ont_chacun_leur_place_et_leur_nombre_est_limite()
        {
            for (int i = 0; i < PlayerHardware.ParcelSlots; i++) Ok(new OrderCommand("refroidisseur-s"));
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.TooManyParcels, Do(new OrderCommand("refroidisseur-s")));
            Assert.AreEqual(before, _alice.Wallet.Balance, "Une commande refusée ne coûte rien.");
            CollectionAssert.AllItemsAreUnique(_alice.Hardware.Items.Select(item => item.ParcelSlot));
        }

        [Test]
        public void On_ramasse_et_on_deballe_tout_dun_coup()
        {
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new PickUpParcelsCommand()));
            Assert.AreEqual(RejectionReason.HandsEmpty, Do(new UnpackCarriedCommand()));
            Ok(new OrderCommand("stockage-256", "memoire-ddr4-8", "processeur-4"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new InstallItemCommand(_alice.Hardware.Items[0].Id)), "Une pièce encore dans son carton ne se monte pas.");
            Ok(new PickUpParcelsCommand());
            Assert.AreEqual(3, _alice.Hardware.CarriedCount);
            Ok(new UnpackCarriedCommand());
            Assert.AreEqual(3, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Stored));
        }

        [Test]
        public void Une_armoire_pleine_laisse_le_reste_dans_les_bras()
        {
            while (_alice.Hardware.Items.Count < PlayerHardware.StorageSlots - 4) Buy(Enumerable.Repeat("refroidisseur-xs", PlayerHardware.ParcelSlots).ToArray());
            Ok(new OrderCommand(Enumerable.Repeat("refroidisseur-xs", PlayerHardware.ParcelSlots).ToArray()));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new UnpackCarriedCommand());
            Assert.AreEqual(PlayerHardware.StorageSlots, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Stored));
            Assert.AreEqual(5, _alice.Hardware.CarriedCount);
            Assert.AreEqual(RejectionReason.StorageFull, Do(new UnpackCarriedCommand()));
        }

        [Test]
        public void Renvoyer_un_objet_rembourse_une_seule_fois()
        {
            Ok(new OrderCommand("graphique-24"));
            int id = _alice.Hardware.Items[0].Id;
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ReturnProductCommand(id)), "Il faut d'abord le déballer.");
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new UnpackCarriedCommand());
            Ok(new ReturnProductCommand(id));
            Assert.AreEqual(Money.FromEuros(5000), _alice.Wallet.Balance);
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ReturnProductCommand(id)));
            Assert.AreEqual(Money.FromEuros(5000), _alice.Wallet.Balance);
        }

        [Test]
        public void Un_joueur_ne_touche_pas_au_materiel_dun_autre()
        {
            Buy("boitier-compact");
            int id = _alice.Hardware.Items[0].Id;
            Assert.AreEqual(RejectionReason.UnknownItem, _session.Execute(Bob, new InstallItemCommand(id)).Reason);
            Assert.AreEqual(RejectionReason.UnknownItem, _session.Execute(Bob, new ReturnProductCommand(id)).Reason);
        }

        [Test]
        public void Les_incompatibilites_sont_refusees_au_montage()
        {
            Assert.AreEqual(RejectionReason.MissingCase, TryInstall("carte-mere-a4"));
            Mount("boitier-compact");
            Assert.AreEqual(RejectionReason.MotherboardTooLarge, TryInstall("carte-mere-b5"));
            Assert.AreEqual(RejectionReason.MissingMotherboard, TryInstall("processeur-4"));
            Mount("carte-mere-a4");
            Assert.AreEqual(RejectionReason.WrongSocket, TryInstall("processeur-12"));
            Assert.AreEqual(RejectionReason.WrongMemory, TryInstall("memoire-ddr5-32"));
            Assert.AreEqual(RejectionReason.MissingProcessor, TryInstall("refroidisseur-s"));
            Assert.AreEqual(RejectionReason.CardTooLong, TryInstall("graphique-24"));
            Assert.AreEqual(RejectionReason.SlotTaken, TryInstall("boitier-standard"));
        }

        [Test]
        public void La_machine_explique_pourquoi_elle_refuse_de_demarrer()
        {
            Assert.AreEqual(RejectionReason.MissingCase, Do(new ToggleComputerCommand()));
            var expected = new Dictionary<string, RejectionReason>
            {
                ["boitier-standard"] = RejectionReason.MissingMotherboard, ["carte-mere-b5"] = RejectionReason.MissingProcessor,
                ["processeur-12"] = RejectionReason.MissingCooler, ["refroidisseur-s"] = RejectionReason.MissingMemory,
                ["memoire-ddr5-32"] = RejectionReason.MissingStorage, ["stockage-1000"] = RejectionReason.MissingPowerSupply,
                ["alimentation-400"] = RejectionReason.NoDisplay
            };
            foreach (KeyValuePair<string, RejectionReason> step in expected)
            {
                Assert.AreEqual(RejectionReason.None, TryInstall(step.Key));
                Assert.AreEqual(step.Value, Do(new ToggleComputerCommand()), step.Key);
            }
            Build("graphique-24");
            CollectionAssert.AreEqual(new[] { RejectionReason.CoolerTooWeak, RejectionReason.PowerSupplyTooWeak }, _alice.Hardware.Computer.FindFaults());
        }

        [Test]
        public void On_demonte_dans_lordre_et_les_cables_suivent()
        {
            Build(Starter);
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(ComponentCategory.Case)));
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(ComponentCategory.Motherboard)));
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(ComponentCategory.Processor)));
            Ok(new RemoveComponentCommand(ComponentCategory.PowerSupply));
            Assert.IsFalse(_alice.Hardware.Computer.IsConnected(CableKind.Motherboard));
            Assert.AreEqual(ItemPlace.Stored, _alice.Hardware.Items.Single(item => item.Product.Category == ComponentCategory.PowerSupply).Place);
            Assert.AreEqual(RejectionReason.None, TryInstall("alimentation-400"));
            Assert.AreEqual(RejectionReason.CableMissing, Do(new ToggleComputerCommand()));
        }

        [Test]
        public void La_sauvegarde_redonne_exactement_la_meme_partie()
        {
            Build(Starter);
            Ok(new ToggleComputerCommand());
            Buy("graphique-4");
            Ok(new OrderCommand("stockage-1000"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new OrderCommand("memoire-ddr4-16"));
            _session.Advance(3);
            PlayerSave save = _alice.CreateSave();
            Money balance = _alice.Wallet.Balance;

            Start(500, save, 1);
            Assert.AreEqual(balance, _alice.Wallet.Balance);
            Assert.IsTrue(_alice.Hardware.Computer.IsRunning);
            Assert.IsTrue(_alice.Hardware.HasBuiltComputer);
            Assert.AreEqual("stockage-1000", _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Carried).Product.Id);
            Assert.AreEqual("graphique-4", _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Stored).Product.Id);
            Assert.AreEqual(PlayerHardware.DeliverySeconds - 3, _alice.Hardware.Items.Single(item => item.Place == ItemPlace.InTransit).SecondsLeft, 0.001);
        }

        [Test]
        public void Une_sauvegarde_trafiquee_ne_cree_pas_de_montage_impossible()
        {
            var save = new PlayerSave { moneyCents = -5, hardware = new HardwareSave { cables = 99, running = true } };
            foreach (string id in new[] { "processeur-12", "carte-mere-a4", "boitier-compact", "carte-mere-a4", "inconnu", null })
                save.hardware.items.Add(new ItemSave { product = id, place = (int)ItemPlace.Installed });
            save.hardware.items.Add(null);
            save.hardware.items.Add(new ItemSave { product = "stockage-256", place = 42 });
            for (int i = 0; i < 2; i++) save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Carried });
            for (int i = 0; i < 12; i++) save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Parcel, slot = 3 });

            Start(500, save);
            Assert.AreEqual(Money.Zero, _alice.Wallet.Balance);
            Assert.IsFalse(_alice.Hardware.Computer.IsRunning);
            Assert.IsNull(_alice.Hardware.Computer.Installed(ComponentCategory.Processor));
            Assert.LessOrEqual(_alice.Hardware.CarriedCount, PlayerHardware.ParcelSlots);
            CollectionAssert.AllItemsAreUnique(_alice.Hardware.Items.Where(item => item.Place == ItemPlace.Parcel).Select(item => item.ParcelSlot));
        }

        [Test]
        public void Le_catalogue_permet_de_monter_chaque_produit()
        {
            CollectionAssert.AllItemsAreUnique(ProductCatalog.All.Select(product => product.Id));
            foreach (ComponentCategory category in System.Enum.GetValues(typeof(ComponentCategory)))
                Assert.IsTrue(ProductCatalog.All.Any(product => product.Category == category), category.ToString());
            Build("boitier-standard", "alimentation-1000", "carte-mere-b5", "processeur-12", "refroidisseur-l", "memoire-ddr5-32", "stockage-1000", "graphique-24");
            Ok(new ToggleComputerCommand());
        }
    }
}
