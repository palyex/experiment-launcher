using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>Le parcours de la phase 2, joué dans la vraie scène : acheter, déballer, ranger, monter, démarrer.</summary>
    public class HardwareSceneTests : GameSceneTest
    {
        private static readonly Vector3 NearDesk = new Vector3(0.95f, 0f, -0.45f);
        private static readonly Vector3 NearWardrobe = new Vector3(1.1f, 0f, -0.6f);
        private static readonly Vector3 NearBench = new Vector3(1.18f, 0f, 0.88f);
        private static readonly string[] Starter = { "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256" };

        private IReadOnlyPlayerHardware Hardware
        {
            get
            {
                Game.Gateway.TryGetProfile(Game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile);
                return profile.Hardware;
            }
        }

        private static T Find<T>() where T : Component => Object.FindFirstObjectByType<T>();
        private static WorkbenchSlotView Slot(ComponentCategory category) =>
            Object.FindObjectsByType<WorkbenchSlotView>(FindObjectsSortMode.None).Single(slot => slot.Category == category);

        /// <summary>Vise le centre d'un objet et vérifie que c'est bien lui que le joueur atteint.</summary>
        private IEnumerator Aim(Interactable target, Vector3 feet)
        {
            yield return StandAndLookAt(feet, target.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreSame(target, Game.Player.Interactor.Target, $"Le joueur devrait viser « {target.DisplayName} ».");
        }

        private IEnumerator OpenShop()
        {
            if (!Device("ordinateur").State.IsRunning) yield return Use("ordinateur", NearDesk);
            yield return Aim(Find<ShopTerminalView>(), NearDesk);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("boutique", "fenetre--visible"));
        }

        private void Buy(string product)
        {
            ProductCatalog.TryGet(product, out ProductDefinition definition);
            Click(Root.Q<Button>($"categorie-{definition.Category}"));
            Click(Root.Q<Button>($"acheter-{product}"));
        }

        private IEnumerator WaitForDeliveries()
        {
            for (int i = 0; i < 600 && Hardware.Items.Any(item => item.Place == ItemPlace.InTransit); i++) yield return null;
            Assert.IsFalse(Hardware.Items.Any(item => item.Place == ItemPlace.InTransit), "Tout devrait être livré.");
        }

        private IEnumerator Unpack(string product)
        {
            ProductCatalog.TryGet(product, out ProductDefinition definition);
            ParcelView parcel = Object.FindObjectsByType<ParcelView>(FindObjectsSortMode.None).Single(view => view.DisplayName == definition.Name);
            Vector3 box = parcel.GetComponentInChildren<Collider>().bounds.center;
            yield return StandAndLookAt(new Vector3(box.x, 0f, box.z + 0.8f), box);
            Assert.AreSame(parcel, Game.Player.Interactor.Target, $"Le joueur devrait viser le colis « {definition.Name} ».");
            yield return Tap(Keys.eKey);
            Assert.AreEqual(product, Hardware.Carried?.Product.Id);
        }

        [UnityTest]
        public IEnumerator Du_premier_achat_au_PC_qui_demarre()
        {
            yield return OpenShop();
            foreach (string product in Starter) Buy(product);
            Assert.AreEqual("189 €", Text("argent"));
            Assert.AreEqual("189 €", Text("boutique-solde"));
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("boutique", "fenetre--visible"));
            Assert.IsFalse(Has("pause", "pause--visible"));
            yield return WaitForDeliveries();

            foreach (string product in Starter)
            {
                yield return Unpack(product);
                yield return StandAndLookAt(NearBench, Slot(Hardware.Carried.Product.Category).transform.position);
                Assert.AreEqual("Monter", Text("invite-action"), product);
                yield return Tap(Keys.eKey);
                Assert.IsNull(Hardware.Carried, $"{product} devrait être monté.");
                Assert.IsNotNull(Slot(Hardware.Items.Single(item => item.Product.Id == product).Product.Category).Model);
            }

            // Sans câbles, la machine refuse et dit pourquoi
            yield return Aim(Find<PowerButtonView>(), NearBench);
            yield return Tap(Keys.eKey);
            Assert.IsFalse(Hardware.Computer.IsRunning);
            CollectionAssert.Contains(Notifications, "Il reste un câble à brancher, à côté de l'alimentation.");
            Assert.IsTrue(Has("fiche", "fiche--visible"));
            Assert.AreEqual("Incomplète", Text("fiche-etat"));
            Assert.AreEqual("Facultative", Text("fiche-GraphicsCard"));

            for (int i = 0; i < 2; i++)
            {
                yield return Aim(Find<LooseCableView>(), NearBench);
                yield return Tap(Keys.eKey);
            }
            yield return Aim(Find<PowerButtonView>(), NearBench);
            Assert.AreEqual("Prête à démarrer", Text("fiche-etat"));
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Hardware.Computer.IsRunning);
            Assert.AreEqual("En marche", Text("fiche-etat"));
            Assert.AreEqual("Ecran_Demarrage", GameObject.Find("Etabli/Ecran_Controle/Dalle").GetComponent<Renderer>().sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator Chaque_piece_montee_peut_etre_visee_puis_retiree()
        {
            Give("boitier-standard", "alimentation-650", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256", "graphique-4");
            yield return ReopenGame();
            foreach (ComponentCategory category in new[] { ComponentCategory.GraphicsCard, ComponentCategory.Storage, ComponentCategory.Memory,
                         ComponentCategory.Cooler, ComponentCategory.Processor, ComponentCategory.Motherboard, ComponentCategory.PowerSupply })
            {
                yield return Aim(Slot(category), NearBench);
                Assert.AreEqual("Retirer", Text("invite-action"));
                yield return Tap(Keys.eKey);
                Assert.AreEqual(category, Hardware.Carried?.Product.Category);
                Assert.IsNotEmpty(Text("en-main"));
                Assert.AreEqual(1, GameObject.Find("Main").transform.childCount, "L'objet tenu doit être visible.");

                yield return Aim(Find<StorageView>(), NearWardrobe);
                Assert.AreEqual("Ranger", Text("invite-action"));
                yield return Tap(Keys.eKey);
                Assert.IsNull(Hardware.Carried, $"{category} devrait être rangé. Visé : {Game.Player.Interactor.Target}, messages : {string.Join(" | ", Notifications)}");
            }
            yield return StandAndLookAt(NearBench, Slot(ComponentCategory.Case).transform.position + new Vector3(0.2f, -0.09f, 0.2f));
            Assert.AreSame(Slot(ComponentCategory.Case), Game.Player.Interactor.Target);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(ComponentCategory.Case, Hardware.Carried?.Product.Category);
        }

        /// <summary>Écrit une partie où ces produits sont montés sur l'établi, câbles branchés.</summary>
        private void Give(params string[] products)
        {
            Object.DestroyImmediate(Find<AutoSave>());
            var save = new PlayerSave { moneyCents = 100000 };
            foreach (string product in products) save.hardware.items.Add(new ItemSave { product = product, place = (int)ItemPlace.Installed });
            save.hardware.cables = 3;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
        }

        [UnityTest]
        public IEnumerator Larmoire_rend_un_objet_ou_le_rembourse()
        {
            yield return OpenShop();
            Buy("stockage-256");
            Buy("memoire-ddr4-8");
            Click(Root.Q<Button>("boutique-fermer"));
            yield return WaitForDeliveries();
            foreach (string product in new[] { "stockage-256", "memoire-ddr4-8" })
            {
                yield return Unpack(product);
                yield return Aim(Find<StorageView>(), NearWardrobe);
                yield return Tap(Keys.eKey);
            }

            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("rangement", "fenetre--visible"));
            Assert.AreEqual("2 sur 16", Text("rangement-nombre"));
            int refunded = Hardware.Items.Single(item => item.Product.Id == "memoire-ddr4-8").Id;
            int taken = Hardware.Items.Single(item => item.Product.Id == "stockage-256").Id;
            Click(Root.Q<Button>($"renvoyer-{refunded}"));
            Assert.AreEqual("471 €", Text("argent"));
            Assert.AreEqual("1 sur 16", Text("rangement-nombre"));
            Click(Root.Q<Button>($"prendre-{taken}"));
            Assert.IsFalse(Has("rangement", "fenetre--visible"), "Prendre un objet referme l'armoire.");
            Assert.AreEqual("En main : Galet 256", Text("en-main"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
        }

        [UnityTest]
        public IEnumerator La_boutique_demande_un_ordinateur_allume_et_previent_des_incompatibilites()
        {
            yield return Aim(Find<ShopTerminalView>(), NearDesk);
            yield return Tap(Keys.eKey);
            Assert.IsFalse(Has("boutique", "fenetre--visible"));
            CollectionAssert.Contains(Notifications, "L'écran est noir. Allumez l'ordinateur, à droite de l'écran.");

            Give("boitier-compact");
            yield return ReopenGame();
            yield return OpenShop();
            Click(Root.Q<Button>("categorie-Motherboard"));
            Label[] warnings = Root.Q("boutique-produits").Query<Label>(className: "article__alerte").ToList().ToArray();
            Assert.AreEqual(1, warnings.Length);
            Assert.AreEqual("Ne va pas avec votre machine : la carte mère est trop grande pour le boîtier.", warnings[0].text);
        }

        [UnityTest]
        public IEnumerator Les_neuf_emplacements_de_colis_sont_accessibles()
        {
            Object.DestroyImmediate(Find<AutoSave>());
            var save = new PlayerSave { moneyCents = 100 };
            string[] products = ProductCatalog.All.Take(PlayerHardware.ParcelSlots).Select(product => product.Id).ToArray();
            for (int i = 0; i < products.Length; i++) save.hardware.items.Add(new ItemSave { product = products[i], place = (int)ItemPlace.Parcel, slot = i });
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
            foreach (string product in products)
            {
                yield return Unpack(product);
                Game.Gateway.Send(new StoreCarriedCommand());
            }
        }

        [UnityTest]
        public IEnumerator La_partie_reprend_apres_fermeture()
        {
            yield return OpenShop();
            Buy("boitier-compact");
            yield return WaitForDeliveries();
            yield return Tap(Keys.escapeKey);
            yield return ReopenGame();
            Assert.AreEqual("455 €", Text("argent"));
            Assert.IsTrue(Device("ordinateur").State.IsRunning);
            yield return Unpack("boitier-compact");
        }

        [UnityTest]
        public IEnumerator Recommencer_efface_la_partie()
        {
            yield return Tap(Keys.f1Key);
            Click(Root.Q<Button>("test-gagner"));
            yield return ReopenGame();
            Assert.AreEqual("600 €", Text("argent"));
            Click(Root.Q<Button>("test-recommencer"));
            yield return Frames(3);
            FindGame();
            Assert.AreEqual("500 €", Text("argent"));
            Assert.IsFalse(File.Exists(SavePath));
        }

        [Test]
        public void Un_fichier_abime_est_remplace_par_la_copie_de_secours()
        {
            string directory = Path.Combine(Application.temporaryCachePath, "Tests", System.Guid.NewGuid().ToString());
            string path = Path.Combine(directory, "partie.json");
            try
            {
                var store = new SaveStore(directory);
                Assert.IsNull(store.Load());
                Assert.IsTrue(store.Write(new PlayerSave { moneyCents = 100 }));
                Assert.IsTrue(store.Write(new PlayerSave { moneyCents = 200 }));
                Assert.AreEqual(200, store.Load().moneyCents);

                File.WriteAllText(path, "{ coupure de cour");
                LogAssert.Expect(LogType.Warning, new Regex("Sauvegarde illisible"));
                Assert.AreEqual(100, store.Load().moneyCents);

                // Une partie écrite par une version plus récente n'est ni lue ni écrasée.
                string future = JsonUtility.ToJson(new PlayerSave { version = PlayerSave.CurrentVersion + 1, moneyCents = 900 });
                File.WriteAllText(path, future);
                Assert.IsNull(store.Load());
                Assert.IsFalse(store.Write(new PlayerSave()));
                Assert.AreEqual(future, File.ReadAllText(path));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
