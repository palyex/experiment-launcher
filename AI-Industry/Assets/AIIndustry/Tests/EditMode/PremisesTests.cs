using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Plusieurs PC, électricien et déménagements.</summary>
    public class PremisesTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly string[] Parts = { "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256", "cordon-3", "reseau-5" };
        private static readonly string[] Beast = { "boitier-monolithe", "alimentation-1600", "carte-mere-c6", "processeur-pro-64", "refroidisseur-pro", "memoire-ddr5-128", "stockage-4000", "graphique-pro-96", "cordon-5", "reseau-10" };

        private GameSession _session;
        private PlayerProfile _alice;
        private List<Premises> _moves;

        private static SocketDefinition Wall(string id, double x, int extra = 0) => new SocketDefinition(id, SocketKind.Power, x, 0.3, 1.8, extra);
        private static SocketDefinition Box => new SocketDefinition("box", SocketKind.Network, 0, 0.8, 1.8);

        private static DeviceDefinition[] Devices(Premises premises) => EnergyCatalog.AllEquipment.Where(item => EnergyCatalog.IsAvailable(premises, item))
            .Select(item => new DeviceDefinition(EnergyCatalog.DeviceId(item), EnergyCatalog.BreakerId, watts: EnergyCatalog.Watts(premises, item)))
            .Append(new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true)).Append(new DeviceDefinition(PlayerProfile.PersonalComputerId, EnergyCatalog.BreakerId, restartsWithPower: false, watts: 120)).ToArray();

        private static readonly PremisesSite[] Sites =
        {
            new PremisesSite(Premises.Bedroom, Devices(Premises.Bedroom), new SpaceLayout(4.4, 3.8, new[] { Wall("mur", -1), Wall("mur-2", 1), Wall("mur-3", 1.5, 1), Box })),
            new PremisesSite(Premises.Garage, Devices(Premises.Garage), new SpaceLayout(7, 6, new[] { Wall("garage-1", -2), Wall("garage-2", 0), Wall("garage-3", 2), Box }, new[] { new Placement(-2, 0, 1, 0), new Placement(0, 0, 1, 0) })),
            new PremisesSite(Premises.Warehouse, Devices(Premises.Warehouse), new SpaceLayout(12, 10, Enumerable.Range(0, 8).Select(i => Wall("depot-" + i, i - 4)).Append(Box).ToArray())),
            new PremisesSite(Premises.DataCenter, Devices(Premises.DataCenter), new SpaceLayout(13, 10, Enumerable.Range(0, 16).Select(i => Wall("centre-" + i, i * 0.7 - 5)).Append(Box).ToArray()))
        };

        [SetUp]
        public void NewGame() => Start(new PlayerSave { moneyCents = 100000000, experience = 100000 });

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _moves = new List<Premises>();
            _session.PremisesChanged += change => _moves.Add(change.Premises);
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        /// <summary>Partie avec des PC identiques, montés et branchés, éteints.</summary>
        private void StartWith(Premises premises, int count, int plan, params string[] parts)
        {
            var save = new PlayerSave { moneyCents = 100000000, experience = 100000, premises = (int)premises, hardware = new HardwareSave { format = 2 }, energy = new EnergySave { plan = plan } };
            string wall = premises == Premises.Bedroom ? "mur" : premises == Premises.Garage ? "garage-1" : premises == Premises.Warehouse ? "depot-0" : "centre-0";
            for (int i = 0; i < count; i++)
            {
                save.hardware.computers.Add(new ComputerSave { cables = 3, powerSocket = wall, networkSocket = "box", at = new PlacementSave { x = premises == Premises.Bedroom ? i * 0.6 - 1 : i % 8 * 0.6 - 3, z = 1 - i / 8 } });
                foreach (string part in parts) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = i });
            }
            Start(save);
            Assert.AreEqual(count, _alice.Hardware.Computers.Count);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private IReadOnlyComputer Pc(int index) => _alice.Hardware.Computers[index];
        private static PlayerSave Copy(PlayerSave save) => JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));

        [Test]
        public void Deux_PC_additionnent_leur_calcul_et_leur_memoire()
        {
            StartWith(Premises.Bedroom, 2, 1, Parts.Append("graphique-4").ToArray());
            Ok(new ToggleComputerCommand(Pc(0).Id));
            int compute = _alice.Compute, memory = _alice.AiMemory;
            Ok(new ToggleComputerCommand(Pc(1).Id));
            Assert.AreEqual(2 * compute, _alice.Compute);
            Assert.AreEqual(2 * memory, _alice.AiMemory);
            Assert.AreEqual(_alice.Energy.ComputerWatts, _alice.Energy.WattsOf(Pc(0)) + _alice.Energy.WattsOf(Pc(1)));
            Ok(new ToggleComputerCommand(Pc(0).Id));
            Assert.AreEqual(compute, _alice.Compute, "Éteindre l'un n'éteint pas l'autre.");
        }

        [Test]
        public void On_choisit_letage_de_la_nouvelle_prise()
        {
            var layout = new SpaceLayout(12, 10, new[]
            {
                Wall("bas", 0), Wall("bas-1", 1, 1), new SocketDefinition("haut-2", SocketKind.Power, 2, 3.6, 1.8, 2), Wall("bas-3", 3, 3), new SocketDefinition("haut-4", SocketKind.Power, 4, 3.6, 1.8, 4), Box
            }, upper: new UpperFloor(3.2, -1, -4, -3, 0));
            void Open(PlayerSave save)
            {
                _session = new GameSession(false);
                _alice = _session.AddPlayer(Alice, Money.Zero, new[] { new PremisesSite(Premises.Bedroom, Devices(Premises.Bedroom), layout) }, save);
            }
            Open(new PlayerSave { moneyCents = 100000000, experience = 100000 });
            Assert.AreEqual(2, _alice.Energy.SocketsLeft(0));
            Assert.AreEqual(2, _alice.Energy.SocketsLeft(1));
            Ok(new CallElectricianCommand(ElectricianJob.Socket, 1));
            Assert.AreEqual(1, _alice.Energy.JobStorey);
            Open(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_alice.CreateSave())));
            _session.Advance(EnergyCatalog.ElectricianSeconds);
            Assert.IsTrue(_alice.Energy.HasSocket(2));
            Assert.IsFalse(_alice.Energy.HasSocket(1));
            Ok(new CallElectricianCommand(ElectricianJob.Socket, 1));
            _session.Advance(EnergyCatalog.ElectricianSeconds);
            Assert.AreEqual(RejectionReason.NoRoomForSocket, Do(new CallElectricianCommand(ElectricianJob.Socket, 1)));
            Assert.AreEqual(RejectionReason.NoRoomForSocket, Do(new CallElectricianCommand(ElectricianJob.Socket, 7)));
            Open(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_alice.CreateSave())));
            CollectionAssert.AreEqual(new[] { false, true, false, true }, Enumerable.Range(1, 4).Select(_alice.Energy.HasSocket));
            Open(new PlayerSave { moneyCents = 1, energy = new EnergySave { extraSockets = 3 } });
            CollectionAssert.AreEqual(new[] { true, true, true, false }, Enumerable.Range(1, 4).Select(_alice.Energy.HasSocket), "Avant la 0.24, elles étaient posées dans l'ordre.");
        }

        [Test]
        public void Une_prise_ne_sert_qua_un_PC_et_la_place_est_limitee()
        {
            StartWith(Premises.Bedroom, 3, 0, Parts);
            Assert.AreEqual("mur", Pc(0).Build.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual("mur-2", Pc(1).Build.PluggedInto(ComponentCategory.PowerCord));
            Assert.IsNull(Pc(2).Build.PluggedInto(ComponentCategory.PowerCord), "La troisième prise n'est pas encore installée.");
            Assert.AreEqual("box", Pc(2).Build.PluggedInto(ComponentCategory.NetworkCable), "La box accepte tous les PC.");
            Ok(new TakeCableEndCommand(Pc(2).Id));
            Assert.AreEqual(RejectionReason.NoSocketInReach, Do(new PlugEndCommand()));
            Assert.AreEqual(RejectionReason.SocketTaken, Do(new PlugEndCommand("mur")));

            Money before = _alice.Wallet.Balance, price = _alice.Energy.SocketPrice;
            Ok(new CallElectricianCommand(ElectricianJob.Socket));
            Assert.AreEqual(before - price, _alice.Wallet.Balance);
            Assert.AreEqual(RejectionReason.ElectricianBusy, Do(new CallElectricianCommand(ElectricianJob.Power)));
            Assert.AreEqual(RejectionReason.NoSocketInReach, Do(new PlugEndCommand()), "Les travaux ne sont pas finis.");
            _session.Advance(EnergyCatalog.ElectricianSeconds);
            Ok(new PlugEndCommand());
            Assert.AreEqual("mur-3", Pc(2).Build.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual(RejectionReason.NoRoomForSocket, Do(new CallElectricianCommand(ElectricianJob.Socket)));

            Ok(new OrderCommand("boitier-compact"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Ok(new PlaceHeldCommand(new Placement(0, 0, 0, 0)));
            Ok(new OpenBoxCommand(_alice.Hardware.Items.Last().Id));
            Assert.AreEqual(RejectionReason.TooManyComputers, Do(new PlaceHeldCommand(new Placement(0, 0, -1, 0))));
        }

        [Test]
        public void Demonter_un_PC_jusquau_boitier_libere_sa_place()
        {
            StartWith(Premises.Bedroom, 2, 0, "boitier-compact", "alimentation-400");
            int first = Pc(0).Id, second = Pc(1).Id;
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(first, ComponentCategory.Case)));
            Ok(new RemoveComponentCommand(first, ComponentCategory.PowerSupply));
            Ok(new StoreHeldCommand());
            Ok(new RemoveComponentCommand(first, ComponentCategory.Case));
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands, "Le boîtier vide part au dépôt, pas dans les mains.");
            Assert.AreEqual(1, _alice.Hardware.Items.Count(item => item.Product.Category == ComponentCategory.Case && item.Place == ItemPlace.Stored));
            Assert.AreEqual(second, _alice.Hardware.Computers.Single().Id);
            Assert.AreEqual(RejectionReason.MissingCase, Do(new ConnectCableCommand(first)));
        }

        [Test]
        public void On_demenage_avec_ses_PC_montes_et_branches()
        {
            StartWith(Premises.Bedroom, 2, 1, Parts);
            Ok(new BuyEquipmentCommand(Equipment.Fan));
            Ok(new ToggleComputerCommand(Pc(0).Id));
            Ok(new OrderCommand("stockage-512", "stockage-1000"));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new PickUpParcelsCommand());
            Money before = _alice.Wallet.Balance;

            Ok(new MoveCommand());
            CollectionAssert.AreEqual(new[] { Premises.Garage }, _moves);
            Assert.AreEqual(Premises.Garage, _alice.Progress.Premises);
            Assert.AreEqual(before - PremisesCatalog.Get(Premises.Garage).Price, _alice.Wallet.Balance);
            Assert.IsFalse(Pc(0).Build.IsRunning);
            Assert.AreEqual(-2, Pc(0).Placement.X);
            Assert.AreEqual("garage-1", Pc(0).Build.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual("garage-2", Pc(1).Build.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
            Assert.AreEqual(2, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Stored));
            Assert.IsFalse(_alice.Energy.Owns(Equipment.Fan), "Le ventilateur reste dans l'ancien local.");
            Assert.AreEqual(0, _alice.Energy.Plan);
            Assert.AreEqual(2400, _alice.Energy.Capacity);
            Assert.IsTrue(_alice.Energy.HasPower);
            Ok(new ToggleComputerCommand(Pc(0).Id));
            Ok(new ToggleComputerCommand(Pc(1).Id));

            Start(Copy(_alice.CreateSave()));
            Assert.AreEqual(Premises.Garage, _alice.Progress.Premises);
            Assert.IsTrue(Pc(0).Build.IsRunning && Pc(1).Build.IsRunning);
            Assert.AreEqual("garage-2", Pc(1).Build.PluggedInto(ComponentCategory.PowerCord));
        }

        [Test]
        public void Un_demenagement_se_paie_et_sarrete_au_plus_grand_local()
        {
            Start(new PlayerSave { moneyCents = 100 });
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new MoveCommand()));
            Assert.AreEqual(RejectionReason.PremisesMissing, _alice.CheckUnlocked(ProductCatalog.All.First(product => product.RequiredPremises == Premises.Garage)));
            NewGame();
            Ok(new MoveCommand());
            Assert.AreEqual(RejectionReason.AiTooSmall, Do(new MoveCommand()), "L'entrepôt demande une IA déjà avancée.");
            Start(new PlayerSave { moneyCents = 200000000, experience = 200000, premises = (int)Premises.Garage, lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = 10 } } });
            Ok(new MoveCommand());
            Assert.AreEqual(RejectionReason.AiTooSmall, Do(new MoveCommand()));
            Start(new PlayerSave { moneyCents = 200000000, experience = 200000, premises = (int)Premises.Warehouse, lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = 16 } } });
            Ok(new MoveCommand());
            Assert.AreEqual(Premises.DataCenter, _alice.Progress.Premises);
            Assert.AreEqual(RejectionReason.LargestPremises, Do(new MoveCommand()));
            foreach (ProductDefinition product in ProductCatalog.All.Where(product => product.RequiredRegion == Region.Town)) Assert.AreEqual(RejectionReason.None, _alice.CheckUnlocked(product), product.Id);
            Start(new PlayerSave { premises = 42 });
            Assert.AreEqual(Premises.Bedroom, _alice.Progress.Premises, "Un local inconnu ramène à la chambre.");
        }

        [Test]
        public void Une_prise_ajoutee_et_des_travaux_en_cours_sont_enregistres()
        {
            StartWith(Premises.Bedroom, 3, 0, Parts);
            Ok(new CallElectricianCommand(ElectricianJob.Socket));
            _session.Advance(EnergyCatalog.ElectricianSeconds);
            Ok(new TakeCableEndCommand(Pc(2).Id));
            Ok(new PlugEndCommand());
            Ok(new CallElectricianCommand(ElectricianJob.Power));
            _session.Advance(5);
            Start(Copy(_alice.CreateSave()));
            Assert.AreEqual("mur-3", Pc(2).Build.PluggedInto(ComponentCategory.PowerCord));
            Assert.AreEqual(ElectricianJob.Power, _alice.Energy.Job);
            _session.Advance(EnergyCatalog.ElectricianSeconds - 5);
            Assert.AreEqual(1, _alice.Energy.Plan);
        }

        /// <summary>Une partie de la version 0.5.0 : un seul PC, écrit directement dans la sauvegarde.</summary>
        [Test]
        public void Une_partie_de_la_050_garde_son_PC_a_sa_place()
        {
            var save = new PlayerSave { moneyCents = 1000, hardware = new HardwareSave { format = 1, cables = 2, running = true, hasBuilt = true, computer = new PlacementSave { x = 0.4, z = 0.9, yaw = 30 }, powerSocket = "disparue", networkSocket = "box" } };
            foreach (string id in Parts) save.hardware.items.Add(new ItemSave { product = id, place = (int)ItemPlace.Installed });
            Start(save);
            Assert.IsTrue(_alice.Hardware.Computers.Single().Build.IsRunning);
            Assert.AreEqual(0.4, Pc(0).Placement.X);
            Assert.AreEqual(30, Pc(0).Placement.Yaw);
            Assert.AreEqual("mur-2", Pc(0).Build.PluggedInto(ComponentCategory.PowerCord), "Sa prise n'existe plus : la plus proche la remplace.");
        }

        /// <summary>Chaque local plein de ses plus gros PC doit pouvoir rester froid et sous tension, une fois tout installé.</summary>
        [Test]
        public void Chaque_local_peut_etre_rempli_si_on_le_rafraichit()
        {
            foreach ((Premises premises, int count) in new[] { (Premises.Garage, 3), (Premises.Warehouse, 8), (Premises.DataCenter, 16) })
            {
                double bare = Hottest(premises, count, false), cooled = Hottest(premises, count, true);
                Debug.Log($"{premises} : {bare:0} °C sans rien, {cooled:0} °C avec tout, {_alice.Energy.WattsUsed} W sur {_alice.Energy.Capacity}, {_alice.Lab.IncomePerMinute} par minute");
                Assert.GreaterOrEqual(bare, EnergyCatalog.SlowTemperature, premises.ToString());
                Assert.Less(cooled, EnergyCatalog.SlowTemperature, premises.ToString());
                Assert.IsFalse(_alice.Energy.IsOverloaded, premises.ToString());
            }
        }

        private double Hottest(Premises premises, int count, bool cooled)
        {
            StartWith(premises, count, 2, Beast);
            if (cooled)
                foreach (Equipment item in EnergyCatalog.AllEquipment.Where(item => EnergyCatalog.IsAvailable(premises, item)))
                {
                    Ok(new BuyEquipmentCommand(item));
                    Ok(new ToggleDeviceCommand(Alice, EnergyCatalog.DeviceId(item)));
                }
            Ok(new CreateModelCommand("Nova", AiKind.Text));
            foreach (IReadOnlyComputer computer in _alice.Hardware.Computers) Ok(new ToggleComputerCommand(computer.Id));
            Ok(new TrainVersionCommand(AiData.Public));
            while (!_alice.Lab.IsReadyToTest) _session.Advance(0.5);
            Ok(new TestVersionCommand());
            double hottest = 0;
            for (int i = 0; i < 400; i++)
            {
                _session.Advance(1);
                hottest = System.Math.Max(hottest, _alice.Energy.ComputerTemperature);
            }
            return hottest;
        }
    }
}
