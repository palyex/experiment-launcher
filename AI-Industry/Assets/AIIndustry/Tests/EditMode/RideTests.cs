using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>Places dans les véhicules et droits accordés aux autres joueurs.</summary>
    public sealed class RideTests
    {
        private static readonly PlayerId Alice = new PlayerId(1), Bruno = new PlayerId(2), Chloe = new PlayerId(3);
        private GameSession _session;

        [SetUp]
        public void SetUp()
        {
            _session = new GameSession(true);
            foreach (PlayerId id in new[] { Alice, Bruno, Chloe }) _session.AddPlayer(id, Money.FromEuros(1000000), new DeviceDefinition[0], new PlayerSave { moneyCents = 100000000, experience = 60 * 11 * 10 });
            Accept(Alice, new BuyVehicleCommand("voiture"));
        }

        private void Accept(PlayerId who, IGameCommand command) => Assert.AreEqual(RejectionReason.None, _session.Execute(who, command).Reason);
        private void Refuse(RejectionReason reason, PlayerId who, IGameCommand command) => Assert.AreEqual(reason, _session.Execute(who, command).Reason);

        [Test]
        public void Un_ami_conduit_et_la_proprietaire_monte_a_cote()
        {
            Accept(Bruno, new BoardVehicleCommand(Alice, 0));
            Refuse(RejectionReason.SeatTaken, Alice, new BoardVehicleCommand(Alice, 0));
            Accept(Alice, new BoardVehicleCommand(Alice, 1));
            Refuse(RejectionReason.SeatTaken, Chloe, new BoardVehicleCommand(Alice, 1));
            Refuse(RejectionReason.SeatTaken, Chloe, new BoardVehicleCommand(Alice, 2));
            Assert.AreEqual(Bruno, _session.Rides.At(Alice, 0));
            Assert.AreEqual(1, _session.Rides.SeatOf(Alice).Value.Seat);
            Accept(Bruno, new LeaveVehicleCommand());
            Accept(Alice, new BoardVehicleCommand(Alice, 0));
            Assert.AreEqual(1, _session.Rides.FreeSeat(Alice));
        }

        [Test]
        public void Sans_autorisation_on_ne_monte_pas_et_la_retirer_fait_descendre()
        {
            Accept(Alice, new SetAccessCommand(Bruno, AccessRight.Ride));
            Refuse(RejectionReason.NoAccess, Bruno, new BoardVehicleCommand(Alice, 0));
            Accept(Bruno, new BoardVehicleCommand(Alice, 1));
            Accept(Alice, new SetAccessCommand(Bruno, AccessRight.None));
            Assert.IsNull(_session.Rides.SeatOf(Bruno));
            Accept(Chloe, new BoardVehicleCommand(Alice, 0));
            Refuse(RejectionReason.UnknownPlayer, Alice, new SetAccessCommand(Alice, AccessRight.None));
            Refuse(RejectionReason.NotAllowed, Alice, new SetAccessCommand(Bruno, (AccessRight)128));
        }

        [Test]
        public void Ranger_le_vehicule_ou_partir_fait_descendre_tout_le_monde()
        {
            Accept(Bruno, new BoardVehicleCommand(Alice, 0));
            Accept(Alice, new CustomizeVehicleCommand("voiture", "peinture-rouge"));
            Assert.IsNotNull(_session.Rides.SeatOf(Bruno), "Une peinture ne fait descendre personne.");
            Accept(Alice, new StoreVehicleCommand());
            Assert.IsNull(_session.Rides.SeatOf(Bruno));
            Refuse(RejectionReason.UnknownVehicle, Bruno, new BoardVehicleCommand(Alice, 0));
            Accept(Alice, new CallVehicleCommand("voiture"));
            Accept(Bruno, new BoardVehicleCommand(Alice, 0));
            _session.RemovePlayer(Alice);
            Assert.IsNull(_session.Rides.SeatOf(Bruno));
        }

        [Test]
        public void Ces_demandes_passent_par_le_reseau()
        {
            var board = (BoardVehicleCommand)CommandCodec.Read(CommandCodec.Write(new BoardVehicleCommand(Alice, 1)));
            Assert.AreEqual(Alice, board.Owner);
            Assert.AreEqual(1, board.Seat);
            var access = (SetAccessCommand)CommandCodec.Read(CommandCodec.Write(new SetAccessCommand(Bruno, AccessRight.Build | AccessRight.Buy)));
            Assert.AreEqual(AccessRight.Build | AccessRight.Buy, access.Rights);
        }
    }
}
