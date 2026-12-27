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
    /// <summary>Le parcours du joueur dans la vraie scène : acheter, porter, poser, ouvrir, monter, brancher, démarrer, jeter.</summary>
    public class HardwareSceneTests : GameSceneTest
    {
        private static readonly Vector3 NearDesk = new Vector3(0.95f, 0f, -0.45f);
        private static readonly Vector3 NearWardrobe = new Vector3(1.1f, 0f, -0.6f);
        private static readonly Vector3 NearSpot = new Vector3(0.2f, 0f, 0.1f), Spot = new Vector3(0.3f, 0f, 1.05f);

        private static T Find<T>() where T : Component => Object.FindFirstObjectByType<T>();
        private static ComputerScreenView Screen(string path) => GameObject.Find(path).GetComponent<ComputerScreenView>();
        private MachineView Machine => Game.Space.Machine;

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

        private void Send(IGameCommand command) => Game.Gateway.Send(command);

        /// <summary>Pose sans viser, pour préparer une situation.</summary>
        private void PutDown(Vector3 position, float yaw = 0f)
        {
            Send(new PlaceHeldCommand(Game.Space.ToPlacement(position, yaw)));
        }

        private RoomItemView View(System.Func<RoomItemView, bool> match) =>
            Object.FindObjectsByType<RoomItemView>(FindObjectsSortMode.None).First(view => view.gameObject.activeInHierarchy && match(view));

        private static ProductDefinition Product(string id) => ProductCatalog.TryGet(id, out ProductDefinition product) ? product : null;

        private int IdOf(string product) => Profile.Hardware.Items.First(item => item.Product.Id == product).Id;

        /// <summary>Monte tout ce qui est rangé dans l'armoire, comme le ferait le joueur pièce par pièce.</summary>
        private void BuildFromStorage()
        {
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem item = Profile.Hardware.Items.FirstOrDefault(candidate => candidate.Product.Category == category);
                if (item == null) continue;
                Send(new TakeItemCommand(item.Id));
                if (category == ComponentCategory.Case) PutDown(Spot);
                else Send(new InstallHeldCommand());
                Assert.AreEqual(ItemPlace.Installed, item.Place, item.Product.Name);
            }
            for (int i = 0; i < 3; i++) if (Profile.Hardware.Computer.NextCable != null) Send(new ConnectCableCommand());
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
            yield return StandAndLookAt(new Vector3(box.x, 0f, box.z + 0.9f), box);
            Assert.AreEqual("Ramasser", Text("invite-action"));
            yield return Tap(Keys.eKey);
            Assert.IsFalse(Profile.Hardware.Items.Any(item => item.Place == ItemPlace.Parcel));
            Assert.AreEqual(HandsContent.Parcels, Profile.Hardware.Hands);
        }

        /// <summary>Écrit une partie avec ce matériel. « place » vaut pour tous les produits.</summary>
        private void Give(ItemPlace place, params string[] products)
        {
            Object.DestroyImmediate(Find<AutoSave>());
            var save = new PlayerSave { moneyCents = 100000, experience = 60 * 13 * 12 };
            for (int i = 0; i < products.Length; i++) save.hardware.items.Add(new ItemSave { product = products[i], place = (int)place, slot = i });
            save.hardware.format = 1;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
        }

        /// <summary>Les mesures affichées sont relues cinq fois par seconde, en temps réel.</summary>
        private static IEnumerator ReadGauges()
        {
            float end = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Du_premier_achat_au_PC_qui_demarre()
        {
            yield return OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Click(Root.Q<Button>("kit-recup"));
            Click(Root.Q<Button>("panier-ajouter-cables"));
            Click(Root.Q<Button>("panier-commander"));
            Assert.AreEqual(Text("argent"), Text("boutique-solde"));
            Assert.IsNull(Root.Q("panier-commander"), "Le panier se vide une fois la commande passée.");
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("bureau", "bureau--visible"));
            Assert.IsFalse(Has("pause", "voile--visible"));
            yield return CollectParcels();
            Assert.AreEqual(9, Profile.Hardware.CarriedCount);
            yield return ReadGauges();
            Assert.AreEqual("9 cartons", Text("en-main-texte"));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(9, Profile.Hardware.CarriedCount, "Dehors, on ne pose rien.");

            // Un premier carton est posé en visant le sol, les autres ensuite.
            yield return StandAndLookAt(new Vector3(0.5f, 0f, 0.5f), new Vector3(0.1f, 0f, -0.5f));
            Assert.AreEqual(PlacementState.Valid, Game.Player.Placement.State);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(8, Profile.Hardware.CarriedCount);
            for (int i = 1; i < 9; i++) PutDown(new Vector3(-0.15f + 0.42f * (i % 3), 0f, -0.35f - 0.4f * (i / 3)));
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            yield return Frames(30);

            string box = Profile.Hardware.Items.First(item => item.Product.Category == ComponentCategory.Case).Product.Id;
            RoomItemView carton = View(view => view.DisplayName == Product(box).Name);
            yield return UseObject(carton, new Vector3(0.75f, 0f, 0.35f));
            Assert.AreEqual(box, Profile.Hardware.Held?.Product.Id, "Ouvrir un carton met son contenu en main.");
            yield return StandAndLookAt(NearSpot, Spot);
            Assert.AreEqual(PlacementState.Valid, Game.Player.Placement.State);
            yield return Tap(Keys.eKey);
            Assert.IsNotNull(Profile.Hardware.Computer.Installed(ComponentCategory.Case), "Posé par terre, le boîtier devient le PC à monter.");
            yield return Frames(3);
            Assert.Less(Vector3.Dot(Machine.Slot(ComponentCategory.Case).transform.forward, Vector3.up), -0.99f, "Il est couché, ouvert vers le plafond.");

            foreach (ComponentCategory category in ComputerBuild.BuildOrder.Skip(1))
            {
                IReadOnlyHardwareItem part = Profile.Hardware.Items.FirstOrDefault(item => item.Product.Category == category);
                if (part == null) continue;
                if (ComputerBuild.IsCord(category)) while (Profile.Hardware.Computer.NextCable != null)
                {
                    yield return UseObject(Machine, NearSpot);
                    yield return Until(() => !Machine.IsMoving, "Le câble se branche.");
                    Assert.AreEqual(SoundId.Brancher, Game.Sounds.LastPlayed);
                }
                Send(new OpenBoxCommand(part.Id));
                yield return UseObject(Machine, NearSpot);
                Assert.IsNotNull(Profile.Hardware.Computer.Installed(category), $"{category} devrait être monté.");
                Assert.IsTrue(Machine.IsMoving, $"{category} arrive en mouvement.");
                yield return Until(() => !Machine.IsMoving, "La pièce se pose.");
            }
            Assert.IsEmpty(Profile.Hardware.Computer.FindFaults());
            yield return Until(() => Machine.IsClosed, "Complet, il se referme.");
            yield return Frames(70);
            yield return UseObject(Machine, NearSpot);
            Assert.IsTrue(Profile.Hardware.Computer.IsRunning);
            Assert.Greater(Machine.Slot(ComponentCategory.Case).transform.up.y, 0.99f, "Terminé, il est debout.");

            // Dès qu'il est en marche, il s'utilise comme un ordinateur.
            yield return UseObject(Machine, NearSpot);
            Assert.IsTrue(Has("bureau", "bureau--visible"));
            Assert.AreEqual("Votre PC", Root.Q<Label>(className: "taches__machine").text);
        }

        [UnityTest]
        public IEnumerator Les_cartons_vides_se_plient_et_se_jettent_ensemble()
        {
            Give(ItemPlace.Carried, "stockage-128", "stockage-256", "memoire-ddr4-8");
            yield return ReopenGame();
            for (int i = 0; i < 3; i++) PutDown(new Vector3(-0.1f + 0.45f * i, 0f, -0.4f));
            foreach (string product in new[] { "stockage-128", "stockage-256", "memoire-ddr4-8" })
            {
                Send(new OpenBoxCommand(IdOf(product)));
                Send(new StoreHeldCommand());
            }
            Assert.AreEqual(3, Profile.Hardware.EmptyBoxes.Count);
            for (int i = 0; i < 3; i++)
            {
                yield return Frames(3);
                RoomItemView box = View(view => view.ActionText == "Plier" && view.GetComponentInChildren<Collider>().enabled);
                Vector3 place = box.transform.position;
                yield return UseObject(box, new Vector3(place.x, 0f, place.z + 0.8f));
                Assert.AreEqual(i + 1, Profile.Hardware.EmptyBoxes.Count(item => item.IsCarried));
            }
            yield return ReadGauges();
            Assert.AreEqual("3 cartons pliés", Text("en-main-texte"));
            var bin = Find<TrashView>();
            yield return UseObject(bin, bin.transform.position + new Vector3(0f, 0f, -0.95f));
            Assert.IsEmpty(Profile.Hardware.EmptyBoxes);
            CollectionAssert.Contains(Notifications, "Cartons recyclés.");
        }

        [UnityTest]
        public IEnumerator Trop_loin_dune_prise_le_cable_est_refuse()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.Append("cordon-2").Append("reseau-2").ToArray());
            yield return ReopenGame();
            foreach (string product in ProductKit.All[0].ProductIds.OrderBy(id => System.Array.IndexOf(ComputerBuild.BuildOrder.ToArray(), Product(id).Category)))
            {
                Send(new TakeItemCommand(IdOf(product)));
                if (Product(product).Category == ComponentCategory.Case) PutDown(Spot);
                else Send(new InstallHeldCommand());
            }
            Send(new TakeItemCommand(IdOf("reseau-2")));
            Send(new InstallHeldCommand());
            CollectionAssert.Contains(Notifications, "Aucune prise à portée de ce câble. Rapprochez le PC ou prenez un câble plus long.");
            Assert.IsNull(Profile.Hardware.Computer.PluggedInto(ComponentCategory.NetworkCable));
        }

        [UnityTest]
        public IEnumerator La_fiche_arrete_demonte_et_deplace_le_PC()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.Append("cordon-5").Append("reseau-5").ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            Send(new ToggleComputerCommand());
            Assert.IsTrue(Profile.Hardware.Computer.IsRunning);
            yield return Frames(200);
            yield return StandAndLookAt(NearSpot, Machine.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreSame(Machine, Game.Player.Interactor.Target);
            yield return Tap(Keys.fKey);
            Assert.IsTrue(Has("fiche-pc", "fiche-pc--visible"));
            Assert.AreEqual("En marche", Text("fiche-etat"));
            Assert.IsNull(Root.Q("retirer-Memory"), "On ne démonte pas un PC allumé.");
            Click(Root.Q<Button>("fiche-demarrer"));
            Assert.AreEqual("Prêt à démarrer", Text("fiche-etat"));

            Click(Root.Q<Button>("retirer-Memory"));
            Assert.AreEqual(ComponentCategory.Memory, Profile.Hardware.Held?.Product.Category, "La pièce démontée est dans la main.");
            Assert.IsFalse(Has("fiche-pc", "fiche-pc--visible"));
            yield return Until(() => Game.Player.ViewCamera.enabled, "La vue revient au joueur.");
            Send(new InstallHeldCommand());

            Game.Screens.Open(GameScreen.ComputerSheet);
            Click(Root.Q<Button>("fiche-deplacer"));
            Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
            Assert.IsNull(Profile.Hardware.Computer.PluggedInto(ComponentCategory.PowerCord), "Soulever le PC le débranche.");
            yield return Until(() => Game.Player.ViewCamera.enabled, "La vue revient au joueur.");
            PutDown(new Vector3(0.1f, 0f, 0.7f));
            Send(new PlugComputerCommand());
            Send(new PlugComputerCommand());
            Assert.IsEmpty(Profile.Hardware.Computer.FindFaults());
        }

        /// <summary>Le modèle 3D de chaque produit doit tomber en place, dans le boîtier et sur la bonne pièce.</summary>
        [UnityTest]
        public IEnumerator Chaque_modele_se_pose_dans_les_limites_du_boitier()
        {
            foreach (ProductKit kit in ProductKit.All)
            {
                Give(ItemPlace.Stored, kit.ProductIds.ToArray());
                yield return ReopenGame();
                BuildFromStorage();
                yield return Until(() => !Machine.IsMoving, "Tout est en place.", 2000);
                Bounds box = BoundsOf(Machine.Slot(ComponentCategory.Case).Model);
                box.Expand(new Vector3(0.012f, 0.012f, 0.012f));
                foreach (ComponentCategory category in ComputerBuild.BuildOrder.Skip(1).Where(category => Profile.Hardware.Computer.Installed(category) != null && category != ComponentCategory.Cables))
                {
                    Bounds part = BoundsOf(Machine.Slot(category).Model);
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
        public IEnumerator Larmoire_range_rend_et_rembourse()
        {
            Give(ItemPlace.Held, "memoire-ddr4-8");
            yield return ReopenGame();
            yield return UseObject(Find<StorageView>(), NearWardrobe);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands, "Une pièce en main s'y range.");
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("rangement", "voile--visible"));
            Assert.AreEqual("1 sur 40", Text("rangement-nombre"));
            int memory = IdOf("memoire-ddr4-8");
            Click(Root.Q<Button>($"prendre-{memory}"));
            Assert.IsFalse(Has("rangement", "voile--visible"));
            Assert.AreEqual(memory, Profile.Hardware.Held?.Id);
            Send(new StoreHeldCommand());
            Game.Screens.Open(GameScreen.Storage);
            Click(Root.Q<Button>($"renvoyer-{memory}"));
            Assert.AreEqual("1 029 €", Text("argent").Replace('\u202F', ' '));
            Click(Root.Q<Button>("rangement-fermer"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
        }

        [UnityTest]
        public IEnumerator Tous_les_emplacements_de_colis_sont_accessibles()
        {
            Give(ItemPlace.Parcel, Enumerable.Repeat("stockage-256", PlayerHardware.ParcelSlots).ToArray());
            yield return ReopenGame();
            foreach (ParcelView parcel in Object.FindObjectsByType<ParcelView>(FindObjectsSortMode.None))
            {
                Vector3 box = parcel.GetComponentInChildren<Collider>().bounds.center;
                yield return StandAndLookAt(new Vector3(box.x, 0f, box.z + 0.8f), box);
                Assert.AreSame(parcel, Game.Player.Interactor.Target);
                Assert.AreEqual($"les {PlayerHardware.ParcelSlots} colis", Text("invite-objet"));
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
