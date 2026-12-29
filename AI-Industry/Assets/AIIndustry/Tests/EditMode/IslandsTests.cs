using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Départ pour les îles, bateaux, mini PC, chocs, avis et tournées.</summary>
    public class IslandsTests
    {
        private static readonly PlayerId Alice = new PlayerId(1), Bob = new PlayerId(2);
        private GameSession _session;
        private PlayerProfile _alice;

        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) },
            new SpaceLayout(12, 10, Enumerable.Range(0, 6).Select(i => new SocketDefinition("mur-" + i, SocketKind.Power, i - 3, 0.3, 1.8, 0)).Append(new SocketDefinition("box", SocketKind.Network, 0, 0.8, 1.8)).ToArray()))).ToArray();

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        private static PlayerSave Rich(Premises premises, int version = 30)
        {
            var save = new PlayerSave { moneyCents = 9000000000000, experience = 300000, premises = (int)premises, hardware = new HardwareSave { format = 2 } };
            save.lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = version } };
            return save;
        }

        private static void Add(PlayerSave save, ProductKit kit)
        {
            int index = save.hardware.computers.Count;
            save.hardware.computers.Add(new ComputerSave { cables = 3, powerSocket = "mur-" + index, networkSocket = "box", at = new PlacementSave { x = index - 3 } });
            foreach (string part in kit.ProductIds.Append("cordon-3").Append("reseau-5"))
                save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = index });
        }

        private RejectionReason Do(IGameCommand command, PlayerId? by = null) => _session.Execute(by ?? Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;
        private void Ok(IGameCommand command, PlayerId? by = null) => Assert.AreEqual(RejectionReason.None, Do(command, by), command.GetType().Name);
        private void Install(string customer)
        {
            Ok(new SetUpOrderCommand(customer));
            foreach (CustomerCable cable in new[] { CustomerCable.Power, CustomerCable.Network, CustomerCable.Screen }) Ok(new ConnectOrderCommand(customer, cable));
            Ok(new DeliverOrderCommand(customer));
            for (int i = 0; i <= OrderCatalog.BootSeconds; i++) _session.Advance(1);
        }

        private void Reload() => Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));

        [Test]
        public void On_part_aux_iles_depuis_lobservatoire_et_lon_y_trouve_sa_petite_villa()
        {
            Start(Rich(Premises.Refuge));
            Assert.AreEqual(RejectionReason.PremisesMissing, Do(new ChangeRegionCommand()));
            Start(Rich(Premises.Observatory, 25));
            Assert.AreEqual(RejectionReason.AiTooSmall, Do(new ChangeRegionCommand()));
            Start(Rich(Premises.Observatory));
            Ok(new BuyVehicleCommand("montagne"));
            Assert.AreEqual(RejectionReason.RegionMissing, Do(new BuyVehicleCommand("barque")));
            Money before = _alice.Wallet.Balance;
            Ok(new ChangeRegionCommand());
            Assert.AreEqual(Premises.SmallVilla, _alice.Progress.Premises);
            Assert.AreEqual(before - RegionCatalog.Get(Region.Islands).Price, _alice.Wallet.Balance);
            Assert.AreEqual(1, _alice.Garage.Vehicles.Count);
            Assert.IsNull(_alice.Lab.Model);
            Ok(new BuyVehicleCommand("barque"));
            Reload();
            Assert.AreEqual(Premises.SmallVilla, _alice.Progress.Premises);
            Assert.AreEqual(2, _alice.Garage.Vehicles.Count);
        }

        [Test]
        public void Les_villas_senchainent_jusquau_palais()
        {
            Premises[] villas = PremisesCatalog.All.Where(item => item.Region == Region.Islands).Select(item => item.Premises).ToArray();
            CollectionAssert.AreEqual(new[] { Premises.SmallVilla, Premises.LargeVilla, Premises.Marina, Premises.LagoonPalace }, villas);
            for (int i = 1; i < villas.Length; i++) Assert.Greater(PremisesCatalog.Get(villas[i]).Price.Cents, PremisesCatalog.Get(villas[i - 1]).Price.Cents);
            Assert.IsTrue(PremisesCatalog.Get(Premises.LagoonPalace).HasWorkshop);
        }

        [Test]
        public void Un_mini_PC_ne_melange_pas_ses_pieces_avec_celles_dun_grand()
        {
            var build = new ComputerBuild();
            foreach (ProductKit kit in ProductKit.Minis)
            {
                Assert.IsTrue(kit.IsMini, kit.Id);
                PlayerSave save = Rich(Premises.SmallVilla);
                Add(save, kit);
                Start(save);
                IReadOnlyComputer mini = _alice.Hardware.Computers[0];
                Assert.IsEmpty(mini.Build.FindFaults(), kit.Id);
                Assert.IsTrue(mini.Build.IsMini);
                ProductDefinition big = ProductKit.All.Last().Products.First(product => product.Category == ComponentCategory.GraphicsCard);
                Assert.AreEqual(RejectionReason.WrongMachineKind, mini.Build.CheckFit(big));
            }
            Assert.IsFalse(build.IsMini);
        }

        [Test]
        public void Les_mini_PC_coutent_plus_cher_a_puissance_egale()
        {
            foreach (ProductKit mini in ProductKit.Minis)
            {
                int compute = mini.Products.Sum(product => product.Compute);
                ProductKit big = ProductKit.All.OrderBy(kit => Mathf.Abs(kit.Products.Sum(product => product.Compute) - compute)).First();
                double perMini = mini.Price.Cents / (double)compute, perBig = big.Price.Cents / (double)big.Products.Sum(product => product.Compute);
                Assert.Greater(perMini, perBig, mini.Id);
            }
        }

        [Test]
        public void Un_bateau_na_pas_de_jantes()
        {
            Start(Rich(Premises.SmallVilla));
            Ok(new BuyVehicleCommand("barque"));
            string rims = VehicleCatalog.Options.First(option => option.Slot == VehicleSlot.Rims && option.Price.IsPositive).Id;
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new CustomizeVehicleCommand("barque", rims)));
            Ok(new UpgradeVehicleCommand("barque", VehiclePart.Tyres));
        }

        [Test]
        public void Un_choc_abime_le_PC_transporte_et_seul_le_conducteur_peut_le_dire()
        {
            PlayerSave save = Rich(Premises.SmallVilla);
            Add(save, ProductKit.Minis[0]);
            Add(save, ProductKit.All[1]);
            Start(save);
            _session.AddPlayer(Bob, Money.FromEuros(10), Sites, new PlayerSave());
            Ok(new BuyVehicleCommand("voiture"));
            foreach (IReadOnlyComputer item in _alice.Hardware.Computers.ToArray())
            {
                Ok(new LiftComputerCommand(item.Id));
                Ok(new LoadVehicleCommand());
            }
            IReadOnlyComputer mini = _alice.Hardware.Computers[0], big = _alice.Hardware.Computers[1];
            Assert.AreEqual(RejectionReason.NotAllowed, Do(new JoltCargoCommand(Alice, 1)), "Personne n'est au volant.");
            Ok(new BoardVehicleCommand(Alice, 0));
            Assert.AreEqual(RejectionReason.NotAllowed, Do(new JoltCargoCommand(Alice, 1), Bob));
            Ok(new JoltCargoCommand(Alice, 500));
            Assert.AreEqual(0.2, mini.Wear, 1e-9, "La force reçue est bornée, et un mini PC encaisse mieux.");
            Assert.AreEqual(0.35, big.Wear, 1e-9);
            Reload();
            Assert.AreEqual(0.35, _alice.Hardware.Computers[1].Wear, 1e-9);
        }

        [Test]
        public void Une_livraison_parfaite_paie_un_pourboire_et_cinq_etoiles_et_la_tournee_grossit()
        {
            PlayerSave save = Rich(Premises.SmallVilla);
            for (int i = 0; i < 2; i++) Add(save, ProductKit.Minis[0]);
            string[] clients = { "paillote", "surf" };
            foreach (string id in clients) save.orders.orders.Add(new OrderSave { customer = id, compute = 10, memory = 1, rewardCents = 1000000, accepted = true, secondsLeft = OrderCatalog.DeliverySeconds });
            save.orders.random = 7;
            Start(save);
            for (int i = 0; i < 2; i++)
            {
                Money before = _alice.Wallet.Balance;
                Ok(new LiftComputerCommand(_alice.Hardware.Computers[0].Id));
                Install(clients[i]);
                DeliveryReceipt receipt = _alice.Orders.Last.Value;
                Assert.AreEqual(5, receipt.Stars);
                Assert.IsTrue(receipt.IsFast);
                Assert.AreEqual(i + 1, receipt.Tour);
                Assert.AreEqual(Money.FromEuros(10000), receipt.Price);
                Assert.AreEqual(Money.FromEuros(i == 0 ? 2000 : 2500), receipt.Tip);
                Assert.AreEqual(before + receipt.Price + receipt.Tip, _alice.Wallet.Balance);
            }
            Assert.AreEqual(2, _alice.Orders.Reviews);
            Assert.AreEqual(5, _alice.Orders.Rating);
            Reload();
            Assert.AreEqual(2, _alice.Orders.Tour);
            Assert.AreEqual(5, _alice.Orders.Rating);
            for (int i = 0; i < OrderCatalog.TourSeconds + 2; i++) _session.Advance(1);
            Assert.AreEqual(0, _alice.Orders.Tour);
        }

        [Test]
        public void Un_client_sans_place_refuse_un_grand_PC()
        {
            PlayerSave save = Rich(Premises.SmallVilla);
            Add(save, ProductKit.All.Last());
            save.orders.orders.Add(new OrderSave { customer = "phare", compute = 1, memory = 0, rewardCents = 1000000, accepted = true, secondsLeft = 900 });
            save.orders.random = 7;
            Start(save);
            Assert.IsTrue(_alice.Orders.Find("phare").WantsMini);
            Ok(new LiftComputerCommand(_alice.Hardware.Computers[0].Id));
            Assert.AreEqual(RejectionReason.MiniOnly, Do(new DeliverOrderCommand("phare")));
        }

        private void Visit(string customer = "voile", double secondsLeft = 700)
        {
            PlayerSave save = Rich(Premises.SmallVilla);
            Add(save, ProductKit.All.Last());
            save.orders.orders.Add(new OrderSave { customer = customer, compute = 1, memory = 0, rewardCents = 1000000, accepted = true, secondsLeft = secondsLeft });
            save.orders.random = 7;
            Start(save);
            Ok(new LiftComputerCommand(_alice.Hardware.Computers[0].Id));
        }

        [Test]
        public void On_installe_le_PC_chez_le_client_etape_par_etape()
        {
            Visit();
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.InstallFirst, Do(new DeliverOrderCommand("voile")), "Aux îles, on ne le laisse pas à la porte.");
            Assert.AreEqual(RejectionReason.NoContract, Do(new ConnectOrderCommand("voile", CustomerCable.Power)));
            Ok(new SetUpOrderCommand("voile"));
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
            IReadOnlyPcOrder order = _alice.Orders.Find("voile");
            Assert.AreEqual("voile", order.Installed.AtCustomer);
            Assert.AreEqual(RejectionReason.BeingInstalled, Do(new SetUpOrderCommand("voile")));
            Assert.AreEqual(RejectionReason.CablesMissing, Do(new DeliverOrderCommand("voile")));
            Ok(new ConnectOrderCommand("voile", CustomerCable.Screen));
            Assert.AreEqual(RejectionReason.AlreadyConnected, Do(new ConnectOrderCommand("voile", CustomerCable.Screen)));
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ConnectOrderCommand("voile", CustomerCable.All)), "Un câble à la fois.");
            Ok(new ConnectOrderCommand("voile", CustomerCable.Power));
            Ok(new ConnectOrderCommand("voile", CustomerCable.Network));
            Ok(new DeliverOrderCommand("voile"));
            Assert.AreEqual(RejectionReason.BeingInstalled, Do(new DeliverOrderCommand("voile")));
            Assert.AreEqual(before, _alice.Wallet.Balance, "Il paie quand son IA est installée.");
            _session.Advance(OrderCatalog.BootSeconds / 2);
            Assert.AreEqual(0.5, _alice.Orders.Find("voile").Boot, 0.01);
            _session.Advance(OrderCatalog.BootSeconds / 2 + 0.1);
            Assert.AreEqual(1, _alice.Orders.Delivered);
            Assert.IsNull(_alice.Orders.Find("voile"));
            Assert.IsTrue(_alice.Wallet.Balance > before);
            Assert.AreEqual(0, _alice.Hardware.Computers.Count);
        }

        [Test]
        public void Une_installation_en_cours_attend_et_se_retrouve_apres_une_sauvegarde()
        {
            Visit(secondsLeft: 5);
            Ok(new SetUpOrderCommand("voile"));
            Ok(new ConnectOrderCommand("voile", CustomerCable.Network));
            int id = _alice.Hardware.Computers[0].Id;
            for (int i = 0; i < 60; i++) _session.Advance(1);
            Assert.IsNotNull(_alice.Orders.Find("voile"), "On est arrivé à temps : le délai ne court plus.");
            Assert.AreEqual(RejectionReason.BeingInstalled, Do(new AbandonOrderCommand("voile")));
            Assert.AreNotEqual(RejectionReason.None, Do(new LiftComputerCommand(id)), "Le PC posé chez lui y reste.");
            Reload();
            IReadOnlyPcOrder order = _alice.Orders.Find("voile");
            Assert.AreEqual(CustomerCable.Network, order.Cables);
            Assert.AreEqual("voile", order.Installed.AtCustomer);
            Ok(new ConnectOrderCommand("voile", CustomerCable.Power));
            Ok(new ConnectOrderCommand("voile", CustomerCable.Screen));
            Ok(new DeliverOrderCommand("voile"));
            _session.Advance(2);
            Reload();
            _session.Advance(OrderCatalog.BootSeconds);
            Assert.AreEqual(1, _alice.Orders.Delivered);
        }

        [Test]
        public void Un_ami_autorise_finit_linstallation()
        {
            Visit();
            _session.AddPlayer(Bob, Money.FromEuros(10), Sites, new PlayerSave());
            Ok(new SetUpOrderCommand("voile"));
            Assert.AreEqual(RejectionReason.NoAccess, Do(new ActForCommand(Alice, new ConnectOrderCommand("voile", CustomerCable.Power)), Bob));
            Ok(new SetAccessCommand(Bob, AccessRight.Deliver));
            foreach (CustomerCable cable in new[] { CustomerCable.Power, CustomerCable.Network, CustomerCable.Screen }) Ok(new ActForCommand(Alice, new ConnectOrderCommand("voile", cable)), Bob);
            Ok(new ActForCommand(Alice, new DeliverOrderCommand("voile")), Bob);
            _session.Advance(OrderCatalog.BootSeconds + 0.1);
            Assert.AreEqual(1, _alice.Orders.Delivered);
        }

        [Test]
        public void Les_commandes_des_iles_viennent_des_iles()
        {
            Start(Rich(Premises.SmallVilla));
            for (int i = 0; i < 600; i++) _session.Advance(1);
            Assert.AreEqual(_alice.Orders.Capacity, _alice.Orders.All.Count);
            Assert.IsTrue(_alice.Orders.All.All(order => order.Customer.Region == Region.Islands));
        }
    }
}
