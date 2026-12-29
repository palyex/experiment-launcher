using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Multiprises : plusieurs PC sur une seule prise murale.</summary>
    public class PowerStripTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly string[] Parts = { "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256", "cordon-3", "reseau-5" };

        private static readonly PremisesSite[] Sites =
        {
            Site(Premises.Bedroom, "mur"), Site(Premises.Garage, "garage")
        };

        private GameSession _session;
        private PlayerProfile _alice;

        private static PremisesSite Site(Premises premises, string wall) => new PremisesSite(premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true), new DeviceDefinition(PlayerProfile.PersonalComputerId, EnergyCatalog.BreakerId, restartsWithPower: false, watts: 120) },
            new SpaceLayout(8, 6, new[] { new SocketDefinition(wall, SocketKind.Power, 0, 0.3, 2.8), new SocketDefinition(wall + "-2", SocketKind.Power, 3.5, 0.3, 2.8), new SocketDefinition("box", SocketKind.Network, 0, 0.8, 2.8) }));

        private PlayerHardware Hardware => _alice.Hardware;
        private IReadOnlyHardwareItem Strip => Hardware.Items.First(item => item.Product.Category == ComponentCategory.PowerStrip);

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private static PlayerSave Copy(PlayerSave save) => JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        /// <summary>Des PC montés mais pas branchés au courant, et une multiprise dans l'armoire.</summary>
        private void StartWith(int computers, string strip = "multiprise-4")
        {
            var save = new PlayerSave { moneyCents = 100000000, experience = 100000, hardware = new HardwareSave { format = 2 }, energy = new EnergySave { plan = 1 } };
            for (int i = 0; i < computers; i++)
            {
                save.hardware.computers.Add(new ComputerSave { cables = 3, networkSocket = "box", at = new PlacementSave { x = i * 0.6 - 1, z = 1.2 } });
                foreach (string part in Parts) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = i });
            }
            save.hardware.items.Add(new ItemSave { product = strip, place = (int)ItemPlace.Stored });
            Start(save);
        }

        private void Put(double x, double z)
        {
            Ok(new TakeItemCommand(Strip.Id));
            Ok(new PlaceHeldCommand(new Placement(x, 0, z, 0)));
        }

        private void Plug(int index, string socket)
        {
            Ok(new TakeCableEndCommand(Hardware.Computers[index].Id, ComponentCategory.PowerCord));
            Ok(new PlugEndCommand(socket));
        }

        [Test]
        public void Posee_pres_du_mur_elle_se_branche_et_sert_plusieurs_PC()
        {
            StartWith(2);
            Put(0, 2);
            Assert.AreEqual("mur", Strip.WallSocket);
            Assert.IsFalse(Hardware.IsFree(Hardware.FindSocket("mur")), "Sa prise murale est prise.");
            Plug(0, Strip.StripId);
            Plug(1, Strip.StripId);
            foreach (IReadOnlyComputer computer in Hardware.Computers)
            {
                Assert.AreEqual(Strip.StripId, computer.Build.PluggedInto(ComponentCategory.PowerCord));
                Ok(new ToggleComputerCommand(computer.Id));
                Assert.IsTrue(computer.Build.IsRunning);
            }
        }

        [Test]
        public void Plus_on_y_branche_de_PC_plus_elle_chauffe()
        {
            StartWith(2);
            Put(0, 2);
            Assert.AreEqual(0, _alice.Energy.StripHeat(Strip.StripId));
            double before = 0;
            for (int i = 0; i < 2; i++)
            {
                Plug(i, Strip.StripId);
                Assert.AreEqual(before, _alice.Energy.StripHeat(Strip.StripId), 1e-9, "Un PC éteint ne chauffe rien.");
                Ok(new ToggleComputerCommand(Hardware.Computers[i].Id));
                Assert.Greater(_alice.Energy.StripHeat(Strip.StripId), before);
                before = _alice.Energy.StripHeat(Strip.StripId);
            }
            _session.Advance(120);
            double shared = Hardware.Computers[0].Temperature;
            Ok(new ToggleComputerCommand(Hardware.Computers[1].Id));
            _session.Advance(120);
            Assert.Less(Hardware.Computers[0].Temperature, shared, "Seul dessus, il reste plus frais.");
            Assert.AreEqual(0, _alice.Energy.StripHeat("mur"), "Une prise murale ne chauffe pas.");
        }

        [Test]
        public void Elle_donne_de_la_place_a_dautres_PC_puis_elle_est_complete()
        {
            StartWith(2);
            Assert.AreEqual(2, Hardware.MaxComputers);
            Put(0, 2);
            Assert.AreEqual(5, Hardware.MaxComputers, "Quatre prises à la place d'une.");
            PlayerSave save = Copy(_alice.CreateSave());
            for (int i = 2; i < 5; i++)
            {
                save.hardware.computers.Add(new ComputerSave { cables = 3, networkSocket = "box", at = new PlacementSave { x = i * 0.6 - 1, z = 1.2 } });
                foreach (string part in Parts) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = i });
            }
            Start(save);
            Assert.AreEqual(5, Hardware.Computers.Count);
            for (int i = 0; i < 4; i++) Plug(i, Strip.StripId);
            Ok(new TakeCableEndCommand(Hardware.Computers[4].Id, ComponentCategory.PowerCord));
            Assert.AreEqual(RejectionReason.SocketTaken, Do(new PlugEndCommand(Strip.StripId)));
            Ok(new PlugEndCommand());
            Assert.AreEqual("mur-2", Hardware.Computers[4].Build.PluggedInto(ComponentCategory.PowerCord));
        }

        [Test]
        public void Trop_loin_du_mur_elle_na_pas_de_courant()
        {
            StartWith(1);
            Put(0, -2);
            Assert.IsNull(Strip.WallSocket);
            Assert.AreEqual(2, Hardware.MaxComputers);
            Ok(new TakeCableEndCommand(Hardware.Computers[0].Id, ComponentCategory.PowerCord));
            Assert.AreEqual(RejectionReason.NoPower, Do(new PlugEndCommand(Strip.StripId)));
            Ok(new DropCableEndCommand());
            Put(0, 2);
            Assert.AreEqual("mur", Strip.WallSocket, "Reposée près du mur, elle se branche.");
        }

        [Test]
        public void On_ne_la_prend_pas_tant_quun_PC_y_est_branche()
        {
            StartWith(1);
            Put(0, 2);
            Plug(0, Strip.StripId);
            Assert.AreEqual(RejectionReason.StripInUse, Do(new TakeItemCommand(Strip.Id)));
            Ok(new TakeCableEndCommand(Hardware.Computers[0].Id, ComponentCategory.PowerCord));
            Ok(new DropCableEndCommand());
            Ok(new TakeItemCommand(Strip.Id));
            Assert.IsNull(Strip.StripId);
            Assert.IsTrue(Hardware.IsFree(Hardware.FindSocket("mur")), "La prise murale est libérée.");
        }

        [Test]
        public void Elle_ne_se_branche_pas_sur_une_autre_et_ne_se_monte_pas_dans_un_PC()
        {
            StartWith(1);
            PlayerSave save = Copy(_alice.CreateSave());
            for (int i = 0; i < 2; i++) save.hardware.items.Add(new ItemSave { product = "multiprise-4", place = (int)ItemPlace.Stored });
            Start(save);
            IReadOnlyHardwareItem[] strips = Hardware.Items.Where(item => item.Product.Category == ComponentCategory.PowerStrip).ToArray();
            for (int i = 0; i < 2; i++)
            {
                Ok(new TakeItemCommand(strips[i].Id));
                if (i == 0) Assert.AreEqual(RejectionReason.StripIsNotAPart, Do(new InstallHeldCommand(Hardware.Computers[0].Id)));
                Ok(new PlaceHeldCommand(new Placement(0, 0, 2 - i * 0.3, 0)));
            }
            Assert.AreEqual("mur", strips[0].WallSocket);
            Assert.IsNull(strips[1].WallSocket, "La seule prise à portée est déjà prise.");
            Assert.AreNotEqual(strips[0].StripId, strips[1].StripId);
        }

        [Test]
        public void Elle_est_enregistree_avec_ses_PC()
        {
            StartWith(2, "multiprise-6");
            Put(0.4, 2);
            Plug(0, Strip.StripId);
            Plug(1, Strip.StripId);
            Ok(new ToggleComputerCommand(Hardware.Computers[1].Id));
            string id = Strip.StripId;
            Start(Copy(_alice.CreateSave()));
            Assert.AreEqual(id, Strip.StripId);
            Assert.AreEqual("mur", Strip.WallSocket);
            Assert.AreEqual(0.4, Strip.Placement.X, 1e-6);
            Assert.IsTrue(Hardware.Computers.All(computer => computer.Build.PluggedInto(ComponentCategory.PowerCord) == id));
            Assert.IsTrue(Hardware.Computers[1].Build.IsRunning);
        }

        [Test]
        public void Une_sauvegarde_trafiquee_ne_branche_pas_deux_multiprises_sur_la_meme_prise()
        {
            StartWith(1);
            PlayerSave save = Copy(_alice.CreateSave());
            save.hardware.items.RemoveAll(item => item.product == "multiprise-4");
            for (int i = 0; i < 2; i++) save.hardware.items.Add(new ItemSave { product = "multiprise-8", place = (int)ItemPlace.Loose, strip = 1, wall = "mur", at = new PlacementSave { z = 2 } });
            save.hardware.items.Add(new ItemSave { product = "multiprise-4", place = (int)ItemPlace.Loose, strip = -4, wall = "nulle-part", at = new PlacementSave { z = 2 } });
            Start(save);
            IReadOnlyHardwareItem[] strips = Hardware.Items.Where(item => item.StripId != null).ToArray();
            Assert.AreEqual(3, strips.Length);
            CollectionAssert.AllItemsAreUnique(strips.Select(strip => strip.StripId));
            CollectionAssert.AreEqual(new[] { "mur", "mur-2", null }, strips.Select(strip => strip.WallSocket).ToArray());
        }

        [Test]
        public void Demenager_la_range_et_les_PC_retrouvent_une_prise()
        {
            StartWith(2);
            Put(0, 2);
            Plug(0, Strip.StripId);
            Plug(1, Strip.StripId);
            Ok(new MoveCommand());
            Assert.AreEqual(ItemPlace.Stored, Strip.Place);
            Assert.IsNull(Strip.StripId);
            Assert.IsNull(Strip.WallSocket);
            foreach (IReadOnlyComputer computer in Hardware.Computers)
                StringAssert.DoesNotStartWith("multiprise", computer.Build.PluggedInto(ComponentCategory.PowerCord) ?? "");
        }
    }
}
