using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Départ pour la montagne, froid, et PC à livrer.</summary>
    public class RegionTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;
        private List<ClientsChanged> _news;

        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) },
            new SpaceLayout(12, 10, Enumerable.Range(0, 6).Select(i => new SocketDefinition("mur-" + i, SocketKind.Power, i - 3, 0.3, 1.8, 0)).Append(new SocketDefinition("box", SocketKind.Network, 0, 0.8, 1.8)).ToArray()))).ToArray();

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _news = new List<ClientsChanged>();
            _session.ClientsChanged += _news.Add;
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        private static PlayerSave Rich(Premises premises, int version)
        {
            var save = new PlayerSave { moneyCents = 500000000, experience = 100000, premises = (int)premises, hardware = new HardwareSave { format = 2 }, lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = version } } };
            save.bonus.statue = true;
            save.clients = new ClientsSave { random = 5, trust = 80, delivered = 12 };
            return save;
        }

        private static void AddComputer(PlayerSave save, string kitId, bool complete = true)
        {
            int index = save.hardware.computers.Count;
            save.hardware.computers.Add(new ComputerSave { cables = 3, powerSocket = "mur-" + index, networkSocket = "box", at = new PlacementSave { x = index - 3 } });
            IEnumerable<string> parts = ProductKit.All.First(kit => kit.Id == kitId).ProductIds;
            foreach (string part in complete ? parts.Append("cordon-3").Append("reseau-5") : parts.Take(3))
                save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = index });
        }

        /// <summary>Passe par le format réseau, comme en ligne.</summary>
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private void Reload() => Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));

        [Test]
        public void On_ne_part_a_la_montagne_quau_bout_de_la_ville()
        {
            Start(Rich(Premises.Warehouse, 25));
            Assert.AreEqual(RejectionReason.PremisesMissing, Do(new ChangeRegionCommand()));
            Start(Rich(Premises.DataCenter, 10));
            Assert.AreEqual(RejectionReason.AiTooSmall, Do(new ChangeRegionCommand()));
            Assert.AreEqual(RejectionReason.LargestPremises, _alice.CanMove().Reason, "La montagne ne s'achète pas.");
            Start(Rich(Premises.LagoonPalace, 40));
            Assert.AreEqual(RejectionReason.LastRegion, Do(new ChangeRegionCommand()));
        }

        [Test]
        public void On_part_avec_son_argent_ses_vehicules_son_avatar_et_ses_animaux_et_rien_dautre()
        {
            PlayerSave save = Rich(Premises.DataCenter, 20);
            AddComputer(save, "atelier");
            Start(save);
            Ok(new BuyVehicleCommand("voiture"));
            Ok(new WearCommand("peau-bleue"));
            Ok(new CallPetCommand(PetCatalog.All.First(pet => pet.RequiredLevel <= _alice.Progress.Level).Id));
            Ok(new BuyStyleCommand(StyleCatalog.All.First(style => style.RequiredLevel <= _alice.Progress.Level && style.Price.IsPositive).Id));
            Ok(new ToggleComputerCommand(_alice.Hardware.Computers[0].Id));
            _session.Advance(5);
            Money money = _alice.Wallet.Balance - RegionCatalog.Get(Region.Mountain).Price;

            Ok(new ChangeRegionCommand());
            for (int pass = 0; pass < 2; pass++)
            {
                Assert.AreEqual(Premises.SmallChalet, _alice.Progress.Premises);
                Assert.AreEqual(money, _alice.Wallet.Balance);
                Assert.AreEqual("voiture", _alice.Garage.Out.Definition.Id);
                Assert.AreEqual("peau-bleue", _alice.Avatar.Current(AvatarSlot.Skin).Id);
                Assert.IsNotNull(_alice.Pets.Current);

                Assert.AreEqual(1, _alice.Progress.Level);
                Assert.IsNull(_alice.Lab.Model);
                Assert.IsEmpty(_alice.Hardware.Items);
                Assert.IsEmpty(_alice.Hardware.Computers);
                Assert.IsFalse(_alice.Hardware.HasBuiltComputer);
                Assert.IsFalse(_alice.Bonus.HasStatue);
                Assert.AreEqual(0, _alice.Clients.Trust);
                Assert.IsFalse(StyleCatalog.All.Any(style => _alice.Style.Owns(style)));
                Assert.IsTrue(_alice.Energy.Due.Cents <= 0);
                Reload();
            }
        }

        /// <summary>La 0.25 a changé le plan des chalets : un PC d'une ancienne partie ne doit pas finir dans l'escalier.</summary>
        [Test]
        public void Les_PC_dune_ancienne_partie_retrouvent_une_place_dans_le_chalet_agrandi([Values(0, PlayerSave.CurrentPlan)] int plan)
        {
            PlayerSave save = Rich(Premises.SmallChalet, 9);
            save.plan = plan;
            AddComputer(save, "atelier");
            save.hardware.computers[0].running = true;
            save.hardware.computers[0].at = new PlacementSave { x = 0.5, z = -0.75 };
            Start(save);
            Computer computer = _alice.Hardware.Computers[0] as Computer;
            Assert.IsTrue(computer.Build.IsRunning, "Il tourne toujours.");
            Assert.AreEqual(plan == PlayerSave.CurrentPlan, Math.Abs(computer.Placement.Z + 0.75) < 1e-6, "Seule une ancienne partie est rangée.");
            Placement place = computer.Placement;
            Reload();
            Assert.AreEqual(place.X, _alice.Hardware.Computers[0].Placement.X, 1e-6, "Et une seule fois.");
            Assert.AreEqual(place.Z, _alice.Hardware.Computers[0].Placement.Z, 1e-6);
        }

        [Test]
        public void Le_froid_suffit_a_refroidir_les_plus_gros_PC()
        {
            PlayerSave save = Rich(Premises.SmallChalet, 9);
            AddComputer(save, "couronne");
            save.energy.plan = 2;
            Start(save);
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new BuyEquipmentCommand(Equipment.Fan)));
            Ok(new ToggleComputerCommand(_alice.Hardware.Computers[0].Id));
            Ok(new TrainVersionCommand(AiData.Public));
            _session.Advance(300);
            Assert.IsTrue(_alice.Hardware.Computers[0].Build.IsRunning);
            Assert.Less(_alice.Energy.ComputerTemperature, EnergyCatalog.SlowTemperature - 5);
            Assert.Less(_alice.Energy.RoomTemperature, 15);
        }

        [Test]
        public void LIA_rapporte_plus_a_la_montagne_et_les_composants_suivent_la_taille_du_local()
        {
            PlayerSave town = Rich(Premises.Garage, 6), mountain = Rich(Premises.LargeChalet, 6);
            AddComputer(town, "atelier");
            AddComputer(mountain, "atelier");
            Start(town);
            Ok(new ToggleComputerCommand(_alice.Hardware.Computers[0].Id));
            double income = _alice.Lab.IncomePerMinute.Cents;
            Assert.AreEqual(RejectionReason.PremisesMissing, Do(new OrderCommand("boitier-baie")));
            Assert.AreEqual(RejectionReason.None, Do(new OrderCommand("boitier-nova")));
            Start(mountain);
            Ok(new ToggleComputerCommand(_alice.Hardware.Computers[0].Id));
            Assert.AreEqual(income * RegionCatalog.Get(Region.Mountain).IncomeFactor, _alice.Lab.IncomePerMinute.Cents, 2);
            Assert.AreEqual(RejectionReason.PremisesMissing, Do(new OrderCommand("boitier-baie")), "Un grand chalet vaut un garage, pas un entrepôt.");
            Assert.AreEqual(RejectionReason.None, Do(new OrderCommand("boitier-nova")));
            Assert.AreEqual(RejectionReason.AiTooSmall, Do(new MoveCommand()));
        }

        [Test]
        public void On_monte_on_charge_on_livre_et_on_est_paye()
        {
            Start(Rich(Premises.DataCenter, 20));
            _session.Advance(200);
            Assert.IsEmpty(_alice.Orders.All, "Personne ne commande de PC en ville.");

            PlayerSave save = Rich(Premises.Observatory, 20);
            AddComputer(save, "aurore");
            AddComputer(save, "recup");
            AddComputer(save, "aurore", complete: false);
            Start(save);
            Ok(new BuyVehicleCommand("voiture"));
            _session.Advance(600);
            Assert.AreEqual(_alice.Orders.Capacity, _alice.Orders.All.Count, "Sans avis, les commandes arrivent peu à la fois.");
            string customer = _alice.Orders.All[0].Customer.Id;
            Money reward = _alice.Orders.All[0].Reward;
            Assert.AreEqual(RejectionReason.NoContract, Do(new DeliverOrderCommand(customer)));
            Ok(new AcceptOrderCommand(customer));
            Assert.AreEqual(RejectionReason.UnknownOffer, Do(new AcceptOrderCommand(customer)));
            Assert.AreEqual(RejectionReason.HandsEmpty, Do(new DeliverOrderCommand(customer)));

            int good = _alice.Hardware.Computers[0].Id, weak = _alice.Hardware.Computers[1].Id, unfinished = _alice.Hardware.Computers[2].Id;
            Ok(new ToggleComputerCommand(good));
            Ok(new LiftComputerCommand(good));
            Ok(new LoadVehicleCommand());
            Assert.IsTrue(_alice.Hardware.FindComputer(good).IsLoaded);
            Assert.IsFalse(_alice.Hardware.FindComputer(good).Build.IsRunning);
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
            Assert.AreEqual(2, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Stored), "Ses câbles muraux retournent dans l'armoire.");
            Assert.AreEqual(RejectionReason.VehicleLoaded, Do(new StoreVehicleCommand()));
            Assert.AreNotEqual(RejectionReason.None, Do(new ToggleComputerCommand(good)), "On ne touche pas à un PC chargé.");

            Ok(new LiftComputerCommand(weak));
            Assert.AreEqual(RejectionReason.OrderTooWeak, Do(new DeliverOrderCommand(customer)));
            Ok(new LoadVehicleCommand());
            Ok(new LiftComputerCommand(unfinished));
            Assert.AreEqual(RejectionReason.VehicleFull, Do(new LoadVehicleCommand()));
            Assert.AreNotEqual(RejectionReason.None, Do(new DeliverOrderCommand(customer)));
            Ok(new PlaceHeldCommand(new Placement(0, 0, 0, 0)));

            Reload();
            IReadOnlyComputer[] loaded = _alice.Hardware.Computers.Where(computer => computer.IsLoaded).ToArray();
            Assert.AreEqual(2, loaded.Length);
            Assert.IsTrue(_alice.Orders.Find(customer).IsAccepted);
            Ok(new UnloadComputerCommand(loaded.OrderBy(computer => computer.Build.Compute).Last().Id));
            Money before = _alice.Wallet.Balance;
            Ok(new DeliverOrderCommand(customer));
            Assert.AreEqual(before.Cents + reward.Cents * 1.2, _alice.Wallet.Balance.Cents, 200, "Livré vite et intact : dix pour cent de pourboire pour chacun.");
            Assert.AreEqual(1, _alice.Orders.Delivered);
            Assert.AreEqual(2, _alice.Hardware.Computers.Count);
            Assert.IsNull(_alice.Orders.Find(customer));
            Assert.AreEqual(ClientChange.OrderDelivered, _news.Last().Change);
            Assert.AreEqual(customer, _news.Last().Customer.Id);
        }

        [Test]
        public void Une_commande_oubliee_est_perdue()
        {
            Start(Rich(Premises.SmallChalet, 20));
            _session.Advance(1);
            string customer = _alice.Orders.All.Single().Customer.Id;
            Ok(new AcceptOrderCommand(customer));
            _session.Advance(OrderCatalog.DeliverySeconds + 1);
            Assert.IsTrue(_news.Any(change => change.Change == ClientChange.OrderLate && change.Customer.Id == customer));
        }

        [Test]
        public void Une_commande_se_construit_toujours_avec_ce_quon_peut_acheter()
        {
            foreach (PremisesDefinition premises in PremisesCatalog.In(Region.Mountain))
                foreach (long experience in new long[] { 0, 2000, 20000, 200000 })
                {
                    PlayerSave save = Rich(premises.Premises, 1);
                    save.experience = experience;
                    Start(save);
                    _session.Advance(600);
                    Assert.IsNotEmpty(_alice.Orders.All);
                    foreach (IReadOnlyPcOrder order in _alice.Orders.All)
                        Assert.IsTrue(OrderCatalog.Models(_alice.CheckUnlocked).Any(kit => kit.Products.Sum(product => product.Compute) >= order.Compute && kit.AiMemory >= order.AiMemory && kit.Price < order.Reward));
                }
        }

        [Test]
        public void Tout_coute_beaucoup_plus_cher_a_la_montagne()
        {
            PlayerSave poor = Rich(Premises.DataCenter, 20);
            poor.moneyCents = 100000;
            Start(poor);
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new ChangeRegionCommand()));

            Start(Rich(Premises.SmallChalet, 5));
            Money before = _alice.Wallet.Balance;
            Ok(new OrderCommand("boitier-compact"));
            Assert.AreEqual(Money.FromEuros(450), before - _alice.Wallet.Balance);
            _session.Advance(PlayerHardware.DeliverySeconds + 1);
            Ok(new PickUpParcelsCommand());
            Ok(new PlaceHeldCommand(new Placement(0, 0, 0, 0)));
            int id = _alice.Hardware.Items[0].Id;
            Ok(new OpenBoxCommand(id));
            Ok(new StoreHeldCommand());
            before = _alice.Wallet.Balance;
            Ok(new ReturnProductCommand(id));
            Assert.AreEqual(Money.FromEuros(450), _alice.Wallet.Balance - before);

            PremisesDefinition[] town = PremisesCatalog.In(Region.Town).ToArray(), mountain = PremisesCatalog.In(Region.Mountain).ToArray();
            for (int i = 0; i < town.Length; i++) Assert.Greater(mountain[i].Price.Cents, town[i].Price.Cents * 20, mountain[i].Premises.ToString());
        }

        [Test]
        public void Le_coffre_garde_cartons_pieces_et_PC()
        {
            PlayerSave save = Rich(Premises.SmallChalet, 20);
            AddComputer(save, "recup");
            Start(save);
            Ok(new OrderCommand(Enumerable.Repeat("stockage-256", 7).ToArray()));
            _session.Advance(PlayerHardware.DeliverySeconds + 1);
            Ok(new PickUpParcelsCommand());
            Assert.AreEqual(RejectionReason.NoVehicleOut, Do(new LoadVehicleCommand()));
            Ok(new BuyVehicleCommand("quad"));
            Ok(new LoadVehicleCommand());
            Assert.AreEqual(VehicleCatalog.BoxesPerComputer, _alice.Hardware.LoadedSpace, "Le quad se remplit, le reste demeure dans les bras.");
            Assert.AreEqual(3, _alice.Hardware.CarriedCount);
            Assert.AreEqual(RejectionReason.VehicleFull, Do(new LoadVehicleCommand()));

            Ok(new BuyVehicleCommand("voiture"));
            Ok(new LoadVehicleCommand());
            Assert.AreEqual(7, _alice.Hardware.LoadedSpace);
            Assert.AreEqual(RejectionReason.VehicleLoaded, Do(new CallVehicleCommand("quad")));
            Ok(new LiftComputerCommand(_alice.Hardware.Computers[0].Id));
            Assert.AreEqual(RejectionReason.VehicleFull, Do(new LoadVehicleCommand()), "Un PC prend quatre places.");
            Ok(new PlaceHeldCommand(new Placement(0, 0, 0, 0)));

            Reload();
            IReadOnlyHardwareItem[] boxes = _alice.Hardware.Items.Where(item => item.Place == ItemPlace.LoadedBox).ToArray();
            Assert.AreEqual(7, boxes.Length);
            foreach (IReadOnlyHardwareItem box in boxes) Ok(new UnloadItemCommand(box.Id));
            Assert.AreEqual(7, _alice.Hardware.CarriedCount);
            Ok(new PlaceHeldCommand(new Placement(0, 0, 0, 0)));
            Ok(new LoadVehicleCommand());
            Assert.AreEqual(6, _alice.Hardware.LoadedSpace);
        }

        [Test]
        public void Les_meilleurs_vehicules_ne_se_vendent_qua_la_montagne()
        {
            Start(Rich(Premises.DataCenter, 20));
            Assert.AreEqual(RejectionReason.RegionMissing, Do(new BuyVehicleCommand("chenillette")));
            Start(Rich(Premises.SmallChalet, 20));
            Ok(new BuyVehicleCommand("chenillette"));
            Assert.AreEqual(VehicleCatalog.All.Where(vehicle => !vehicle.IsBoat).Max(vehicle => vehicle.Space), _alice.Garage.Out.Definition.Space);
        }
    }
}
