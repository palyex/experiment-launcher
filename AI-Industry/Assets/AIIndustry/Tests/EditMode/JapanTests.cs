using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Le Japon : on y dirige une entreprise, avec quatre métiers et de plus en plus de postes.</summary>
    public class JapanTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) }, new SpaceLayout(12, 10, new SocketDefinition[0]))).ToArray();

        private GameSession _session;
        private PlayerProfile _alice;

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        private static PlayerSave Rich(Premises premises, int version = 40) => new PlayerSave
        {
            moneyCents = Money.FromEuros(100000000000).Cents, experience = 100000000, premises = (int)premises, plan = PlayerSave.CurrentPlan,
            lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = version } }
        };

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private void Reload() => Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));

        [Test]
        public void On_part_au_Japon_depuis_le_palais_du_lagon()
        {
            Start(Rich(Premises.Marina));
            Assert.AreEqual(RejectionReason.PremisesMissing, Do(new ChangeRegionCommand()));
            Start(Rich(Premises.LagoonPalace, 29));
            Assert.AreEqual(RejectionReason.AiTooSmall, Do(new ChangeRegionCommand()));
            Start(Rich(Premises.LagoonPalace));
            Money before = _alice.Wallet.Balance;
            Ok(new ChangeRegionCommand());
            Assert.AreEqual(Premises.GreatHouse, _alice.Progress.Premises);
            Assert.AreEqual(before - RegionCatalog.Get(Region.Japan).Price, _alice.Wallet.Balance);
        }

        [Test]
        public void Chaque_batiment_a_un_atelier_et_toujours_plus_de_postes()
        {
            PremisesDefinition[] all = PremisesCatalog.In(Region.Japan).ToArray();
            Assert.AreEqual(4, all.Length);
            foreach (PremisesDefinition premises in all)
            {
                Assert.IsTrue(premises.HasWorkshop);
                foreach (StaffRole role in System.Enum.GetValues(typeof(StaffRole)))
                {
                    Assert.Greater(StaffCatalog.Max(role, premises), 0, $"{premises.Premises}, {role}");
                    Assert.GreaterOrEqual(StaffCatalog.For(premises).Count(person => person.Role == role), StaffCatalog.Max(role, premises), "Assez de candidats.");
                }
            }
            for (int i = 1; i < all.Length; i++)
            {
                Assert.Greater(all[i].Price.Cents, all[i - 1].Price.Cents);
                Assert.Greater(all[i].Builders + all[i].Couriers + all[i].Sellers + all[i].Engineers, all[i - 1].Builders + all[i - 1].Couriers + all[i - 1].Sellers + all[i - 1].Engineers);
            }
            CollectionAssert.AllItemsAreUnique(StaffCatalog.All.Select(person => person.Id));
        }

        [Test]
        public void On_ne_recrute_que_les_gens_du_pays()
        {
            Start(Rich(Premises.SkyTower));
            Assert.AreEqual(RejectionReason.UnknownEmployee, Do(new HireCommand("nils")));
            Ok(new HireCommand("haruto"));
            Start(Rich(Premises.Observatory));
            Assert.AreEqual(RejectionReason.UnknownEmployee, Do(new HireCommand("haruto")));
            Assert.AreEqual(RejectionReason.TeamFull, FullOf("nils", "awa", "lucien", "mika"));
        }

        private RejectionReason FullOf(params string[] people) => people.Select(id => Do(new HireCommand(id))).Last();

        [Test]
        public void Un_ingenieur_fait_rapporter_lIA_davantage()
        {
            Start(Rich(Premises.SkyTower));
            Ok(new HireCommand("kiyomi"));
            Assert.AreEqual(18, _alice.Staff.AiBoost);
            Ok(new HireCommand("asahi"));
            Assert.AreEqual(24, _alice.Staff.AiBoost);
            Reload();
            Assert.AreEqual(24, _alice.Staff.AiBoost, "L'équipe est toujours là.");
            Ok(new DismissCommand("kiyomi"));
            Assert.AreEqual(6, _alice.Staff.AiBoost);
        }

        [Test]
        public void Un_commercial_amene_des_commandes_et_chaque_vente_paie_plus()
        {
            Start(Rich(Premises.SkyTower));
            int before = _alice.Orders.Capacity;
            Ok(new HireCommand("shin"));
            Assert.AreEqual(before + 1, _alice.Orders.Capacity);
            Assert.AreEqual(12, _alice.Staff.SalesBoost);
            Ok(new HireCommand("aiko"));
            Ok(new HireCommand("nanami"));
            _session.Advance(1);
            IReadOnlyPcOrder order = _alice.Orders.All[0];
            Money reward = order.Reward, paid = Money.Zero, start = _alice.Wallet.Balance;
            _session.StaffChanged += change => { if (change.Change == StaffChange.Sold) paid = change.Amount; };
            Ok(new EntrustOrderCommand(order.Customer.Id));
            _session.Advance(1);
            Assert.AreEqual(start - StaffCatalog.PartsPrice(reward), _alice.Wallet.Balance, "Les pièces ne coûtent pas plus cher.");
            for (int i = 0; i < 200; i++) _session.Advance(1);
            Assert.AreEqual(Money.FromCents(reward.Cents * (112 - 4 - 10 - 7) / 100), paid);
        }

        [Test]
        public void Lentreprise_complete_tourne_toute_seule_et_gagne_de_largent()
        {
            Start(Rich(Premises.SkyTower));
            foreach (EmployeeDefinition person in StaffCatalog.For(PremisesCatalog.Get(Premises.SkyTower))) Ok(new HireCommand(person.Id));
            Ok(new SetWorkshopAutoCommand(true));
            for (int i = 0; i < 1200; i++) _session.Advance(1);
            Assert.Greater(_alice.Staff.Sold, 15);
            Assert.Greater(_alice.Staff.Profit.Cents, 0);
            Reload();
            Assert.AreEqual(21, _alice.Staff.Team.Count);
        }
    }
}
