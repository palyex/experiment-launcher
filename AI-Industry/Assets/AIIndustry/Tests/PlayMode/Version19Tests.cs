using System.Collections;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>Série limitée, code admin, thèmes et apparence de l'IA, avec un faux compteur mondial.</summary>
    public class Version19Tests : GameSceneTest
    {
        private string _world; // ce que répond le compteur

        [SetUp]
        public void FakeCounter() => WorldCounter.Fake = (function, item) => _world;

        [TearDown]
        public void RealCounter() => WorldCounter.Fake = null;

        private IEnumerator OpenApp(string id)
        {
            if (!Device("ordinateur").State.IsRunning) Device("ordinateur").Interact(Game.Gateway);
            Game.Screens.Open(GameScreen.PersonalDesktop);
            yield return Frames(3);
            Click(Root.Q<Button>("icone-" + id));
            yield return Frames(4);
        }

        [UnityTest]
        public IEnumerator Les_cinq_premiers_recoivent_le_PC_rouge_gratuitement_et_monte()
        {
            Money before = Profile.Wallet.Balance;
            _world = "{\"copies\":50,\"taken\":2,\"mine\":0}";
            yield return OpenApp("boutique");
            Click(Root.Q<Button>("boutique-edition"));
            yield return Frames(3);
            StringAssert.Contains("numéro 3", Text("edition-situation"));
            _world = "{\"ok\":true,\"number\":3}";
            Click(Root.Q<Button>("edition-prendre"));
            yield return Frames(10);
            Assert.AreEqual(3, Profile.Editions.NumberOf(EditionCatalog.Jojo));
            Assert.AreEqual(before, Profile.Wallet.Balance);
            IReadOnlyComputer red = Profile.Hardware.Computers.Single(pc => pc.Build.Installed(ComponentCategory.Case).Product == EditionCatalog.Jojo.Part(ComponentCategory.Case));
            Assert.IsEmpty(red.Build.FindFaults(), "Il est prêt à démarrer.");
            Assert.IsNotNull(Game.Space.Machines.Find(red.Id), "On le voit.");
            Assert.IsNull(Root.Q<Button>("edition-prendre"), "Un seul par joueur.");
        }

        [UnityTest]
        public IEnumerator Apres_les_cinq_premiers_il_coute_dix_millions_et_sans_internet_rien_ne_part()
        {
            _world = "{\"copies\":50,\"taken\":5,\"mine\":0}";
            yield return OpenApp("boutique");
            Click(Root.Q<Button>("boutique-edition"));
            yield return Frames(3);
            Button take = Root.Q<Button>("edition-prendre");
            StringAssert.Contains("10", take.text);
            Assert.IsFalse(take.enabledSelf, "Pas assez d'argent.");
            _world = null;
            Click(Root.Q<Button>("categorie-accueil"));
            Click(Root.Q<Button>("boutique-edition"));
            yield return Frames(3);
            Assert.IsNotNull(Root.Q<Button>("edition-reessayer"));
            Assert.AreEqual(0, Profile.Editions.NumberOf(EditionCatalog.Jojo));
        }

        [UnityTest]
        public IEnumerator Un_code_compte_par_le_monde_ouvre_le_panneau_admin()
        {
            Assert.IsFalse(Profile.IsAdmin);
            yield return OpenApp("bonus");
            foreach ((string reply, bool opens) in new[] { ("{\"ok\":false,\"why\":\"empty\"}", false), ((string)null, false), ("{\"ok\":true,\"number\":2}", true) })
            {
                _world = reply;
                Root.Q<TextField>("bonus-code").value = "UNCODE";
                Click(Root.Q<Button>("bonus-valider"));
                yield return Frames(4);
                Assert.AreEqual(opens, Profile.IsAdmin, reply);
            }
        }

        [UnityTest]
        public IEnumerator Le_theme_change_tout_le_bureau_et_se_retient()
        {
            DesktopTheme before = Game.Preferences.Theme;
            yield return OpenApp("style");
            Click(Root.Q<Button>("perso-Theme"));
            yield return Frames(2);
            foreach (DesktopTheme theme in new[] { DesktopTheme.Light, DesktopTheme.Night })
            {
                Click(Root.Q<Button>("theme-" + (int)theme));
                yield return Frames(3);
                Assert.AreEqual(theme, Game.Preferences.Theme);
                Assert.AreEqual(theme != DesktopTheme.Light, Root.Query(className: "theme--sombre").ToList().Any(item => item.name != null && !item.ClassListContains("apercu-theme")));
            }
            Game.Preferences.Theme = before;
        }

        [UnityTest]
        public IEnumerator On_choisit_le_visage_de_son_IA_avant_et_apres_sa_creation()
        {
            yield return OpenApp("atelier");
            Click(Root.Q<Button>("look-neuf-Red"));
            Root.Q<TextField>("atelier-nom").value = "Nova";
            yield return Frames(2);
            Click(Root.Q<Button>("atelier-creer"));
            yield return Frames(4);
            Assert.AreEqual(AiTint.Red, Profile.Lab.Model.Look.Tint);
            Click(Root.Q<Button>("atelier-look"));
            yield return Frames(3);
            Click(Root.Q<Button>("look-Joker"));
            yield return Frames(3);
            Assert.AreEqual(AiMood.Joker, Profile.Lab.Model.Look.Mood);
            Assert.AreEqual(AiTint.Red, Profile.Lab.Model.Look.Tint);
        }
    }

    /// <summary>Chocs : la circulation roule.</summary>
    public class CrashTests : GameSceneTest
    {
        private const float Step = 1f / 60f;

        protected override bool HasTraffic => true;
        private VehicleView Mine => Game.Vehicles.Mine;

        private IEnumerator GetCar()
        {
            Game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(200000)));
            for (int i = 0; i < 9; i++) Game.Gateway.Send(new DebugLevelUpCommand());
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            yield return Frames(3);
        }

        /// <summary>Fonce tout droit jusqu'à ce que la condition soit vraie.</summary>
        private bool Charge(Vector3 from, float yaw, int steps, System.Func<bool> until)
        {
            Mine.PlaceAt(from, yaw);
            Physics.SyncTransforms();
            for (int i = 0; i < steps; i++)
            {
                Mine.Drive(Profile, Vector2.up, false, Step);
                if (until()) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator Une_barriere_percutee_s_envole_puis_se_repare()
        {
            yield return GetCar();
            Breakable[] all = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None);
            Assert.Greater(all.Length, 20, "La ville en est pleine.");
            Breakable hit = null;
            foreach (Breakable item in all.Where(item => item.GetComponentInChildren<Collider>() != null && item.transform.position.y > -1f).OrderBy(item => (item.transform.position - Player.position).sqrMagnitude).Take(40))
            {
                Vector3 middle = item.GetComponentInChildren<Collider>().bounds.center;
                for (float yaw = 0f; yaw < 360f && hit == null; yaw += 45f)
                {
                    Vector3 from = middle - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 11f;
                    from.y = 0.05f;
                    if (Physics.CheckBox(from + Vector3.up * 1.1f, new Vector3(1f, 0.7f, 2.2f), Quaternion.Euler(0f, yaw, 0f), ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Charge(from, yaw, 150, () => item.IsBroken)) hit = item;
                }
                if (hit != null) break;
            }
            Assert.IsNotNull(hit, "Aucune n'a cédé.");
            Assert.Greater(Mine.Speed, 2f, "La voiture continue, ralentie.");
            Assert.IsNotEmpty(hit.Debris);
            Vector3 start = hit.Debris[0].transform.position;
            yield return Frames(40);
            Assert.Greater(Vector3.Distance(start, hit.Debris[0].transform.position), 0.4f, "Les morceaux volent.");
            hit.Repair();
            yield return null;
            Assert.IsFalse(hit.IsBroken);
            Assert.IsTrue(hit.GetComponentInChildren<Renderer>().enabled);
        }

        [UnityTest]
        public IEnumerator Une_voiture_percutee_est_projetee_et_les_toles_se_froissent()
        {
            yield return GetCar();
            yield return Frames(120);
            TrafficCar hit = null;
            for (int attempt = 0; attempt < 12 && hit == null; attempt++)
            {
                foreach (TrafficCar car in Object.FindObjectsByType<TrafficCar>(FindObjectsSortMode.None).Where(car => !car.IsAway && !car.IsKnocked && car.transform.position.y > -1f))
                {
                    Vector3 ahead = car.transform.forward;
                    if (!Charge(car.transform.position + ahead * 13f, Quaternion.LookRotation(-ahead).eulerAngles.y, 130, () => car.IsKnocked)) continue;
                    hit = car;
                    break;
                }
                yield return Frames(30);
            }
            Assert.IsNotNull(hit, "Aucune voiture touchée.");
            Assert.Greater(Mine.Sheets.Damage, 0f);
            Assert.Greater(hit.Sheets.Damage, 0f);
            Assert.IsTrue(hit.transform.position.sqrMagnitude < 1e8f);
            // Une fois arrêtée, elle repose sur ses roues : elle ne s'enfonce pas dans la route.
            float road = hit.Route.Height(hit.Distance);
            for (int i = 0; i < 100; i++) yield return null;
            Assert.IsTrue(hit.IsKnocked);
            Assert.Greater(hit.transform.position.y, road - 0.12f);
            Mine.Sheets.Repair();
            Assert.AreEqual(0f, Mine.Sheets.Damage);
        }

        [UnityTest]
        public IEnumerator La_voiture_tourne_facilement_en_ville()
        {
            yield return GetCar();
            Mine.PlaceAt(new Vector3(-40f, -0.17f, -14.9f), 90f);
            for (int i = 0; i < 70; i++) Mine.Drive(Profile, Vector2.up, false, Step);
            Assert.Greater(Mine.Speed, 3f);
            float yaw = Mine.transform.eulerAngles.y, turned = 0f;
            for (int i = 0; i < 60; i++)
            {
                Mine.Drive(Profile, Vector2.right, false, Step);
                turned += Mathf.DeltaAngle(yaw, Mine.transform.eulerAngles.y);
                yaw = Mine.transform.eulerAngles.y;
            }
            Assert.Greater(turned, 45f, "Au moins un huitième de tour par seconde.");
        }
    }
}
