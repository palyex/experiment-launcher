using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Aider un ami chez lui : chacun ses mains, son argent, et rien sans autorisation.</summary>
    public sealed class AccessTests
    {
        private static readonly PlayerId Alice = new PlayerId(1), Bruno = new PlayerId(2);
        private static readonly Placement Corner = new Placement(1, 0, 1, 30), Far = new Placement(-1.5, 0, -1.5, 0);
        private static readonly SpaceLayout Room = new SpaceLayout(4.4, 3.8, new[] { new SocketDefinition("mur", SocketKind.Power, 2.2, 0.3, 1), new SocketDefinition("box", SocketKind.Network, 1.8, 0.8, 0.4) });

        private GameSession _session;
        private PlayerProfile _alice, _bruno;

        [SetUp]
        public void SetUp()
        {
            _session = new GameSession(false);
            _alice = Add(Alice);
            _bruno = Add(Bruno);
        }

        private PlayerProfile Add(PlayerId id) => _session.AddPlayer(id, Money.FromEuros(5000), new[] { new PremisesSite(Premises.Bedroom, new DeviceDefinition[0], Room) }, new PlayerSave { moneyCents = 500000, experience = 60 * 13 * 12 });
        private void Accept(PlayerId who, IGameCommand command) => Assert.AreEqual(RejectionReason.None, _session.Execute(who, command).Reason, command.GetType().Name);
        private void Refuse(RejectionReason reason, PlayerId who, IGameCommand command) => Assert.AreEqual(reason, _session.Execute(who, command).Reason, command.GetType().Name);
        private static IGameCommand For(IGameCommand action) => new ActForCommand(Alice, action);
        private void Allow(AccessRight rights) => Accept(Alice, new SetAccessCommand(Bruno, rights));

        /// <summary>Deux cartons sur le parking d'Alice.</summary>
        private void Deliver(params string[] products)
        {
            Accept(Alice, new OrderCommand(products));
            _session.Advance(PlayerHardware.DeliverySeconds);
        }

        [Test]
        public void Sans_autorisation_on_ne_touche_a_rien()
        {
            Deliver("boitier-compact");
            Refuse(RejectionReason.NoAccess, Bruno, For(new PickUpParcelsCommand()));
            Refuse(RejectionReason.NoAccess, Bruno, For(new OrderCommand(new[] { "boitier-compact" })));
            Allow(AccessRight.Deliver);
            Refuse(RejectionReason.NoAccess, Bruno, For(new PickUpParcelsCommand()));
            Allow(PlayerAccess.All);
            Refuse(RejectionReason.NotAllowed, Bruno, For(new SetAccessCommand(Alice, PlayerAccess.All)));
            Refuse(RejectionReason.NotAllowed, Bruno, For(new CancelTrainingCommand()));
            Refuse(RejectionReason.UnknownPlayer, Alice, For(new PickUpParcelsCommand()));
        }

        [Test]
        public void Un_ami_monte_le_PC_avec_ses_propres_mains()
        {
            Allow(AccessRight.Build);
            Deliver("boitier-compact", "alimentation-400");
            Accept(Bruno, For(new PickUpParcelsCommand()));
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands, "Les mains d'Alice restent libres.");
            Assert.AreEqual(Alice, _session.WorkOf(Bruno).Owner);
            Assert.AreEqual(HandsContent.Parcels, _session.WorkOf(Bruno).Hardware.Hands);
            Accept(Bruno, For(new PlaceHeldCommand(Corner)));
            while (_session.WorkOf(Bruno).Hardware.Hands == HandsContent.Parcels) Accept(Bruno, For(new PlaceHeldCommand(Corner)));

            int box = Boxed("boitier-compact"), supply = Boxed("alimentation-400");
            Accept(Bruno, For(new OpenBoxCommand(box)));
            Accept(Alice, new OpenBoxCommand(supply));
            Assert.AreEqual("boitier-compact", _alice.Hardware.HandsOf(Bruno).Held.Product.Id);
            Assert.AreEqual("alimentation-400", _alice.Hardware.Held.Product.Id);
            Accept(Bruno, For(new PlaceHeldCommand(Corner)));
            Accept(Alice, new InstallHeldCommand(_alice.Hardware.Computers[0].Id));
            Assert.IsNotNull(_alice.Hardware.Computers[0].Build.Installed(ComponentCategory.PowerSupply));
            Assert.IsEmpty(_bruno.Hardware.Items, "Rien n'est passé chez Bruno.");
        }

        private int Boxed(string product) => _alice.Hardware.Items.First(item => item.Product.Id == product && item.Place == ItemPlace.Boxed).Id;

        [Test]
        public void On_ne_prend_pas_ce_qu_un_autre_tient()
        {
            Allow(AccessRight.Build);
            Deliver("boitier-compact", "alimentation-400");
            Accept(Bruno, For(new PickUpParcelsCommand()));
            while (_session.WorkOf(Bruno).Hardware.Hands == HandsContent.Parcels) Accept(Bruno, For(new PlaceHeldCommand(Corner)));
            Accept(Alice, new OpenBoxCommand(Boxed("boitier-compact")));
            Accept(Alice, new PlaceHeldCommand(Corner));
            int computer = _alice.Hardware.Computers[0].Id;
            Accept(Bruno, For(new LiftComputerCommand(computer)));
            Assert.AreNotEqual(RejectionReason.None, _session.Execute(Alice, new LiftComputerCommand(computer)).Reason);
            Assert.AreEqual(HandsContent.Empty, _alice.Hardware.Hands);
            Accept(Bruno, For(new PlaceHeldCommand(Far)));
            Accept(Alice, new LiftComputerCommand(computer));
        }

        [Test]
        public void Reprendre_l_acces_ou_partir_range_ce_que_l_ami_tenait()
        {
            foreach (bool leaves in new[] { false, true })
            {
                SetUp();
                Allow(AccessRight.Build);
                Deliver("alimentation-400");
                Accept(Bruno, For(new PickUpParcelsCommand()));
                PlayerId? gone = null;
                _session.HardwareChanged += change => gone = change.Change == HardwareChange.HelperGone ? change.By : gone;
                if (leaves) _session.RemovePlayer(Bruno);
                else Allow(AccessRight.None);
                Assert.AreEqual(HandsContent.Empty, _alice.Hardware.HandsOf(Bruno).Hands);
                Assert.AreEqual(Bruno, gone, "On sait qui n'aide plus.");
                IReadOnlyHardwareItem item = _alice.Hardware.Items.Single();
                Assert.AreNotEqual(ItemPlace.Carried, item.Place, "Rien ne reste dans le vide.");
            }
        }

        [Test]
        public void Acheter_pour_un_ami_prend_son_argent_et_livre_chez_lui()
        {
            Allow(AccessRight.Buy);
            Money before = _alice.Wallet.Balance, mine = _bruno.Wallet.Balance;
            HardwareChanged? seen = null;
            _session.HardwareChanged += change => seen = change;
            Accept(Bruno, For(new OrderCommand(new[] { "boitier-compact" })));
            Assert.Less(_alice.Wallet.Balance.Cents, before.Cents);
            Assert.AreEqual(mine, _bruno.Wallet.Balance);
            Assert.AreEqual(1, _alice.Hardware.Items.Count);
            Assert.AreEqual(Alice, seen.Value.Owner);
            Assert.AreEqual(Bruno, seen.Value.By);
        }

        [Test]
        public void Les_mains_prises_ailleurs_ne_servent_pas_ici()
        {
            Allow(AccessRight.Build);
            Accept(Bruno, new OrderCommand(new[] { "alimentation-400" }));
            Deliver("boitier-compact");
            Accept(Bruno, new PickUpParcelsCommand());
            Refuse(RejectionReason.HandsFull, Bruno, For(new PickUpParcelsCommand()));
        }

        [Test]
        public void Ce_qu_un_ami_tient_est_dans_la_sauvegarde_du_proprietaire()
        {
            Allow(AccessRight.Build);
            Deliver("alimentation-400");
            Accept(Bruno, For(new PickUpParcelsCommand()));
            PlayerSave save = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_alice.CreateSave()));
            var again = new GameSession(false);
            PlayerProfile alice = again.AddPlayer(Alice, Money.Zero, new[] { new PremisesSite(Premises.Bedroom, new DeviceDefinition[0], Room) }, save);
            Assert.AreEqual("alimentation-400", alice.Hardware.Items.Single().Product.Id);
            Assert.AreEqual(HandsContent.Empty, alice.Hardware.HandsOf(Bruno).Hands);
        }

        [Test]
        public void Une_demande_pour_un_ami_passe_par_le_reseau_mais_pas_n_importe_laquelle()
        {
            var read = (ActForCommand)CommandCodec.Read(CommandCodec.Write(For(new InstallHeldCommand(7))));
            Assert.AreEqual(Alice, read.Owner);
            Assert.AreEqual(7, ((InstallHeldCommand)read.Action).ComputerId);
            Assert.IsInstanceOf<LetGoCommand>(CommandCodec.Read(CommandCodec.Write(new LetGoCommand())));
            byte[] nested = CommandCodec.Write(For(For(new PickUpParcelsCommand())));
            Assert.Throws<System.IO.InvalidDataException>(() => CommandCodec.Read(nested));
        }
    }
}
