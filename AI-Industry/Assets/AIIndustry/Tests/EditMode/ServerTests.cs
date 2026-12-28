using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Serveurs : quai de livraison, montage, chariot élévateur et étage réservé aux PC.</summary>
    public class ServerTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly string[] PcParts = { "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256" };
        private static readonly string[] Cords = { "cordon-3", "reseau-5" };

        private static readonly UpperFloor Upper = new UpperFloor(3.5, -1.2, -4.4, -3, 1.4);
        private static readonly Placement[] Docks = { new Placement(-2, 0, -3, 0), new Placement(-0.8, 0, -3, 0) };

        private static readonly PremisesSite[] Sites =
        {
            Site(Premises.Bedroom, new SpaceLayout(4.4, 3.8, Sockets(0, 3))),
            Site(Premises.Garage, new SpaceLayout(7, 6, Sockets(0, 4))),
            Site(Premises.Warehouse, Large(6)),
            Site(Premises.DataCenter, Large(10))
        };

        private GameSession _session;
        private PlayerProfile _alice;

        private static SocketDefinition[] Sockets(double y, int count, string prefix = "mur-") =>
            Enumerable.Range(0, count).Select(i => new SocketDefinition(prefix + i, SocketKind.Power, i - 2, y + 0.3, 1.5)).Append(new SocketDefinition(prefix + "box", SocketKind.Network, 0, y + 0.8, 1.5)).ToArray();

        private static SpaceLayout Large(int perFloor) => new SpaceLayout(11, 9, Sockets(0, perFloor, "bas-").Concat(Sockets(3.5, perFloor, "haut-")).ToArray(),
            Enumerable.Range(0, 6).Select(i => new Placement(i - 2, 3.5, 1, 0)).ToArray(), Upper, Enumerable.Range(0, 6).Select(i => new Placement(i - 2, 0, 0.4, 0)).ToArray(), Docks);

        private static PremisesSite Site(Premises premises, SpaceLayout layout) => new PremisesSite(premises, EnergyCatalog.AllEquipment.Where(item => EnergyCatalog.IsAvailable(premises, item))
            .Select(item => new DeviceDefinition(EnergyCatalog.DeviceId(item), EnergyCatalog.BreakerId, watts: EnergyCatalog.Watts(premises, item)))
            .Append(new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true)).ToArray(), layout);

        [SetUp]
        public void NewGame() => Start(Rich(Premises.Warehouse));

        private static PlayerSave Rich(Premises premises) => new PlayerSave { moneyCents = 500000000, experience = 1000000, premises = (int)premises };

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private static PlayerSave Copy(PlayerSave save) => JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
        private IReadOnlyComputer Last => _alice.Hardware.Computers.Last();

        private void Deliver(params string[] products)
        {
            Ok(new OrderCommand(products));
            _session.Advance(PlayerHardware.DeliverySeconds);
        }

        /// <summary>Range les colis, puis monte chaque pièce sur la machine.</summary>
        private void Mount(int machine, params string[] products)
        {
            Deliver(products);
            foreach (string id in products)
            {
                if (_alice.Hardware.Hands == HandsContent.Empty) Ok(new PickUpParcelsCommand());
                while (_alice.Hardware.Hands != HandsContent.Empty) Ok(new PlaceHeldCommand(new Placement(4, 0, -4, 0)));
                IReadOnlyHardwareItem item = _alice.Hardware.Items.Last(entry => entry.Place == ItemPlace.Boxed);
                Ok(new OpenBoxCommand(item.Id));
                Ok(new InstallHeldCommand(machine));
            }
        }

        private int BuildServer(ProductKit kit)
        {
            Deliver(kit.Products.First(product => product.Category == ComponentCategory.Case).Id);
            int id = Last.Id;
            Ok(new RideForkliftCommand(true));
            Ok(new LiftServerCommand(id));
            Ok(new PlaceHeldCommand(new Placement(0, 0, 0.4, 0))); // du quai à sa place, près des prises
            Ok(new RideForkliftCommand(false));
            foreach (ProductDefinition product in kit.Products.Where(product => product.Category != ComponentCategory.Case)) Mount(id, product.Id);
            foreach (string cord in Cords)
            {
                Mount(id, cord);
                if (_alice.Hardware.Hands == HandsContent.CableEnd) Ok(new PlugEndCommand());
            }
            while (Last.Build.NextCable != null) Ok(new ConnectCableCommand(id));
            return id;
        }

        [Test]
        public void Une_baie_arrive_debout_sur_le_quai_sans_passer_par_le_parking()
        {
            Deliver("serveur-baie");
            Assert.IsTrue(Last.Build.IsServer);
            Assert.AreEqual(Docks[0].X, Last.Placement.X);
            Assert.AreEqual(0, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Parcel));
            Deliver("serveur-baie-givre");
            Assert.AreEqual(Docks[1].X, Last.Placement.X);
            Assert.AreEqual(RejectionReason.DockFull, Do(new OrderCommand("serveur-baie")), "Le quai n'a que deux places.");
        }

        [Test]
        public void Le_quai_plein_fait_attendre_le_camion()
        {
            Ok(new OrderCommand("serveur-baie", "serveur-baie"));
            Assert.AreEqual(2, _alice.Hardware.ServersComing);
            Assert.AreEqual(RejectionReason.DockFull, Do(new OrderCommand("serveur-baie")));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Assert.AreEqual(2, _alice.Hardware.Computers.Count);
            Assert.AreEqual(0, _alice.Hardware.ServersComing);
        }

        [Test]
        public void Chaque_kit_de_serveur_se_monte_piece_par_piece_et_demarre()
        {
            foreach (ProductKit kit in ProductKit.Servers)
            {
                Start(Rich(Premises.DataCenter));
                int id = BuildServer(kit);
                CollectionAssert.IsEmpty(Last.Build.FindFaults(), kit.Id);
                Ok(new CallElectricianCommand(ElectricianJob.Power));
                _session.Advance(EnergyCatalog.ElectricianSeconds);
                Ok(new ToggleComputerCommand(id));
                _session.Advance(120);
                Assert.IsTrue(Last.Build.IsRunning, kit.Id);
                Assert.AreEqual(1, Last.Speed, 0.001, kit.Id + " chauffe à " + Last.Temperature);
                Debug.Log($"{kit.Name} : {kit.Price}, {Last.Build.Compute} calcul, {Last.Build.AiMemory} Go, {Last.Build.WattsUsed} W, {Last.Temperature:0} °C");
            }
        }

        [Test]
        public void Les_pieces_de_PC_et_de_serveur_ne_se_melangent_pas()
        {
            Deliver("serveur-baie");
            int rack = Last.Id;
            Deliver("alimentation-1000");
            Ok(new PickUpParcelsCommand());
            Ok(new PlaceHeldCommand(new Placement(4, 0, -4, 0)));
            Ok(new OpenBoxCommand(_alice.Hardware.Items.Last().Id));
            Assert.AreEqual(RejectionReason.WrongMachineKind, Do(new InstallHeldCommand(rack)));
        }

        [Test]
        public void Seul_le_chariot_deplace_un_serveur_et_jamais_a_letage()
        {
            Deliver("serveur-baie");
            int id = Last.Id;
            Assert.AreEqual(RejectionReason.NeedsForklift, Do(new LiftComputerCommand(id)));
            Assert.AreEqual(RejectionReason.NeedsForklift, Do(new LiftServerCommand(id)), "Il faut d'abord monter dessus.");
            Ok(new RideForkliftCommand(true));
            Ok(new LiftServerCommand(id));
            Assert.AreEqual(HandsContent.Computer, _alice.Hardware.Hands);
            Assert.AreEqual(RejectionReason.ForkliftLoaded, Do(new RideForkliftCommand(false)));
            Assert.AreEqual(RejectionReason.GroundFloorOnly, Do(new PlaceHeldCommand(new Placement(0, 3.5, 1, 0))));
            Ok(new PlaceHeldCommand(new Placement(1, 0, 0.4, 90)));
            Assert.AreEqual(1, Last.Placement.X);

            Start(Rich(Premises.Garage));
            Assert.AreEqual(RejectionReason.NoForklift, Do(new RideForkliftCommand(true)));
        }

        [Test]
        public void Un_PC_ne_se_souleve_pas_au_chariot()
        {
            PlayerSave save = Rich(Premises.Warehouse);
            AddPc(save, new PlacementSave { x = 1, y = 3.5, z = 1 });
            Start(save);
            Ok(new RideForkliftCommand(true));
            Assert.AreEqual(RejectionReason.WrongMachineKind, Do(new LiftServerCommand(Last.Id)));
            Ok(new LiftComputerCommand(Last.Id));
        }

        private static void AddPc(PlayerSave save, PlacementSave at, bool withCords = false)
        {
            save.hardware.format = 2;
            foreach (string part in withCords ? PcParts.Concat(Cords) : PcParts) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = save.hardware.computers.Count });
            save.hardware.computers.Add(new ComputerSave { cables = 3, at = at, powerSocket = "disparue", networkSocket = "disparue" });
        }

        [Test]
        public void Un_cable_ne_traverse_pas_le_plancher()
        {
            foreach ((double y, string wanted) in new[] { (0.0, "bas-"), (3.5, "haut-") })
            {
                PlayerSave save = Rich(Premises.Warehouse);
                AddPc(save, new PlacementSave { x = 0, y = y, z = 1 }, true);
                Start(save);
                StringAssert.StartsWith(wanted, Last.Build.PluggedInto(ComponentCategory.PowerCord) ?? "rien");
                StringAssert.StartsWith(wanted, Last.Build.PluggedInto(ComponentCategory.NetworkCable) ?? "rien");
            }
        }

        /// <summary>Avant l'étage, tous les PC étaient en bas. Celui qui était branché au nord suit sa prise.</summary>
        [Test]
        public void Un_PC_davant_letage_y_est_monte()
        {
            PlayerSave save = Rich(Premises.Warehouse);
            AddPc(save, new PlacementSave { x = 1, z = 1 }, true);
            save.hardware.computers[0].powerSocket = "haut-1";
            Start(save);
            Assert.AreEqual(3.5, Last.Placement.Y);
            StringAssert.StartsWith("haut-", Last.Build.PluggedInto(ComponentCategory.PowerCord));
        }

        [Test]
        public void On_ne_pose_rien_dans_le_vide_ni_sur_lescalier()
        {
            SpaceLayout layout = Sites[2].Layout;
            Assert.IsTrue(layout.Contains(new Placement(0, 3.5, 1, 0)));
            Assert.IsFalse(layout.Contains(new Placement(0, 3.5, -3, 0)), "Au-dessus du vide.");
            Assert.IsFalse(layout.Contains(new Placement(-5, 1, 1, 0)), "Sur les marches.");
            Assert.IsFalse(layout.Contains(new Placement(-5, 3.5, 1, 0)), "Dans la trémie.");
            Assert.IsTrue(layout.Contains(new Placement(-5, 3.5, 2.6, 0)));
            Assert.IsFalse(layout.Contains(new Placement(0, 2.4, 1, 0)), "Entre les deux étages.");
        }

        [Test]
        public void Une_baie_vide_repart_au_depot_et_revient_par_le_quai()
        {
            Deliver("serveur-baie");
            Ok(new RemoveComponentCommand(Last.Id, ComponentCategory.Case));
            Assert.AreEqual(0, _alice.Hardware.Computers.Count);
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
            IReadOnlyHardwareItem rack = _alice.Hardware.Items.Single();
            Assert.AreEqual(ItemPlace.Stored, rack.Place);
            Ok(new TakeItemCommand(rack.Id));
            Assert.AreEqual(Docks[0].X, Last.Placement.X);
        }

        [Test]
        public void Les_serveurs_survivent_a_la_sauvegarde_et_au_demenagement()
        {
            PlayerSave save = Rich(Premises.Warehouse);
            save.lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = 16 } };
            AddPc(save, new PlacementSave { x = 1, y = 3.5, z = 1 });
            Start(save);
            BuildServer(ProductKit.Servers[0]);
            Ok(new RideForkliftCommand(true));
            Ok(new LiftServerCommand(Last.Id));
            Start(Copy(_alice.CreateSave()));
            Assert.IsFalse(_alice.Hardware.IsOnForklift);
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands, "Le chariot revient à vide.");
            Assert.IsTrue(Last.Build.IsServer);
            Assert.AreEqual(0, Last.Placement.Y);
            Ok(new ToggleComputerCommand(Last.Id));

            Ok(new MoveCommand());
            Assert.AreEqual(3.5, _alice.Hardware.Computers[0].Placement.Y, "Les PC montent à l'étage.");
            Assert.AreEqual(0, _alice.Hardware.Computers[1].Placement.Y, "Les serveurs restent en bas.");
            Assert.IsNotNull(Last.Build.PluggedInto(ComponentCategory.PowerCord));
        }

        [Test]
        public void Une_sauvegarde_trafiquee_ne_met_pas_de_serveur_nimporte_ou()
        {
            PlayerSave save = Rich(Premises.Warehouse);
            save.hardware.format = 2;
            save.hardware.items.Add(new ItemSave { product = "serveur-baie", place = (int)ItemPlace.Installed, computer = 0 });
            save.hardware.items.Add(new ItemSave { product = "serveur-baie", place = (int)ItemPlace.Held });
            save.hardware.computers.Add(new ComputerSave { at = new PlacementSave { x = 1, y = 3.5, z = 1 } });
            Start(save);
            Assert.AreEqual(0, Last.Placement.Y);
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
            Assert.AreEqual(1, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Stored));
        }
    }
}
