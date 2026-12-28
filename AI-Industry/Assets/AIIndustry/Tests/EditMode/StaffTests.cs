using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Équipe de l'atelier : recruter, confier une commande, la voir montée, livrée et payée.</summary>
    public class StaffTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) }, new SpaceLayout(12, 10, new SocketDefinition[0]))).ToArray();

        private GameSession _session;
        private PlayerProfile _alice;
        private List<StaffChanged> _news;

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _news = new List<StaffChanged>();
            _session.StaffChanged += _news.Add;
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        [SetUp]
        public void Open() => Start(In(Premises.Observatory));

        private static PlayerSave In(Premises premises, long money = 5000000000) =>
            new PlayerSave { moneyCents = money, experience = 60 * 40 * 39, premises = (int)premises };

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private void Reload() => Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));

        [Test]
        public void On_ne_recrute_que_dans_un_atelier_et_dans_la_limite_des_postes()
        {
            Start(In(Premises.Refuge));
            Assert.AreEqual(RejectionReason.NoWorkshop, Do(new HireCommand("nils")));
            Open();
            Assert.AreEqual(RejectionReason.UnknownEmployee, Do(new HireCommand("personne")));
            Ok(new HireCommand("nils"));
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new HireCommand("nils")));
            Ok(new HireCommand("awa"));
            Ok(new HireCommand("mika"));
            Assert.AreEqual(RejectionReason.TeamFull, Do(new HireCommand("lucien")));
            Ok(new DismissCommand("nils"));
            Ok(new HireCommand("lucien"));
            Assert.AreEqual(3, _alice.Staff.Team.Count);
        }

        [Test]
        public void Une_commande_confiee_est_montee_livree_puis_payee()
        {
            _session.Advance(1);
            IReadOnlyPcOrder order = _alice.Orders.All[0];
            string customer = order.Customer.Id;
            Money reward = order.Reward;
            Ok(new HireCommand("awa"));
            Assert.AreEqual(RejectionReason.TeamIncomplete, Do(new EntrustOrderCommand(customer)), "Il faut aussi un livreur.");
            Ok(new HireCommand("tess"));
            Money before = _alice.Wallet.Balance;
            Ok(new EntrustOrderCommand(customer));
            Assert.IsNull(_alice.Orders.Find(customer), "L'atelier s'en charge.");
            _session.Advance(1);
            Assert.AreEqual(JobStage.Building, _alice.Staff.JobFor(customer).Stage);
            Assert.AreEqual("awa", _alice.Staff.JobFor(customer).Employee.Id);
            Assert.AreEqual(before - StaffCatalog.PartsPrice(reward), _alice.Wallet.Balance, "Les pièces sont achetées.");
            Assert.AreEqual(RejectionReason.EmployeeBusy, Do(new DismissCommand("awa")));

            Reload(); // le travail reprend où il en était
            _session.Advance(StaffCatalog.BuildSeconds);
            _session.Advance(1);
            Assert.AreEqual(JobStage.Delivering, _alice.Staff.JobFor(customer).Stage);
            Money waiting = _alice.Wallet.Balance;
            _session.Advance(StaffCatalog.DeliverySeconds + 1);
            Assert.IsNull(_alice.Staff.JobFor(customer));
            Assert.AreEqual(1, _alice.Staff.Sold);
            Money paid = _news.Last(change => change.Change == StaffChange.Sold).Amount;
            Assert.AreEqual(Money.FromCents(reward.Cents * 88 / 100), paid, "Awa garde 8 %, Tess 4 %.");
            Assert.AreEqual(waiting + paid, _alice.Wallet.Balance);
            Assert.Greater(_alice.Staff.Profit.Cents, 0, "L'atelier gagne de l'argent.");
        }

        [Test]
        public void Lequipe_prend_les_commandes_toute_seule_si_on_le_lui_demande()
        {
            Ok(new HireCommand("mika"));
            Ok(new HireCommand("frida"));
            Ok(new SetWorkshopAutoCommand(true));
            for (int i = 0; i < 1500; i++) _session.Advance(1);
            Assert.Greater(_alice.Staff.Sold, 1);
            Reload();
            Assert.IsTrue(_alice.Staff.TakesOrders);
            Assert.Greater(_alice.Staff.Team[0].Done, 1);
        }

        [Test]
        public void Sans_argent_pour_les_pieces_le_monteur_attend()
        {
            Start(In(Premises.Observatory, 70000000));
            _session.Advance(1);
            string customer = _alice.Orders.All[0].Customer.Id;
            Ok(new HireCommand("nils"));
            Ok(new HireCommand("tess"));
            _alice.Wallet.Debit(_alice.Wallet.Balance, TransactionReason.Purchase);
            Ok(new EntrustOrderCommand(customer));
            _session.Advance(1);
            Assert.AreEqual(JobStage.Waiting, _alice.Staff.JobFor(customer).Stage);
            Assert.IsTrue(_alice.Staff.JobFor(customer).NeedsMoney);
        }
    }
}
