using System.Collections;
using System.Collections.Generic;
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
        private MachineView Machine => Game.Space.Machines.All.First();
        private IReadOnlyComputer Pc => Profile.Hardware.Computers.FirstOrDefault();
        private IReadOnlyComputerBuild Computer => Pc?.Build;

        /// <summary>Fixe au PC la pièce tenue. Un câble y laisse son autre bout en main : on le branche à la prise la plus proche.</summary>
        private void Install()
        {
            Send(new InstallHeldCommand(Pc.Id));
            if (Profile.Hardware.Hands == HandsContent.CableEnd) Send(new PlugEndCommand());
        }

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
                else Install();
                Assert.AreEqual(ItemPlace.Installed, item.Place, item.Product.Name);
            }
            for (int i = 0; i < 3; i++) if (Computer.NextCable != null) Send(new ConnectCableCommand(Pc.Id));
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
            Assert.IsNotNull(Computer?.Installed(ComponentCategory.Case), "Posé par terre, le boîtier devient le PC à monter.");
            yield return Frames(3);
            Assert.Less(Vector3.Dot(Machine.Slot(ComponentCategory.Case).transform.forward, Vector3.up), -0.99f, "Il est couché, ouvert vers le plafond.");

            foreach (ComponentCategory category in ComputerBuild.BuildOrder.Skip(1))
            {
                IReadOnlyHardwareItem part = Profile.Hardware.Items.FirstOrDefault(item => item.Product.Category == category);
                if (part == null) continue;
                if (ComputerBuild.IsCord(category)) while (Computer.NextCable != null)
                {
                    yield return UseObject(Machine, NearSpot);
                    yield return Until(() => !Machine.IsMoving, "Le câble se branche.");
                    Assert.AreEqual(SoundId.Fiche, Game.Sounds.LastPlayed);
                }
                Send(new OpenBoxCommand(part.Id));
                yield return UseObject(Machine, NearSpot);
                Assert.IsNotNull(Computer.Installed(category), $"{category} devrait être monté.");
                if (!ComputerBuild.IsCord(category)) Assert.IsTrue(Machine.IsMoving, $"{category} arrive en mouvement.");
                yield return Until(() => !Machine.IsMoving, "La pièce se pose.");
                if (!ComputerBuild.IsCord(category)) continue;
                Assert.AreEqual(HandsContent.CableEnd, Profile.Hardware.Hands, "L'autre bout du câble reste en main.");
                bool power = category == ComponentCategory.PowerCord;
                SocketView socket = Game.Space.Socket(power ? "prise-nord" : "box-internet");
                yield return UseObject(socket, power ? new Vector3(-0.55f, 0f, 0.85f) : new Vector3(0.42f, 0f, -0.9f));
                Assert.AreEqual(socket.SocketId, Computer.PluggedInto(category), "On le branche soi-même.");
                yield return Until(() => !Machine.IsMoving, "La fiche entre dans la prise.");
                Assert.AreEqual(SoundId.Fiche, Game.Sounds.LastPlayed);
            }
            Assert.IsEmpty(Computer.FindFaults());
            yield return Until(() => Machine.IsClosed, "Complet, il se referme.");
            yield return Until(() => Machine.Slot(ComponentCategory.Case).transform.up.y > 0.999f, "Son film décollé, il se relève.");
            yield return UseObject(Machine, NearSpot);
            Assert.IsTrue(Computer.IsRunning);
            Assert.Greater(Machine.Slot(ComponentCategory.Case).transform.up.y, 0.99f, "Terminé, il est debout.");

            // Un PC monté calcule tout seul : il n'a pas de bureau, seulement une fiche.
            yield return UseObject(Machine, NearSpot);
            Assert.IsFalse(Computer.IsRunning, "On l'éteint sans passer par sa fiche.");
            Assert.AreEqual("Examiner", Machine.SecondaryText);
            yield return Tap(Keys.fKey);
            Assert.IsFalse(Has("bureau", "bureau--visible"));
            Assert.IsTrue(Has("fiche-pc", "fiche-pc--visible"));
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
                else Install();
            }
            Send(new TakeItemCommand(IdOf("reseau-2")));
            Install();
            CollectionAssert.Contains(Notifications, "Aucune prise à portée de ce câble. Rapprochez le PC ou prenez un câble plus long.");
            Assert.IsNull(Computer.PluggedInto(ComponentCategory.NetworkCable));
        }

        [UnityTest]
        public IEnumerator Le_boitier_ne_sort_jamais_de_lui_meme()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            yield return Frames(200);
            Game.Space.Machines.Active = Machine;
            Game.Screens.Open(GameScreen.ComputerSheet);
            Click(Root.Q<Button>("fiche-Memory"));
            Assert.IsNotNull(Root.Q("retirer-Memory"));
            Click(Root.Q<Button>("fiche-Case"));
            Assert.IsNull(Root.Q("retirer-Memory"));
            Assert.IsNull(Root.Q("retirer-Case"), "Le boîtier est le PC : on ne l'enlève pas de lui-même.");
            Assert.AreEqual(DisplayStyle.None, Root.Q("fiche-ranger").resolvedStyle.display, "On ne range pas un PC monté.");
            Click(Root.Q<Button>("fiche-fermer"));
            yield return Until(() => Game.Player.ViewCamera.enabled, "La vue revient au joueur.");

            foreach (ComponentCategory category in ComputerBuild.BuildOrder.Reverse().Where(category => category != ComponentCategory.Case && Computer.Installed(category) != null).ToArray())
            {
                Send(new RemoveComponentCommand(Pc.Id, category));
                Send(new StoreHeldCommand());
            }
            Game.Screens.Open(GameScreen.ComputerSheet);
            yield return Frames(30);
            Assert.IsNull(Root.Q("retirer-Case"));
            Assert.IsFalse(Game.Player.ViewCamera.enabled);
            Click(Root.Q<Button>("fiche-ranger"));
            yield return Frames(5);
            Assert.AreEqual(0, Profile.Hardware.Computers.Count, "Vide, il est rangé au dépôt.");
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            Assert.IsTrue(Game.Player.ViewCamera.enabled, "Le PC n'est plus là : le joueur retrouve sa vue.");
            Assert.IsFalse(Has("fiche-pc", "fiche-pc--visible"));
        }

        [UnityTest]
        public IEnumerator La_fiche_montre_chaque_piece_en_3D_et_regle_lecran_du_watercooling()
        {
            string[] parts = ProductKit.All[0].ProductIds.Where(id => Product(id).Category != ComponentCategory.Cooler).Append("watercooling-240-neige").ToArray();
            Give(ItemPlace.Stored, parts);
            yield return ReopenGame();
            BuildFromStorage();
            yield return Frames(200);
            Assert.IsNotNull(Machine.Screen);
            Assert.IsNotNull(Machine.Screen.GetComponent<MeshFilter>().sharedMesh, "L'écran a une forme : on le voit.");
            Assert.IsFalse(Machine.Screen.IsLit, "Éteint, son écran est noir.");
            Game.Space.Machines.Active = Machine;
            Game.Screens.Open(GameScreen.ComputerSheet);
            yield return Frames(20);
            Assert.AreEqual("watercooling-240-neige", Game.PartStudio.ProductId);
            Assert.IsTrue(Machine.Screen.IsLit);
            Assert.AreEqual($"{Pc.Temperature:0}°", Machine.Screen.Value);
            Click(Root.Q<Button>("ecran-Compute"));
            Click(Root.Q<Button>("teinte-Pink"));
            Assert.AreEqual(ScreenFace.Compute, Pc.ScreenFace);
            Assert.AreEqual(ScreenTint.Pink, Pc.ScreenTint);
            Assert.AreEqual("Écran : puissance", Text("fiche-ecran-nom"));
            yield return Frames(20);
            Assert.AreEqual(Computer.Compute.ToString(), Machine.Screen.Value);
            foreach (ScreenFace face in System.Enum.GetValues(typeof(ScreenFace)))
            {
                Click(Root.Q<Button>("ecran-" + face));
                yield return Frames(10);
            }
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                Click(Root.Q<Button>("fiche-" + category));
                yield return Frames(2);
                Assert.AreEqual(Computer.Installed(category)?.Product.Id, Game.PartStudio.ProductId, category.ToString());
            }
            Assert.AreEqual(DisplayStyle.None, Root.Q("fiche-ecran").resolvedStyle.display);
            Click(Root.Q<Button>("fiche-fermer"));
            Assert.IsNull(Game.PartStudio.ProductId, "Le studio s'éteint avec la fiche.");
        }

        [UnityTest]
        public IEnumerator Le_montage_montre_la_pate_le_tournevis_et_le_film()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.ToArray());
            yield return ReopenGame();
            bool sawFilm = false;
            void WatchFilm()
            {
                if (!Machine.Film.IsPeeling) return;
                sawFilm = true;
                Assert.Less(Machine.Slot(ComponentCategory.Case).transform.up.y, 0.5f, "Le PC attend, couché.");
            }
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem item = Profile.Hardware.Items.FirstOrDefault(candidate => candidate.Product.Category == category);
                if (item == null) continue;
                Send(new TakeItemCommand(item.Id));
                if (category == ComponentCategory.Case)
                {
                    PutDown(Spot);
                    yield return Frames(5);
                    continue;
                }
                Install();
                PartSlot slot = Machine.Slot(category);
                bool hasScrews = slot.Model.Point("Vis1") != null, sawPaste = false, sawDriver = false;
                yield return Until(() =>
                {
                    sawPaste |= slot.Tools != null && slot.Tools.HasPaste;
                    sawDriver |= slot.Tools != null && slot.Tools.IsScrewing;
                    WatchFilm();
                    return !Machine.IsMoving;
                }, $"{category} se pose.");
                Assert.AreEqual(category == ComponentCategory.Cooler, sawPaste, $"Pâte thermique, {category}");
                Assert.AreEqual(hasScrews, sawDriver, $"Tournevis, {category}");
                Assert.IsTrue(slot.Tools == null || !slot.Tools.IsScrewing && !slot.Tools.HasPaste, "Les outils sont rangés.");
            }
            for (int i = 0; i < 3; i++) if (Computer.NextCable != null) Send(new ConnectCableCommand(Pc.Id));
            yield return Until(() => { WatchFilm(); return sawFilm; }, "On décolle le film du panneau neuf.");
            yield return Until(() => Machine.Slot(ComponentCategory.Case).transform.up.y > 0.99f, "Puis il se relève.");
            Assert.IsFalse(Machine.Film.isActiveAndEnabled);
        }

        [UnityTest]
        public IEnumerator Un_PC_se_vend_sur_La_Bonne_Puce()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            yield return Frames(200);
            int id = Pc.Id;
            if (!Device("ordinateur").State.IsRunning) Device("ordinateur").Interact(Game.Gateway);
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>("icone-occasion"));
            yield return Frames(3);
            Click(Root.Q<Button>($"occasion-pc-{id}"));
            Click(Root.Q<Button>("occasion-tarif-0"));
            Click(Root.Q<Button>("occasion-publier"));
            Assert.AreEqual(1, Profile.Market.Listings.Count, "L'annonce est en ligne.");
            Assert.IsNotNull(Root.Q("occasion-attente"));

            Time.captureDeltaTime = 0.1f;
            for (int i = 0; i < 10 * 240 && Profile.Market.Listings[0].Offers.Count == 0; i++) yield return null;
            Assert.IsNotEmpty(Profile.Market.Listings[0].Offers, "Un acheteur écrit.");
            IReadOnlyOffer offer = Profile.Market.Listings[0].Offers[0];
            Money before = Profile.Wallet.Balance;
            Click(Root.Q<Button>($"occasion-vendre-{offer.Id}"));
            yield return Frames(5);
            Assert.AreEqual(0, Profile.Market.Listings.Count);
            Assert.AreEqual(0, Profile.Hardware.Computers.Count(computer => computer.Id == id), "Le PC est parti avec son acheteur.");
            Assert.IsTrue(Profile.Wallet.Balance >= before + offer.Amount, "L'argent est là.");
        }

        [UnityTest]
        public IEnumerator La_fiche_arrete_demonte_et_deplace_le_PC()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.Append("cordon-5").Append("reseau-5").ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            Send(new ToggleComputerCommand(Pc.Id));
            Assert.IsTrue(Computer.IsRunning);
            yield return Frames(200);
            yield return StandAndLookAt(NearSpot, Machine.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreSame(Machine, Game.Player.Interactor.Target);
            yield return Tap(Keys.fKey);
            Assert.IsTrue(Has("fiche-pc", "fiche-pc--visible"));
            Assert.AreEqual("En marche", Text("fiche-etat"));
            Click(Root.Q<Button>("fiche-Memory"));
            Assert.IsNull(Root.Q("retirer-Memory"), "On ne démonte pas un PC allumé.");
            Click(Root.Q<Button>("fiche-demarrer"));
            Assert.AreEqual("Prêt à démarrer", Text("fiche-etat"));

            Click(Root.Q<Button>("retirer-Memory"));
            Assert.AreEqual(ComponentCategory.Memory, Profile.Hardware.Held?.Product.Category, "La pièce démontée est dans la main.");
            Assert.IsFalse(Has("fiche-pc", "fiche-pc--visible"));
            yield return Until(() => Game.Player.ViewCamera.enabled, "La vue revient au joueur.");
            Install();

            Game.Screens.Open(GameScreen.ComputerSheet);
            Click(Root.Q<Button>("fiche-deplacer"));
            Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
            Assert.IsNotNull(Computer.PluggedInto(ComponentCategory.PowerCord), "Porté tout près, il reste branché.");
            yield return Until(() => Game.Player.ViewCamera.enabled, "La vue revient au joueur.");
            PutDown(new Vector3(0.1f, 0f, 0.7f));
            Assert.IsEmpty(Computer.FindFaults());
            yield return Frames(150);
            Bounds box = Machine.Slot(ComponentCategory.Case).Model.GetComponent<BoxCollider>().bounds;
            box.Expand(-0.02f);
            foreach (ComponentCategory cord in new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable })
            {
                System.Collections.Generic.IReadOnlyList<Vector3> points = Machine.Cord(cord).Points;
                for (int i = 2; i < points.Count - 1; i++) Assert.IsFalse(box.Contains(points[i]) || box.Contains((points[i] + points[i + 1]) / 2f), $"{cord} traverse le boîtier au point {i}.");
            }
            yield return AssertCordsAtRest();
        }

        /// <summary>Posés, les câbles ne bougent plus d'un millimètre et ne sont pris dans aucun meuble.</summary>
        private IEnumerator AssertCordsAtRest()
        {
            var cords = new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable }.Select(Machine.Cord).ToArray();
            yield return Until(() => Machine.IsStanding, "Le PC se redresse.");
            yield return Until(() => cords.All(cord => cord.IsAtRest), "Les câbles se posent.");
            Vector3[][] before = cords.Select(cord => cord.Points.ToArray()).ToArray();
            yield return Frames(90);
            for (int i = 0; i < cords.Length; i++)
            {
                CollectionAssert.AreEqual(before[i], cords[i].Points, "Un câble posé bouge encore.");
                for (int n = 3; n < before[i].Length - 3; n++)
                    foreach (Collider near in Physics.OverlapSphere(before[i][n], 0.0005f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        Assert.IsFalse(near is BoxCollider, $"Câble {i}, point {n} sur {before[i].Length} dans {near.name} ({near.transform.parent?.name})");
            }
        }

        /// <summary>Tous les points d'un câble restent au-dessus du sol du local.</summary>
        private void AssertAboveFloor(CordView cord, string when)
        {
            Assert.Greater(cord.Points.Count, 0, when);
            foreach (Vector3 point in cord.Points) Assert.Greater(point.y, Game.Space.transform.position.y, $"Un câble traverse le sol {when}.");
        }

        [UnityTest]
        public IEnumerator Les_cables_suivent_le_PC_porte_puis_se_debranchent_trop_loin()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.Append("cordon-3").Append("reseau-10").ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            Send(new ToggleComputerCommand(Pc.Id));
            Assert.IsTrue(Computer.IsRunning, string.Join(" ", Computer.FindFaults()) + string.Join(" / ", Notifications));
            yield return Frames(120);
            CordView power = Machine.Cord(ComponentCategory.PowerCord);
            AssertAboveFloor(power, "au repos");
            yield return StandAndLookAt(NearSpot, Machine.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreEqual("Déplacer", Text("invite-troisieme-action"));
            yield return Tap(Keys.rKey);
            Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
            Assert.IsTrue(Computer.IsRunning, "On le porte sans l'arrêter. " + string.Join(" / ", Notifications));
            for (int step = 0; step < 6; step++)
            {
                yield return StandAndLookAt(new Vector3(0.2f - step * 0.12f, 0f, 0.3f), new Vector3(-0.4f, 0.4f, 1.4f));
                yield return Frames(8);
                AssertAboveFloor(power, "pendant le trajet");
                Transform outlet = Machine.Slot(ComponentCategory.PowerSupply).Model.Point("Secteur");
                Assert.Less(Vector3.Distance(outlet.position, power.Points[0]), 0.02f, "Le câble tient au PC.");
                Assert.Less(Vector3.Distance(Game.Space.Socket("prise-nord").PlugPoint.position, power.Points[power.Points.Count - 1]), 0.02f, "Et à la prise.");
            }
            Assert.AreEqual("prise-nord", Computer.PluggedInto(ComponentCategory.PowerCord));
            yield return StandAndLookAt(new Vector3(-0.9f, 0f, -1.2f), new Vector3(-0.9f, 1.2f, -5f));
            yield return Frames(5);
            Assert.IsNull(Computer.PluggedInto(ComponentCategory.PowerCord), "À plus de trois mètres, la fiche sort.");
            Assert.IsNotNull(Computer.PluggedInto(ComponentCategory.NetworkCable), "Le câble de dix mètres tient.");
            Assert.IsFalse(Computer.IsRunning);
            CollectionAssert.Contains(Notifications, "Le câble est trop court : il est sorti de sa prise.");
            yield return Frames(90);
            AssertAboveFloor(power, "débranché");
        }

        [UnityTest]
        public IEnumerator Une_multiprise_se_pose_se_branche_au_mur_et_recoit_le_PC()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.Append("cordon-5").Append("reseau-5").Append("multiprise-4").ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            yield return Frames(60);
            SocketView wall = Game.Space.Socket(Computer.PluggedInto(ComponentCategory.PowerCord));
            Game.Gateway.Send(new TakeCableEndCommand(Profile.Hardware.Computers[0].Id, ComponentCategory.PowerCord));
            Game.Gateway.Send(new DropCableEndCommand());
            IReadOnlyHardwareItem item = Profile.Hardware.Items.First(part => part.Product.Id == "multiprise-4");
            Game.Gateway.Send(new TakeItemCommand(item.Id));
            Vector3 beside = wall.PlugPoint.position - wall.PlugPoint.forward * 0.45f;
            beside.y = Game.Space.FloorUnder(beside);
            Game.Gateway.Send(new PlaceHeldCommand(Game.Space.ToPlacement(beside, wall.PlugPoint.eulerAngles.y + 180f)));
            Assert.AreEqual(SoundId.Fiche, Game.Sounds.LastPlayed);
            yield return Frames(120);

            var strip = Object.FindFirstObjectByType<PowerStripView>();
            Assert.IsNotNull(strip);
            Assert.AreEqual(wall.SocketId, item.WallSocket);
            Assert.IsTrue(strip.IsPowered);
            Assert.That(strip.Size.y, Is.InRange(0.03f, 0.06f), "Elle est couchée, prises vers le haut.");
            IReadOnlyList<Vector3> cable = strip.Cord.Points;
            Assert.Less(Vector3.Distance(cable[cable.Count - 1], wall.PlugPoint.position), 0.03f, "Son câble arrive à la prise murale.");
            Assert.Less(Vector3.Distance(cable[0], strip.transform.position), 0.3f);
            AssertAboveFloor(strip.Cord, "multiprise");

            // Le PC s'y branche en visant la multiprise.
            Game.Gateway.Send(new TakeCableEndCommand(Profile.Hardware.Computers[0].Id, ComponentCategory.PowerCord));
            yield return StandAndLookAt(beside - wall.PlugPoint.forward * 0.8f, strip.transform.position + Vector3.up * 0.03f);
            Assert.AreSame(strip, Game.Player.Interactor.Target);
            Assert.AreEqual("Brancher", Text("invite-action"));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(strip.SocketId, Computer.PluggedInto(ComponentCategory.PowerCord));
            yield return Frames(90);
            CordView power = Machine.Cord(ComponentCategory.PowerCord);
            Vector3 end = power.Points[power.Points.Count - 1];
            Assert.That(end.y - strip.transform.position.y, Is.InRange(0.02f, 0.09f), "La fiche entre par le dessus.");
            Assert.AreEqual("Débrancher", strip.ActionText);

            Game.Gateway.Send(new TakeItemCommand(item.Id));
            Assert.IsNotNull(item.StripId, "Encore utilisée, elle ne se prend pas.");
        }

        [UnityTest]
        public IEnumerator On_debranche_a_la_prise_et_on_lache_un_cable()
        {
            Give(ItemPlace.Stored, ProductKit.All[0].ProductIds.Append("cordon-5").Append("reseau-5").ToArray());
            yield return ReopenGame();
            BuildFromStorage();
            yield return Frames(60);
            SocketView socket = Game.Space.Socket(Computer.PluggedInto(ComponentCategory.PowerCord));
            yield return StandAndLookAt(new Vector3(-0.55f, 0f, 0.85f), socket.PlugPoint.position);
            Assert.AreSame(socket, Game.Player.Interactor.Target);
            Assert.AreEqual("Débrancher", Text("invite-action"));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.CableEnd, Profile.Hardware.Hands);
            yield return ReadGauges();
            StringAssert.StartsWith("Câble d'alimentation, encore", Text("en-main-texte"));
            yield return StandAndLookAt(new Vector3(-0.55f, 0f, 0.6f), new Vector3(-0.55f, 2f, -1.5f));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands, "Sans prise en vue, on le lâche.");
            yield return Frames(120);
            AssertAboveFloor(Machine.Cord(ComponentCategory.PowerCord), "lâché");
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
                foreach (ComponentCategory category in ComputerBuild.BuildOrder.Skip(1).Where(category => Computer.Installed(category) != null && category != ComponentCategory.Cables))
                {
                    Bounds part = BoundsOf(Machine.Slot(category).Model);
                    Assert.IsTrue(box.Contains(part.min) && box.Contains(part.max), $"{kit.Name} : {category} dépasse du boîtier. {part.min} {part.max} hors de {box.min} {box.max}");
                }
            }
        }

        [UnityTest]
        public IEnumerator Chaque_piece_se_tient_en_main_et_se_pose_par_terre()
        {
            ProductDefinition[] products = ProductCatalog.All.Where(product => product.Category != ComponentCategory.Case).ToArray();
            const int batch = 12; // l'armoire n'a pas la place pour tout le catalogue
            for (int start = 0; start < products.Length; start += batch)
            {
                Give(ItemPlace.Stored, products.Skip(start).Take(batch).Select(product => product.Id).ToArray());
                yield return ReopenGame();
                foreach (ProductDefinition product in products.Skip(start).Take(batch))
                {
                    int id = IdOf(product.Id);
                    Send(new TakeItemCommand(id));
                    yield return null;
                    Assert.IsTrue(Object.FindObjectsByType<ProductModel>(FindObjectsSortMode.None).Any(model => model.ProductId == product.Id), $"{product.Name} devrait se voir en main.");
                    PutDown(Spot);
                    yield return null;
                    Assert.AreEqual(ItemPlace.Loose, Profile.Hardware.Items.First(item => item.Id == id).Place, product.Name);
                    Send(new TakeItemCommand(id));
                    Send(new StoreHeldCommand());
                    Send(new ReturnProductCommand(id));
                    Assert.IsFalse(Profile.Hardware.Items.Any(item => item.Id == id), $"{product.Name} devrait être rendu.");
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
