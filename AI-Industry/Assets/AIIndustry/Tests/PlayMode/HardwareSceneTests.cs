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
    /// <summary>Le parcours du joueur dans la vraie scène : acheter, porter, monter, démarrer, entraîner.</summary>
    public class HardwareSceneTests : GameSceneTest
    {
        private static readonly Vector3 NearDesk = new Vector3(0.95f, 0f, -0.45f);
        private static readonly Vector3 NearWardrobe = new Vector3(1.1f, 0f, -0.6f);
        private static readonly Vector3 NearBench = new Vector3(1.18f, 0f, 0.88f);

        private static T Find<T>() where T : Component => Object.FindFirstObjectByType<T>();
        private static ComputerScreenView Screen(string path) => GameObject.Find(path).GetComponent<ComputerScreenView>();
        private WorkbenchView Bench => Game.Space.Workbench;

        /// <summary>Vise un objet, vérifie que c'est bien lui que le joueur atteint, puis l'utilise.</summary>
        private IEnumerator UseObject(Interactable target, Vector3 feet)
        {
            yield return StandAndLookAt(feet, target.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreSame(target, Game.Player.Interactor.Target, $"Le joueur devrait viser « {target.DisplayName} ».");
            yield return Tap(Keys.eKey);
        }

        private IEnumerator OpenDesktop()
        {
            if (!Device("ordinateur").State.IsRunning) yield return Use("ordinateur", NearDesk);
            yield return UseObject(Screen("Bureau/Ecran"), NearDesk);
            Assert.IsTrue(Has("bureau", "bureau--visible"));
        }

        private IEnumerator OpenBench()
        {
            yield return StandAndLookAt(NearBench, GameObject.Find("Etabli/Plateau").GetComponent<Collider>().bounds.center);
            Assert.AreSame(Bench, Game.Player.Interactor.Target);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("montage", "montage--visible"));
        }

        private IEnumerator Until(System.Func<bool> condition, string message, int frames = 700)
        {
            for (int i = 0; i < frames && !condition(); i++) yield return null;
            Assert.IsTrue(condition(), message);
        }

        private IEnumerator CollectParcels()
        {
            yield return Until(() => Profile.Hardware.Items.All(item => item.Place != ItemPlace.InTransit), "Tout devrait être livré.");
            ParcelView parcel = Object.FindObjectsByType<ParcelView>(FindObjectsSortMode.None).First(view => view.GetComponentInChildren<Collider>() != null);
            Vector3 box = parcel.GetComponentInChildren<Collider>().bounds.center;
            yield return StandAndLookAt(new Vector3(box.x, 0f, box.z + 0.8f), box);
            Assert.AreEqual("Ramasser", Text("invite-action"));
            yield return Tap(Keys.eKey);
            Assert.IsFalse(Profile.Hardware.Items.Any(item => item.Place == ItemPlace.Parcel));
            Assert.IsNotEmpty(Text("en-main"));
        }

        /// <summary>Écrit une partie avec ce matériel. « place » vaut pour tous les produits.</summary>
        private void Give(ItemPlace place, params string[] products)
        {
            Object.DestroyImmediate(Find<AutoSave>());
            var save = new PlayerSave { moneyCents = 100000, experience = 60 * 13 * 12 };
            for (int i = 0; i < products.Length; i++) save.hardware.items.Add(new ItemSave { product = products[i], place = (int)place, slot = i });
            save.hardware.cables = 3;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
        }

        [UnityTest]
        public IEnumerator Du_premier_achat_au_PC_qui_demarre()
        {
            yield return OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Click(Root.Q<Button>("kit-recup"));
            Assert.AreEqual("100 €", Text("panier-total"));
            Click(Root.Q<Button>("panier-commander"));
            Assert.AreEqual("400 €", Text("argent"));
            Assert.AreEqual("400 €", Text("boutique-solde"));
            Assert.IsNull(Root.Q("panier-commander"), "Le panier se vide une fois la commande passée.");
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("bureau", "bureau--visible"));
            Assert.IsFalse(Has("pause", "voile--visible"));
            yield return CollectParcels();
            Assert.AreEqual(7, Profile.Hardware.CarriedCount);

            yield return OpenBench();
            Assert.AreEqual(0, Profile.Hardware.CarriedCount, "Ouvrir l'établi déballe les colis.");
            Assert.IsFalse(Game.Player.ViewCamera.enabled, "La vue de montage remplace celle du joueur.");
            foreach (ComponentCategory category in ComputerBuild.BuildOrder.Take(7))
            {
                Button card = Root.Q("montage-cartes").Query<Button>(className: "carte").ToList().Single();
                Click(card);
                Assert.IsNotNull(Profile.Hardware.Computer.Installed(category), $"{category} devrait être monté.");
                Assert.IsTrue(Bench.IsMoving, "La pièce arrive en mouvement.");
                yield return Until(() => !Bench.IsMoving, "La pièce se pose.");
                Assert.IsNotNull(Bench.Slot(category).Model);
            }
            Assert.AreEqual("En montage", Text("fiche-etat"));
            for (int i = 0; i < 2; i++)
            {
                Click(Root.Q<Button>("montage-brancher"));
                yield return Until(() => !Bench.IsMoving, "Le câble se branche.");
                Assert.AreEqual(SoundId.Brancher, Game.Sounds.LastPlayed);
            }
            Assert.AreEqual("Prêt à démarrer", Text("fiche-etat"));
            Click(Root.Q<Button>("montage-demarrer"));
            Assert.IsTrue(Profile.Hardware.Computer.IsRunning);
            Assert.AreEqual("En marche", Text("fiche-etat"));

            Click(Root.Q<Button>("montage-utiliser"));
            Assert.IsTrue(Has("bureau", "bureau--visible"));
            Assert.IsFalse(Has("montage", "montage--visible"));

            // Dès qu'il est en marche, il s'utilise comme un ordinateur.
            yield return Tap(Keys.escapeKey);
            yield return Until(() => Game.Player.ViewCamera.enabled, "La vue revient au joueur.");
            yield return UseObject(Screen("Etabli/Ecran_Controle"), NearBench);
            Assert.IsTrue(Has("bureau", "bureau--visible"));
        }

        [UnityTest]
        public IEnumerator Le_montage_automatique_monte_tout_puis_chaque_piece_se_retire()
        {
            Give(ItemPlace.Stored, ProductKit.All[3].ProductIds.Append("cables-corail").ToArray());
            string json = File.ReadAllText(SavePath).Replace("\"hasBuilt\":false", "\"hasBuilt\":true");
            File.WriteAllText(SavePath, json);
            yield return ReopenGame();
            yield return OpenBench();
            Click(Root.Q<Button>("montage-auto"));
            yield return Until(() => Profile.Hardware.Computer.FindFaults().Count == 0 && !Bench.IsMoving, "Tout devrait se monter seul.", 6000);
            Assert.IsNotNull(Profile.Hardware.Computer.Installed(ComponentCategory.Cables));
            foreach (ComponentCategory category in ComputerBuild.BuildOrder.Reverse())
            {
                Click(Root.Q<Button>($"retirer-{category}"));
                Assert.IsNull(Profile.Hardware.Computer.Installed(category), category.ToString());
            }
            yield return Frames(40);
            Assert.IsNull(Bench.Slot(ComponentCategory.Case).Model);
        }

        /// <summary>Le modèle 3D de chaque produit doit tomber en place, dans le boîtier et sur la bonne pièce.</summary>
        [UnityTest]
        public IEnumerator Chaque_modele_se_pose_dans_les_limites_du_boitier()
        {
            foreach (ProductKit kit in ProductKit.All)
            {
                Give(ItemPlace.Installed, kit.ProductIds.ToArray());
                yield return ReopenGame();
                Bounds box = BoundsOf(Bench.Slot(ComponentCategory.Case).Model);
                box.Expand(new Vector3(0.012f, 0.012f, 0.012f));
                foreach (ComponentCategory category in ComputerBuild.BuildOrder.Skip(1).Where(category => Profile.Hardware.Computer.Installed(category) != null && category != ComponentCategory.Cables))
                {
                    Bounds part = BoundsOf(Bench.Slot(category).Model);
                    Assert.IsTrue(box.Contains(part.min) && box.Contains(part.max), $"{kit.Name} : {category} dépasse du boîtier. {part.min} {part.max} hors de {box.min} {box.max}");
                }
            }
        }

        private static Bounds BoundsOf(ProductModel model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer item in renderers) bounds.Encapsulate(item.bounds);
            return bounds;
        }

        [UnityTest]
        public IEnumerator Larmoire_deballe_les_colis_et_rembourse()
        {
            Give(ItemPlace.Carried, "stockage-256", "memoire-ddr4-8");
            yield return ReopenGame();
            yield return UseObject(Find<StorageView>(), NearWardrobe);
            Assert.AreEqual(0, Profile.Hardware.CarriedCount);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("rangement", "voile--visible"));
            Assert.AreEqual("2 sur 40", Text("rangement-nombre"));
            int memory = Profile.Hardware.Items.Single(item => item.Product.Id == "memoire-ddr4-8").Id;
            Click(Root.Q<Button>($"renvoyer-{memory}"));
            Assert.AreEqual("1 029 €", Text("argent").Replace('\u202F', ' '));
            Assert.AreEqual("1 sur 40", Text("rangement-nombre"));
            Click(Root.Q<Button>("rangement-fermer"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
        }

        [UnityTest]
        public IEnumerator Les_neuf_emplacements_de_colis_sont_accessibles()
        {
            Give(ItemPlace.Parcel, Enumerable.Repeat("stockage-256", PlayerHardware.ParcelSlots).ToArray());
            yield return ReopenGame();
            foreach (ParcelView parcel in Object.FindObjectsByType<ParcelView>(FindObjectsSortMode.None))
            {
                Vector3 box = parcel.GetComponentInChildren<Collider>().bounds.center;
                yield return StandAndLookAt(new Vector3(box.x, 0f, box.z + 0.8f), box);
                Assert.AreSame(parcel, Game.Player.Interactor.Target);
                Assert.AreEqual("les 9 colis", Text("invite-objet"));
            }
        }

        [UnityTest]
        public IEnumerator Lecran_eteint_ne_souvre_pas()
        {
            yield return UseObject(Screen("Bureau/Ecran"), NearDesk);
            Assert.IsFalse(Has("bureau", "bureau--visible"));
            CollectionAssert.Contains(Notifications, "L'écran est noir. Allumez l'ordinateur, à droite de l'écran.");
        }

        [UnityTest]
        public IEnumerator La_partie_reprend_apres_fermeture()
        {
            Device("ordinateur").Interact(Game.Gateway);
            Game.Gateway.Send(new OrderCommand("boitier-compact"));
            yield return CollectParcels();
            yield return ReopenGame();
            Assert.AreEqual("455 €", Text("argent"));
            Assert.IsTrue(Device("ordinateur").State.IsRunning);
            Assert.AreEqual(1, Profile.Hardware.CarriedCount);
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
