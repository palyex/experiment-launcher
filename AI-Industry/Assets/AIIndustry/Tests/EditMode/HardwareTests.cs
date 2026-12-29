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
        private static readonly string[] Cords = { "cordon-3", "reseau-5" };
        private static readonly Placement Corner = new Placement(1, 0, 1, 30), Far = new Placement(-2, 0, -1.8, 0);
        private static readonly SpaceLayout Room = new SpaceLayout(4.4, 3.8, new[]
        {
            new SocketDefinition("mur", SocketKind.Power, 2.2, 0.3, 1), new SocketDefinition("mur-2", SocketKind.Power, 0, 0.3, 1.9), new SocketDefinition("box", SocketKind.Network, 1.8, 0.8, 0.4)
        });

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(5000);

        /// <summary>Par défaut le niveau est assez haut pour ne pas gêner les tests de montage.</summary>
        private void Start(long euros, PlayerSave save = null, int level = 13, Premises premises = Premises.Bedroom)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(euros), new[] { new PremisesSite(premises, new DeviceDefinition[0], Room) }, save ?? new PlayerSave { moneyCents = euros * 100, experience = 60L * level * (level - 1), premises = (int)premises });
            _session.AddPlayer(Bob, Money.FromEuros(500), new DeviceDefinition[0]);
        }

        /// <summary>Le PC en cours de montage, ou un montage vide s'il n'y en a pas.</summary>
        private IReadOnlyComputerBuild Pc => _alice.Hardware.Current?.Build ?? new ComputerBuild();
        private int PcId => _alice.Hardware.Current?.Id ?? 0;
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);

        /// <summary>Achète des produits, les fait livrer, les déballe, jette les cartons et range tout dans l'armoire.</summary>
        private void Buy(params string[] products)
        {
            Ok(new OrderCommand(products));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Unpack();
        }

        private void Unpack()
        {
            while (_alice.Hardware.CarriedCount > 0) Ok(new PlaceHeldCommand(Corner));
            foreach (IReadOnlyHardwareItem item in _alice.Hardware.Items.Where(item => item.Place == ItemPlace.Boxed).ToArray())
            {
                Ok(new OpenBoxCommand(item.Id));
                Ok(new StoreHeldCommand());
            }
            foreach (IReadOnlyEmptyBox box in _alice.Hardware.EmptyBoxes.ToArray()) Ok(new TakeEmptyBoxCommand(box.Id));
            Ok(new ThrowBoxesCommand());
        }

        /// <summary>Prend la pièce et la monte. Refusée, elle retourne dans l'armoire.</summary>
        private RejectionReason TryInstall(string product)
        {
            if (Stored(product) == null) Buy(product);
            Ok(new TakeItemCommand(Stored(product).Id));
            bool isCase = _alice.Hardware.Held.Product.Category == ComponentCategory.Case && Pc.Installed(ComponentCategory.Case) == null;
            RejectionReason reason = Do(isCase ? new PlaceHeldCommand(Corner) : (IGameCommand)new InstallHeldCommand(PcId));
            if (reason != RejectionReason.None) Ok(new StoreHeldCommand());
            else if (_alice.Hardware.Hands == HandsContent.CableEnd)
            {
                // Un câble se fixe au PC, puis son autre bout va à la prise la plus proche.
                reason = Do(new PlugEndCommand());
                if (reason == RejectionReason.None) return reason;
                Ok(new DropCableEndCommand());
                Ok(new RemoveComponentCommand(PcId, _alice.Hardware.Computers.Last().Build.NextPlug.Value));
                Ok(new StoreHeldCommand());
            }
            return reason;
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
            while (Pc.NextCable != null) Ok(new ConnectCableCommand(PcId));
        }

        [Test]
        public void Un_premier_PC_complet_coute_100_euros_et_demarre()
        {
            Start(500, null, 1);
            ProductKit kit = ProductKit.All[0];
            Assert.AreEqual(Money.FromEuros(100), kit.Price);
            Build(kit.ProductIds.ToArray());
            Assert.AreEqual(RejectionReason.MissingPowerCord, Do(new ToggleComputerCommand(PcId)), "Sans câble d'alimentation, rien ne s'allume.");
            Build("cordon-3");
            Assert.AreEqual(RejectionReason.MissingNetworkCable, Do(new ToggleComputerCommand(PcId)));
            Build("reseau-5");
            Ok(new ToggleComputerCommand(PcId));
            Assert.IsTrue(_alice.Hardware.HasBuiltComputer);
            Assert.AreEqual(Money.FromEuros(380), _alice.Wallet.Balance);

            Buy("graphique-2");
            Assert.AreEqual(RejectionReason.ComputerRunning, TryInstall("graphique-2"), "On ne monte rien dans une machine allumée.");
            Ok(new ToggleComputerCommand(PcId));
            Assert.AreEqual(RejectionReason.None, TryInstall("graphique-2"));
            Assert.AreEqual(RejectionReason.CableMissing, Do(new ToggleComputerCommand(PcId)));
            Ok(new ConnectCableCommand(PcId));
            Ok(new ToggleComputerCommand(PcId));
        }

        [Test]
        public void Chaque_kit_de_la_boutique_se_monte_et_demarre()
        {
            foreach (ProductKit kit in ProductKit.All)
            {
                Start(20000000, null, 20, PremisesCatalog.Equivalent(kit.RequiredPremises, kit.RequiredRegion));
                Assert.AreEqual(kit.ProductIds.Count, kit.Products.Count(), $"{kit.Name} : un produit n'existe pas.");
                Assert.LessOrEqual(kit.ProductIds.Count + Cords.Length, PlayerHardware.ParcelSlots, "Un kit et ses câbles tiennent dans une livraison.");
                Build(kit.ProductIds.Concat(Cords).ToArray());
                CollectionAssert.IsEmpty(Pc.FindFaults(), kit.Name);
                Ok(new ToggleComputerCommand(PcId));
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
        public void On_porte_plusieurs_cartons_puis_on_les_ouvre_un_par_un()
        {
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new PickUpParcelsCommand()));
            Assert.AreEqual(RejectionReason.HandsEmpty, Do(new PlaceHeldCommand(Corner)));
            Ok(new OrderCommand("stockage-256", "memoire-ddr4-8", "processeur-4"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Assert.AreEqual(3, _alice.Hardware.CarriedCount);
            Assert.AreEqual(RejectionReason.HandsEmpty, Do(new InstallHeldCommand(PcId)), "Une pièce encore dans son carton ne se monte pas.");
            Ok(new PlaceHeldCommand(Corner));
            IReadOnlyHardwareItem first = _alice.Hardware.Items[0];
            Assert.AreEqual(ItemPlace.Boxed, first.Place);
            Assert.AreEqual(RejectionReason.HandsFull, Do(new OpenBoxCommand(first.Id)), "On n'ouvre pas un carton les bras chargés.");
            Ok(new PlaceHeldCommand(Corner));
            Ok(new PlaceHeldCommand(Corner));
            Ok(new OpenBoxCommand(first.Id));
            Assert.AreSame(first, _alice.Hardware.Held);
            Assert.AreEqual(RejectionReason.HandsFull, Do(new OpenBoxCommand(_alice.Hardware.Items[1].Id)));
            Ok(new PlaceHeldCommand(Corner));
            Assert.AreEqual(ItemPlace.Loose, first.Place);
            Ok(new TakeItemCommand(first.Id));
            Assert.AreEqual(HandsContent.Part, _alice.Hardware.Hands);
        }

        [Test]
        public void Les_cartons_vides_restent_la_jusqua_la_poubelle()
        {
            Ok(new OrderCommand("stockage-256", "memoire-ddr4-8"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new PlaceHeldCommand(Corner));
            Ok(new PlaceHeldCommand(Corner));
            foreach (IReadOnlyHardwareItem item in _alice.Hardware.Items.ToArray())
            {
                Ok(new OpenBoxCommand(item.Id));
                Ok(new StoreHeldCommand());
            }
            Assert.AreEqual(2, _alice.Hardware.EmptyBoxes.Count);
            Assert.AreEqual(RejectionReason.NothingToThrow, Do(new ThrowBoxesCommand()));
            foreach (IReadOnlyEmptyBox box in _alice.Hardware.EmptyBoxes) Ok(new TakeEmptyBoxCommand(box.Id));
            Assert.AreEqual(RejectionReason.HandsFull, Do(new TakeItemCommand(_alice.Hardware.Items[0].Id)));
            Ok(new ThrowBoxesCommand());
            Assert.AreEqual(0, _alice.Hardware.EmptyBoxes.Count);
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
        }

        [Test]
        public void Rien_ne_se_pose_hors_de_chez_soi()
        {
            Buy("boitier-compact");
            Ok(new TakeItemCommand(Stored("boitier-compact").Id));
            foreach (Placement place in new[] { new Placement(3, 0, 0, 0), new Placement(0, 0, -5, 0), new Placement(0, 2.2, 0, 0), new Placement(double.NaN, 0, 0, 0), new Placement(0, 0, 0, double.PositiveInfinity) })
                Assert.AreEqual(RejectionReason.OutsideSpace, Do(new PlaceHeldCommand(place)));
            Ok(new PlaceHeldCommand(Far));
            Assert.AreEqual(Far.X, _alice.Hardware.Current.Placement.X);
            Assert.IsNotNull(Pc.Installed(ComponentCategory.Case), "Un boîtier posé devient la machine.");
        }

        [Test]
        public void Les_cables_demandent_une_prise_assez_proche()
        {
            Build(Starter);
            Buy("cordon-2", "reseau-2");
            Ok(new LiftComputerCommand(PcId));
            Assert.AreEqual(RejectionReason.HandsFull, Do(new ToggleComputerCommand(PcId)), "On n'allume pas un PC que l'on porte.");
            Ok(new PlaceHeldCommand(Far));
            Assert.AreEqual(RejectionReason.NoSocketInReach, TryInstall("cordon-2"));
            Assert.AreEqual(RejectionReason.NoSocketInReach, TryInstall("reseau-2"));
            Ok(new LiftComputerCommand(PcId));
            Ok(new PlaceHeldCommand(Corner));
            Assert.AreEqual(RejectionReason.None, TryInstall("cordon-2"));
            Assert.AreEqual("mur", Pc.PluggedInto(ComponentCategory.PowerCord), "La prise la plus proche est choisie.");
            Assert.AreEqual(RejectionReason.None, TryInstall("reseau-2"));
            Ok(new ToggleComputerCommand(PcId));
        }

        [Test]
        public void Les_cables_suivent_le_PC_tant_quils_sont_assez_longs()
        {
            Build(Starter.Concat(Cords).ToArray());
            Ok(new ToggleComputerCommand(PcId));
            Ok(new LiftComputerCommand(PcId));
            Assert.IsTrue(Pc.IsRunning, "On peut le déplacer allumé.");
            Assert.AreEqual("mur", Pc.PluggedInto(ComponentCategory.PowerCord));
            Ok(new PlaceHeldCommand(new Placement(0.5, 0, 0.5, 0)));
            Assert.IsTrue(Pc.IsRunning);
            CollectionAssert.IsEmpty(Pc.FindFaults());

            Ok(new LiftComputerCommand(PcId));
            Ok(new PlaceHeldCommand(Far));
            Assert.IsNull(Pc.PluggedInto(ComponentCategory.PowerCord), "Son câble de 3 m ne va pas jusque là.");
            Assert.AreEqual("box", Pc.PluggedInto(ComponentCategory.NetworkCable), "Celui de 5 m, si.");
            Assert.IsFalse(Pc.IsRunning);
            Assert.AreEqual(RejectionReason.CordUnplugged, Do(new ToggleComputerCommand(PcId)));
        }

        [Test]
        public void On_fixe_le_cable_au_PC_puis_on_choisit_sa_prise()
        {
            Build(Starter);
            Buy("cordon-3");
            Ok(new TakeItemCommand(Stored("cordon-3").Id));
            Ok(new InstallHeldCommand(PcId));
            Assert.AreEqual(HandsContent.CableEnd, _alice.Hardware.Hands);
            Assert.AreEqual(RejectionReason.WrongCable, Do(new PlugEndCommand("box")), "Un câble électrique n'entre pas dans la box.");
            Assert.AreEqual(RejectionReason.HandsFull, Do(new LiftComputerCommand(PcId)));
            Ok(new PlugEndCommand("mur-2"));
            Assert.AreEqual("mur-2", Pc.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual(RejectionReason.HandsEmpty, Do(new PlugEndCommand("mur")));
        }

        [Test]
        public void Debrancher_un_PC_allume_larrete_et_on_peut_changer_de_prise()
        {
            Build(Starter.Concat(Cords).ToArray());
            Ok(new ToggleComputerCommand(PcId));
            Ok(new TakeCableEndCommand(PcId, ComponentCategory.PowerCord));
            Assert.IsFalse(Pc.IsRunning);
            Assert.AreEqual(RejectionReason.HandsFull, Do(new TakeCableEndCommand(PcId, ComponentCategory.NetworkCable)));
            Ok(new DropCableEndCommand());
            Ok(new TakeCableEndCommand(PcId));
            Ok(new PlugEndCommand("mur-2"));
            Assert.AreEqual(RejectionReason.NothingToConnect, Do(new TakeCableEndCommand(PcId)));
            Ok(new ToggleComputerCommand(PcId));
        }

        [Test]
        public void Une_armoire_pleine_refuse_la_piece()
        {
            while (_alice.Hardware.Items.Count < PlayerHardware.StorageSlots) Buy(Enumerable.Repeat("refroidisseur-xs", 10).ToArray());
            Ok(new OrderCommand("refroidisseur-xs"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new PlaceHeldCommand(Corner));
            Ok(new OpenBoxCommand(_alice.Hardware.Items.Last().Id));
            Assert.AreEqual(RejectionReason.StorageFull, Do(new StoreHeldCommand()));
            Assert.IsNotNull(_alice.Hardware.Held);
        }

        [Test]
        public void Renvoyer_un_objet_rembourse_une_seule_fois()
        {
            Ok(new OrderCommand("graphique-24"));
            int id = _alice.Hardware.Items[0].Id;
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ReturnProductCommand(id)), "Il faut d'abord le déballer.");
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Unpack();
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
            Assert.AreEqual(RejectionReason.UnknownItem, _session.Execute(Bob, new TakeItemCommand(id)).Reason);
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
            Assert.AreEqual(RejectionReason.MissingCase, Do(new ToggleComputerCommand(PcId)));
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
                Assert.AreEqual(step.Value, Do(new ToggleComputerCommand(PcId)), step.Key);
            }
            Build("graphique-24", "cordon-3", "reseau-5");
            CollectionAssert.AreEqual(new[] { RejectionReason.CoolerTooWeak, RejectionReason.PowerSupplyTooWeak }, Pc.FindFaults());
        }

        [Test]
        public void On_demonte_dans_lordre_et_les_cables_suivent()
        {
            Build(Starter);
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(PcId, ComponentCategory.Case)));
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(PcId, ComponentCategory.Motherboard)));
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(PcId, ComponentCategory.Processor)));
            Ok(new RemoveComponentCommand(PcId, ComponentCategory.PowerSupply));
            Assert.IsFalse(Pc.IsConnected(CableKind.Motherboard));
            Assert.AreEqual(ComponentCategory.PowerSupply, _alice.Hardware.Held.Product.Category, "La pièce démontée passe dans la main.");
            Assert.AreEqual(RejectionReason.HandsFull, Do(new RemoveComponentCommand(PcId, ComponentCategory.Memory)));
            Ok(new StoreHeldCommand());
            Assert.AreEqual(RejectionReason.None, TryInstall("alimentation-400"));
            Assert.AreEqual(RejectionReason.CableMissing, Do(new ToggleComputerCommand(PcId)));
        }

        [Test]
        public void La_sauvegarde_redonne_exactement_la_meme_partie()
        {
            Build(Starter.Concat(Cords).ToArray());
            Ok(new ToggleComputerCommand(PcId));
            Buy("graphique-4");
            Ok(new OrderCommand("memoire-ddr4-8", "memoire-ddr4-8"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new PlaceHeldCommand(Far));
            Ok(new PlaceHeldCommand(Corner));
            Ok(new OpenBoxCommand(_alice.Hardware.Items.Last().Id));
            Ok(new PlaceHeldCommand(Far));
            Ok(new OrderCommand("stockage-1000"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new OrderCommand("memoire-ddr4-16"));
            _session.Advance(3);
            PlayerSave save = _alice.CreateSave();
            Money balance = _alice.Wallet.Balance;

            Start(500, save, 1);
            Assert.AreEqual(balance, _alice.Wallet.Balance);
            Assert.IsTrue(Pc.IsRunning);
            Assert.IsTrue(_alice.Hardware.HasBuiltComputer);
            Assert.AreEqual(Corner.X, _alice.Hardware.Current.Placement.X);
            Assert.AreEqual("mur", Pc.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual(Far.X, _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Boxed).Placement.X);
            Assert.AreEqual(Far.Z, _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Loose).Placement.Z);
            Assert.AreEqual(Corner.X, _alice.Hardware.EmptyBoxes.Single().Placement.X);
            Assert.AreEqual("stockage-1000", _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Carried).Product.Id);
            Assert.AreEqual("graphique-4", _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Stored).Product.Id);
            Assert.AreEqual(PlayerHardware.DeliverySeconds - 3, _alice.Hardware.Items.Single(item => item.Place == ItemPlace.InTransit).SecondsLeft, 0.001);
        }

        /// <summary>Avant la 0.5.0, le PC était sur un établi et n'avait besoin ni de câble d'alimentation ni d'internet.</summary>
        [Test]
        public void Une_partie_dune_version_precedente_garde_son_PC_et_recoit_ses_cables()
        {
            var save = new PlayerSave { moneyCents = 1000, hardware = new HardwareSave { cables = 2, running = true, hasBuilt = true } };
            foreach (string id in Starter) save.hardware.items.Add(new ItemSave { product = id, place = (int)ItemPlace.Installed });
            Start(10, save);
            Assert.IsTrue(Pc.IsRunning);
            Assert.IsNotNull(Pc.Installed(ComponentCategory.NetworkCable));
            Assert.AreEqual(Money.FromEuros(10), _alice.Wallet.Balance);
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
            for (int i = 0; i < 15; i++) save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Parcel, slot = 3 });
            for (int i = 0; i < 3; i++) save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Held });
            save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Loose, at = new PlacementSave { x = 500 } });
            save.hardware.emptyBoxes.Add(null);
            save.hardware.emptyBoxes.Add(new EmptyBoxSave { content = 999 });

            Start(500, save);
            Assert.AreEqual(Money.Zero, _alice.Wallet.Balance);
            Assert.IsFalse(Pc.IsRunning);
            Assert.IsNull(Pc.Installed(ComponentCategory.Processor));
            Assert.LessOrEqual(_alice.Hardware.Items.Count(item => item.Place == ItemPlace.Held), 1);
            Assert.IsFalse(_alice.Hardware.Items.Any(item => item.Place == ItemPlace.Loose));
            Assert.LessOrEqual(_alice.Hardware.CarriedCount, PlayerHardware.ParcelSlots);
            CollectionAssert.AllItemsAreUnique(_alice.Hardware.Items.Where(item => item.Place == ItemPlace.Parcel).Select(item => item.ParcelSlot));
        }

        /// <summary>Un déménagement doit toujours donner accès à du matériel plus puissant.</summary>
        [Test]
        public void Chaque_local_debloque_de_meilleures_pieces()
        {
            int Best(Premises premises) => ProductCatalog.All.Where(product => product.Category == ComponentCategory.GraphicsCard && product.RequiredPremises == premises).Max(product => product.Compute);
            foreach (Premises premises in new[] { Premises.Garage, Premises.Warehouse, Premises.DataCenter })
            {
                Assert.Greater(Best(premises), Best(premises - 1), premises.ToString());
                Assert.GreaterOrEqual(ProductCatalog.All.Count(product => product.RequiredPremises == premises), 5, premises.ToString());
            }
        }

        /// <summary>Aucune pièce n'est un piège : chacune trouve une machine qui l'accepte et qui démarre.</summary>
        [Test]
        public void Chaque_piece_trouve_une_machine_qui_lui_convient()
        {
            ProductDefinition[] Of(ComponentCategory category) => ProductCatalog.All.Where(product => product.Category == category).ToArray();
            foreach (ProductDefinition board in Of(ComponentCategory.Motherboard))
            {
                Assert.IsTrue(Of(ComponentCategory.Processor).Any(product => product.Socket == board.Socket), board.Id);
                Assert.IsTrue(Of(ComponentCategory.Memory).Any(product => product.MemoryType == board.MemoryType), board.Id);
            }
            foreach (ProductDefinition processor in Of(ComponentCategory.Processor))
                Assert.IsTrue(Of(ComponentCategory.Cooler).Any(product => product.Capacity >= processor.WattsUsed && product.RequiredLevel <= processor.RequiredLevel && product.RequiredPremises <= processor.RequiredPremises), processor.Id);
            foreach (ProductDefinition card in Of(ComponentCategory.GraphicsCard))
            {
                Assert.IsTrue(Of(ComponentCategory.Case).Any(product => product.LengthMm >= card.LengthMm && product.RequiredLevel <= card.RequiredLevel), card.Id);
                Assert.IsTrue(Of(ComponentCategory.PowerSupply).Any(product => product.Capacity >= card.WattsUsed + 125 + ProductCatalog.BaseWatts && product.RequiredLevel <= card.RequiredLevel && product.RequiredPremises <= card.RequiredPremises), card.Id);
            }
        }

        [Test]
        public void Le_catalogue_permet_de_monter_chaque_produit()
        {
            CollectionAssert.AllItemsAreUnique(ProductCatalog.All.Select(product => product.Id));
            foreach (ComponentCategory category in System.Enum.GetValues(typeof(ComponentCategory)))
                Assert.IsTrue(ProductCatalog.All.Any(product => product.Category == category), category.ToString());
            Build("boitier-standard", "alimentation-1000", "carte-mere-b5", "processeur-12", "refroidisseur-l", "memoire-ddr5-32", "stockage-1000", "graphique-24", "cordon-2", "reseau-2");
            Ok(new ToggleComputerCommand(PcId));
        }
    }
}
