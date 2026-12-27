using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Consommation, disjoncteur, factures et chaleur.</summary>
    public class EnergyTests
    {
        private const string Breaker = EnergyCatalog.BreakerId, Lamp = "lampe", Oven = "four";
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly string[] Titan = { "boitier-titan", "alimentation-1300", "carte-mere-b5-ultra", "processeur-16", "refroidisseur-xl", "memoire-ddr5-64", "stockage-1000", "graphique-32" };
        private static readonly string[] Monster = { "boitier-monolithe", "alimentation-1600", "carte-mere-c6", "processeur-pro-64", "refroidisseur-pro", "memoire-ddr5-128", "stockage-4000", "graphique-pro-96" };

        private GameSession _session;
        private PlayerProfile _alice;
        private List<EnergyChange> _changes;

        [SetUp]
        public void NewGame() => Start(500);

        private void Start(long euros, PlayerSave save = null)
        {
            _session = new GameSession(false);
            _changes = new List<EnergyChange>();
            _session.EnergyChanged += change => _changes.Add(change.Change);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(euros), new[]
            {
                new DeviceDefinition(Breaker, startsOn: true),
                new DeviceDefinition(Lamp, Breaker, watts: 60),
                new DeviceDefinition(Oven, Breaker, watts: 2000),
                new DeviceDefinition(PlayerProfile.PersonalComputerId, Breaker, restartsWithPower: false, watts: 120),
                new DeviceDefinition(EnergyCatalog.DoorId),
                new DeviceDefinition(EnergyCatalog.DeviceId(Equipment.Fan), Breaker, watts: EnergyCatalog.Watts(Premises.Bedroom, Equipment.Fan)),
                new DeviceDefinition(EnergyCatalog.DeviceId(Equipment.AirConditioner), Breaker, watts: EnergyCatalog.Watts(Premises.Bedroom, Equipment.AirConditioner))
            }, save, new SpaceLayout(4.4, 3.8, new[] { new SocketDefinition("mur", SocketKind.Power, 1.5, 0.3, 1.5), new SocketDefinition("box", SocketKind.Network, 1.5, 0.8, 1) }));
        }

        /// <summary>Le PC en cours de montage, ou un montage vide s'il n'y en a pas.</summary>
        private IReadOnlyComputerBuild Pc => _alice.Hardware.Current?.Build ?? new ComputerBuild();
        private int PcId => _alice.Hardware.Current?.Id ?? 0;
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private RejectionReason Toggle(string device) => Do(new ToggleDeviceCommand(Alice, device));
        private bool IsRunning(string device) => _alice.Space.TryGetDevice(device, out DeviceState state) && state.IsRunning;

        /// <summary>Partie avec un PC déjà monté et câblé, éteint.</summary>
        private void StartWithComputer(long euros, int plan, params string[] parts)
        {
            var save = new PlayerSave { moneyCents = euros * 100, experience = 100000, energy = new EnergySave { plan = plan } };
            foreach (string part in parts) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed });
            Start(euros, save);
            while (Pc.NextCable != null) Ok(new ConnectCableCommand(PcId));
            CollectionAssert.IsEmpty(Pc.FindFaults());
        }

        /// <summary>Met une IA en service : le PC travaille ensuite pour elle à pleine charge.</summary>
        private void PutModelToWork()
        {
            Ok(new CreateModelCommand("Nova", AiKind.Text));
            Ok(new TrainVersionCommand(AiData.Public));
            while (!_alice.Lab.IsReadyToTest) _session.Advance(0.5);
            Ok(new TestVersionCommand());
        }

        [Test]
        public void Une_coupure_arrete_aussi_le_PC_que_lon_porte()
        {
            StartWithComputer(500, 2, Titan);
            Ok(new ToggleComputerCommand(PcId));
            Ok(new LiftComputerCommand(PcId));
            Assert.AreEqual(RejectionReason.None, Toggle(Breaker));
            Assert.IsFalse(Pc.IsRunning);
        }

        [Test]
        public void Le_ventilateur_se_deplace_et_reste_ou_on_la_pose()
        {
            string fan = EnergyCatalog.DeviceId(Equipment.Fan);
            Assert.AreEqual(RejectionReason.UnknownDevice, Do(new LiftDeviceCommand(fan)), "Il n'est pas encore acheté.");
            Assert.AreEqual(RejectionReason.UnknownDevice, Do(new LiftDeviceCommand(Lamp)));
            Ok(new BuyEquipmentCommand(Equipment.Fan));
            Ok(new LiftDeviceCommand(fan));
            Assert.AreEqual(RejectionReason.HandsFull, Do(new LiftDeviceCommand(fan)));
            Ok(new PlaceHeldCommand(new Placement(-1, 0, 0.5, 90)));
            Start(500, _alice.CreateSave());
            Assert.IsTrue(_alice.Hardware.TryGetDevicePlacement(fan, out Placement place));
            Assert.AreEqual(-1, place.X);
            Assert.AreEqual(90, place.Yaw);
        }

        [Test]
        public void Le_disjoncteur_saute_apres_un_delai_et_se_rearme()
        {
            Toggle(Lamp);
            Toggle(Oven);
            Assert.IsTrue(_alice.Energy.IsOverloaded);
            _session.Advance(EnergyCatalog.OverloadSeconds - 1);
            CollectionAssert.AreEqual(new[] { EnergyChange.Overloaded }, _changes);
            Assert.IsTrue(IsRunning(Lamp));
            _session.Advance(1);
            CollectionAssert.AreEqual(new[] { EnergyChange.Overloaded, EnergyChange.Tripped }, _changes);
            Assert.IsFalse(IsRunning(Lamp));
            Assert.AreEqual(0, _alice.Energy.WattsUsed);

            Toggle(Oven);
            Assert.AreEqual(RejectionReason.None, Toggle(Breaker));
            Assert.IsTrue(IsRunning(Lamp), "La lampe se rallume avec le courant.");
            _session.Advance(60);
            Assert.IsTrue(_alice.Energy.HasPower);
        }

        [Test]
        public void Eteindre_un_appareil_a_temps_evite_la_coupure()
        {
            Toggle(Oven);
            _session.Advance(EnergyCatalog.OverloadSeconds - 1);
            Toggle(Oven);
            _session.Advance(60);
            Toggle(Oven);
            _session.Advance(EnergyCatalog.OverloadSeconds - 1);
            Assert.IsTrue(_alice.Energy.HasPower, "Le compte repart de zéro.");
        }

        [Test]
        public void Sans_courant_le_PC_seteint_et_refuse_de_demarrer()
        {
            StartWithComputer(500, 2, Titan);
            Ok(new ToggleComputerCommand(PcId));
            Toggle(Breaker);
            Assert.IsFalse(Pc.IsRunning);
            Assert.AreEqual(RejectionReason.NoPower, Do(new ToggleComputerCommand(PcId)));
            Toggle(Breaker);
            Assert.IsFalse(Pc.IsRunning, "Un PC ne se rallume pas tout seul.");
            Ok(new ToggleComputerCommand(PcId));
        }

        [Test]
        public void Un_gros_PC_demande_plus_de_puissance()
        {
            StartWithComputer(1000, 0, Titan);
            Ok(new ToggleComputerCommand(PcId));
            Assert.IsFalse(_alice.Energy.IsOverloaded, "Au repos, il passe.");
            Assert.Greater(_alice.Energy.WattsWhileTraining, _alice.Energy.Capacity);
            Ok(new CallElectricianCommand(ElectricianJob.Power));
            _session.Advance(EnergyCatalog.ElectricianSeconds);
            Assert.AreEqual(1200, _alice.Energy.Capacity);
            Assert.AreEqual(Money.FromEuros(750), _alice.Wallet.Balance);
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new CallElectricianCommand(ElectricianJob.Power)));
            PutModelToWork();
            Assert.IsFalse(_alice.Energy.IsOverloaded);
            Assert.IsTrue(Pc.IsRunning);
        }

        [Test]
        public void La_facture_arrive_regulierement_et_correspond_a_la_consommation()
        {
            Toggle(Lamp);
            Assert.AreEqual(Money.FromCents(48), _alice.Energy.CostPerMinute);
            _session.Advance(EnergyCatalog.BillSeconds + 1);
            Assert.AreEqual(Money.FromCents(50000 - 144), _alice.Wallet.Balance);
            Assert.AreEqual(TransactionReason.ElectricityBill, _alice.Wallet.History.Last().Reason);
            CollectionAssert.AreEqual(new[] { EnergyChange.Billed }, _changes);
        }

        [Test]
        public void Une_facture_impayee_se_reporte_sans_couper_le_courant()
        {
            Start(1);
            Toggle(Lamp);
            _session.Advance(EnergyCatalog.BillSeconds + 1);
            Assert.AreEqual(Money.Zero, _alice.Wallet.Balance);
            Assert.AreEqual(44, _alice.Energy.Due.Cents, 2);
            Assert.IsTrue(IsRunning(Lamp));
            CollectionAssert.AreEqual(new[] { EnergyChange.Unpaid }, _changes);
        }

        [Test]
        public void Un_equipement_sachete_une_fois_puis_sutilise()
        {
            string fan = EnergyCatalog.DeviceId(Equipment.Fan);
            Assert.AreEqual(RejectionReason.UnknownDevice, Toggle(fan));
            Ok(new BuyEquipmentCommand(Equipment.Fan));
            Assert.AreEqual(Money.FromEuros(455), _alice.Wallet.Balance);
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new BuyEquipmentCommand(Equipment.Fan)));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new BuyEquipmentCommand((Equipment)9)));
            Assert.AreEqual(RejectionReason.None, Toggle(fan));
            Assert.IsTrue(IsRunning(fan));
        }

        [Test]
        public void Les_petits_kits_restent_froids_et_les_gros_demandent_de_rafraichir()
        {
            foreach (string kit in new[] { "recup", "compact", "atelier" })
            {
                Assert.Less(HottestWhile(ProductKit.All.First(item => item.Id == kit).ProductIds.ToArray()), EnergyCatalog.SlowTemperature, kit);
            }
            double alone = HottestWhile(Titan), cooled = HottestWhile(Titan, Equipment.Fan), monster = HottestWhile(Monster), calm = HottestWhile(Monster, Equipment.Fan, Equipment.AirConditioner);
            Debug.Log($"Titan {alone:0} °C, avec ventilateur {cooled:0} ; Monstre {monster:0}, tout installé {calm:0}");
            Assert.Greater(alone, EnergyCatalog.SlowTemperature);
            Assert.Less(alone, EnergyCatalog.StopTemperature);
            Assert.Less(cooled, EnergyCatalog.SlowTemperature);
            Assert.GreaterOrEqual(monster, EnergyCatalog.StopTemperature);
            Assert.Less(calm, EnergyCatalog.SlowTemperature + 1);
        }

        private double HottestWhile(string[] parts, params Equipment[] equipment)
        {
            StartWithComputer(20000, 2, parts);
            foreach (Equipment item in equipment)
            {
                Ok(new BuyEquipmentCommand(item));
                Toggle(EnergyCatalog.DeviceId(item));
            }
            Ok(new ToggleComputerCommand(PcId));
            PutModelToWork();
            double hottest = 0;
            for (int i = 0; i < 600; i++)
            {
                _session.Advance(1);
                hottest = System.Math.Max(hottest, _alice.Energy.ComputerTemperature);
            }
            return hottest;
        }

        [Test]
        public void Un_PC_trop_chaud_ralentit_puis_se_protege()
        {
            StartWithComputer(20000, 2, Monster);
            Ok(new ToggleComputerCommand(PcId));
            int full = _alice.Compute;
            PutModelToWork();
            for (int i = 0; i < 300 && !_changes.Contains(EnergyChange.Slowed); i++) _session.Advance(1);
            for (int i = 0; i < 300 && _alice.Compute == full; i++) _session.Advance(1);
            Assert.Less(_alice.Compute, full);
            Assert.Greater(_alice.Compute, 0);
            for (int i = 0; i < 300 && Pc.IsRunning; i++) _session.Advance(1);
            CollectionAssert.AreEqual(new[] { EnergyChange.Slowed, EnergyChange.Overheated }, _changes.Where(change => change != EnergyChange.Billed));
            _session.Advance(120);
            Assert.Less(_alice.Energy.ComputerTemperature, 40);
            Ok(new ToggleComputerCommand(PcId));
        }

        [Test]
        public void Ouvrir_la_porte_rafraichit_la_piece()
        {
            StartWithComputer(500, 2, Titan);
            Ok(new ToggleComputerCommand(PcId));
            _session.Advance(400);
            double closed = _alice.Energy.RoomTemperature;
            Toggle(EnergyCatalog.DoorId);
            _session.Advance(400);
            Assert.Less(_alice.Energy.RoomTemperature, closed - 1);
        }

        [Test]
        public void Lenergie_est_enregistree_et_une_ancienne_partie_souvre_toujours()
        {
            Ok(new BuyEquipmentCommand(Equipment.Fan));
            Ok(new CallElectricianCommand(ElectricianJob.Power));
            _session.Advance(EnergyCatalog.ElectricianSeconds);
            Toggle(Lamp);
            _session.Advance(50);
            PlayerSave save = _alice.CreateSave();
            Start(500, JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save)));
            Assert.IsTrue(_alice.Energy.Owns(Equipment.Fan));
            Assert.AreEqual(1, _alice.Energy.Plan);
            Assert.AreEqual(EnergyCatalog.BillSeconds - 50 - EnergyCatalog.ElectricianSeconds, _alice.Energy.SecondsToBill, 0.01);
            Assert.AreEqual(40, _alice.Energy.Due.Cents, 1);

            // Fichier de la version 0.3.0 : rien sur l'énergie.
            Start(500, JsonUtility.FromJson<PlayerSave>("{\"moneyCents\":1234,\"devicesOn\":[]}"));
            Assert.AreEqual(Money.FromCents(1234), _alice.Wallet.Balance);
            Assert.IsTrue(_alice.Energy.HasPower);
            Assert.AreEqual(EnergyCatalog.OutsideTemperature, _alice.Energy.RoomTemperature);

            Start(500, new PlayerSave { energy = new EnergySave { plan = 99, room = double.NaN, extraSockets = 99, job = 7, dueCents = -5, sinceBill = 1e9 } });
            Assert.AreEqual(2, _alice.Energy.Plan);
            Assert.AreEqual(Money.Zero, _alice.Energy.Due);
            Assert.AreEqual(RejectionReason.HighestPlan, Do(new CallElectricianCommand(ElectricianJob.Power)));
        }
    }
}
