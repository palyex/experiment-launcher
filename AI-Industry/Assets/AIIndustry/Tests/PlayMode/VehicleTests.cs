using System.Collections;
using System.IO;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>Véhicules, conduite et magasin de vêtements dans la vraie scène, avec un clavier simulé.</summary>
    public class VehicleTests : GameSceneTest
    {
        private VehicleView Mine => Game.Vehicles.Mine;

        private void GetRich()
        {
            Game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(200000)));
            for (int i = 0; i < 9; i++) Game.Gateway.Send(new DebugLevelUpCommand());
        }

        /// <summary>Marche jusqu'à la portière et monte.</summary>
        private IEnumerator Climb()
        {
            yield return Frames(10); // la souris est ignorée juste après la fermeture d'un menu
            yield return StandAndLookAt(Mine.transform.TransformPoint(-1.9f, 0.05f, 0f), Mine.Box.bounds.center);
            Assert.AreSame(Mine, Game.Player.Interactor.Target, $"{Player.position} regarde {Head.forward} vers {Mine.Box.bounds}, jeu {Game.Player.Input.GameplayEnabled}");
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Game.Player.Driver.IsDriving);
        }

        /// <summary>Se met derrière le véhicule et vise un point donné dans son repère.</summary>
        private IEnumerator LookInTrunk(Vector3 at, float behind = 1.1f)
        {
            float back = Mine.Box.center.z - Mine.Box.size.z / 2f - behind;
            yield return StandAndLookAt(Mine.transform.TransformPoint(0f, 0.05f, back), Mine.transform.TransformPoint(at));
        }

        [UnityTest]
        public IEnumerator On_ouvre_le_coffre_on_y_pose_ses_cartons_et_on_les_reprend()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            Game.Gateway.Send(new OrderCommand("boitier-compact"));
            for (int i = 0; i < 1800 && Profile.Hardware.Items.All(item => item.Place != ItemPlace.Parcel); i++) yield return null;
            Game.Gateway.Send(new PickUpParcelsCommand());
            Assert.AreEqual(HandsContent.Parcels, Profile.Hardware.Hands);
            int carried = Profile.Hardware.CarriedCount;
            var floor = new Vector3(0.1f, 0.52f, -1.45f);

            // Fermé : la première touche ouvre le hayon, elle ne pose rien.
            yield return LookInTrunk(new Vector3(0f, 0.9f, -1.9f));
            Assert.AreSame(Mine.Trunk, Game.Player.Interactor.Target);
            Assert.AreEqual("Ouvrir", Game.Player.Interactor.Target.ActionText);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Mine.Trunk.IsOpen);
            Assert.AreEqual(HandsContent.Parcels, Profile.Hardware.Hands);
            yield return Frames(60);

            // Ouvert : on pose là où l'on regarde, et cela se voit.
            yield return LookInTrunk(floor);
            Assert.AreEqual("Poser", Game.Player.Interactor.Target.ActionText);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            Assert.AreEqual(carried, Profile.Hardware.LoadedSpace);
            yield return Frames(90);
            Assert.AreEqual(carried, Mine.Trunk.Loads.Count);
            foreach (LoadedView load in Mine.Trunk.Loads)
            {
                Assert.IsTrue(load.IsStill, load.DisplayName + " est posé.");
                Assert.IsNotEmpty(load.GetComponentsInChildren<Renderer>(), "On le voit.");
                Assert.Less(Mathf.Abs(load.transform.localPosition.x) + load.Room.x / 2f, 0.58f, "Il tient dans la largeur.");
            }
            Assert.IsFalse(Game.Player.Driver.IsDriving);

            // Il suit la voiture, coffre fermé.
            LoadedView box = Mine.Trunk.Loads.First();
            Vector3 place = Mine.transform.InverseTransformPoint(box.transform.position);
            Mine.SetDriven(true);
            Assert.IsFalse(Mine.Trunk.IsOpen, "Le hayon se ferme quand on part.");
            for (int i = 0; i < 60; i++)
            {
                Mine.Drive(Profile, new Vector2(0.4f, 1f), false, 1f / 60f);
                yield return null;
            }
            Assert.Greater(Mine.Speed, 1f);
            Assert.Less(Vector3.Distance(Mine.transform.InverseTransformPoint(box.transform.position), place), 0.12f, "Le chargement reste en place.");
            Mine.SetDriven(false);
            Mine.PlaceAt(Game.Space.ParkingSpot.position, Game.Space.ParkingSpot.eulerAngles.y);

            // On rouvre et on reprend.
            yield return LookInTrunk(new Vector3(0f, 0.9f, -1.9f));
            yield return Tap(Keys.eKey);
            yield return Frames(60);
            yield return LookInTrunk(Mine.transform.InverseTransformPoint(box.transform.position) + Vector3.up * box.Room.y * 0.7f);
            Assert.AreEqual("Prendre", Game.Player.Interactor.Target.ActionText);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.Parcels, Profile.Hardware.Hands);
            Assert.AreEqual(carried - 1, Profile.Hardware.LoadedSpace);
            yield return Frames(3);
            Assert.AreEqual(carried - 1, Mine.Trunk.Loads.Count);
        }

        [UnityTest]
        public IEnumerator Chaque_vehicule_porte_tout_ce_qu_il_annonce_et_rend_les_pc()
        {
            yield return BuildAndCarryPc();
            GetRich();
            int id = Profile.Hardware.Computers[0].Id;
            foreach (string vehicle in new[] { "quad", "voiture", "camion" })
            {
                Game.Gateway.Send(new BuyVehicleCommand(vehicle));
                Game.Gateway.Send(new CallVehicleCommand(vehicle));
                yield return Frames(4);
                Assert.AreEqual(vehicle, Mine.VehicleId);
                Send(new LoadVehicleCommand());
                yield return Frames(90);
                LoadedView load = Mine.Trunk.Loads.Single();
                MachineView machine = Game.Space.Machines.Find(id);
                Renderer seen = load.GetComponentsInChildren<Renderer>().FirstOrDefault(item => item.enabled && item.gameObject.activeInHierarchy);
                Assert.IsNotNull(seen, "Le vrai PC est dans le coffre : " + vehicle);
                Bounds inside = Mine.Box.bounds;
                inside.Expand(new Vector3(0.1f, 1.5f, 0.1f));
                Assert.IsTrue(inside.Contains(seen.bounds.center), $"{vehicle} : {seen.bounds.center} hors de {inside}");
                Send(new UnloadComputerCommand(id));
                yield return Frames(3);
                Assert.AreEqual(0, Mine.Trunk.Loads.Count);
                Assert.IsNotNull(machine);
                Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
                Assert.IsNotEmpty(Game.Player.HeldItem.CarryPoint.GetComponentsInChildren<Renderer>(), "Il est revenu dans les bras.");
                Game.Gateway.Send(new StoreVehicleCommand());
                yield return Frames(2);
            }
        }

        [UnityTest]
        public IEnumerator Au_volant_on_voit_par_les_yeux_du_conducteur()
        {
            GetRich();
            foreach (string id in new[] { "voiture", "camion", "quad" })
            {
                Game.Preferences.DrivesInside = false;
                Game.Gateway.Send(new BuyVehicleCommand(id));
                Game.Gateway.Send(new CallVehicleCommand(id));
                yield return Frames(3);
                Game.Player.Driver.Enter(Mine);
                yield return Frames(4);
                Assert.IsFalse(Game.Player.Driver.IsInside);
                Assert.Greater(Vector3.Distance(Head.position, Mine.Eye.position), 2.5f, "D'abord derrière.");
                yield return Tap(Keys.vKey);
                yield return Frames(3);
                Assert.IsTrue(Game.Player.Driver.IsInside, id);
                Assert.Less(Vector3.Distance(Head.position, Mine.Eye.position), 0.12f, id);
                Assert.Greater(Vector3.Dot(Head.forward, Mine.transform.forward), 0.95f);
                Assert.IsTrue(Has("hud", "hud--conduite"));

                // Les mains tiennent le volant, qui tourne avec les roues ; les compteurs suivent.
                var driver = Mine.Seat.GetComponentInChildren<AvatarView>();
                Assert.IsNotNull(driver);
                Assert.AreEqual(Vector3.zero, driver.Skull.localScale, "On ne voit pas l'intérieur de sa tête.");
                Assert.AreEqual(0f, Mine.Steering, 0.5f, "Les roues sont droites au départ : " + id);
                Quaternion straight = Mine.Grips[0].parent.localRotation;
                Press(Keys.wKey);
                Press(Keys.dKey);
                yield return Frames(80);
                Release(Keys.dKey);
                yield return null;
                Release(Keys.wKey);
                Assert.Greater(Quaternion.Angle(straight, Mine.Grips[0].parent.localRotation), 8f, $"Le volant tourne : {id}, roues {Mine.Steering:0.0}°, {Mine.Speed:0.0} m/s, en {Mine.transform.position}, conduit {Game.Player.Driver.IsDriving}");
                foreach (Transform grip in Mine.Grips) Assert.Less(Vector3.Distance(grip.position, Mine.Seat.position), 1.6f);
                Dashboard board = Mine.GetComponentInChildren<Dashboard>();
                Assert.IsTrue(board.IsLit);
                Assert.Greater(int.Parse(board.Speed), 3, "Le compteur du tableau de bord marche.");
                Assert.Greater(Mine.Rpm, 0.12f);

                yield return Tap(Keys.vKey);
                yield return Frames(2);
                Assert.IsFalse(Game.Player.Driver.IsInside);
                Assert.AreEqual(Vector3.one, driver.Skull.localScale);
                Game.Player.Driver.Exit();
                yield return Frames(2);
                Assert.IsFalse(board.IsLit, "Contact coupé.");
                Game.Gateway.Send(new StoreVehicleCommand());
                yield return Frames(2);
            }
        }

        [UnityTest]
        public IEnumerator La_voiture_a_du_poids_elle_freine_elle_glisse_et_change_de_vitesse()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            yield return Frames(3);
            var start = new Vector3(-40f, -0.17f, -14.9f);
            const float step = 1f / 60f;
            Mine.PlaceAt(start, 90f);
            var gears = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 260; i++)
            {
                Mine.Drive(Profile, Vector2.up, false, step);
                gears.Add(Mine.GearName);
            }
            Assert.Greater(gears.Count, 3, "Les rapports passent : " + string.Join(", ", gears));
            float fast = Mine.Speed;
            Assert.Greater(fast, 9f);
            Assert.Less(Mathf.Abs(Mine.Slip), 0.05f, "Tout droit, elle ne glisse pas.");

            // Lâcher la pédale ralentit doucement ; freiner arrête en une distance crédible.
            for (int i = 0; i < 30; i++) Mine.Drive(Profile, Vector2.zero, false, step);
            Assert.Less(Mine.Speed, fast);
            Assert.Greater(Mine.Speed, fast * 0.8f);
            float before = Mine.transform.position.x, speed = Mine.Speed;
            for (int i = 0; i < 400 && Mine.Speed > 0.01f; i++) Mine.Drive(Profile, Vector2.down, false, step);
            float distance = Mine.transform.position.x - before;
            Assert.Greater(distance, speed * speed / 30f, "Pas d'arrêt net.");
            Assert.Less(distance, speed * speed / 8f);

            // Frein à main dans un virage : l'arrière décroche, puis les pneus reprennent.
            Mine.PlaceAt(start, 90f);
            for (int i = 0; i < 220; i++) Mine.Drive(Profile, Vector2.up, false, step);
            float most = 0f;
            for (int i = 0; i < 35; i++)
            {
                Mine.Drive(Profile, new Vector2(1f, 0f), true, step);
                most = Mathf.Max(most, Mathf.Abs(Mine.Slip));
            }
            Assert.Greater(most, 1.4f, "Elle dérape.");
            for (int i = 0; i < 90; i++) Mine.Drive(Profile, Vector2.zero, false, step);
            Assert.Less(Mathf.Abs(Mine.Slip), 0.1f, "Elle se rattrape.");
        }

        [UnityTest]
        public IEnumerator On_achete_une_voiture_sur_l_ordinateur_et_on_la_conduit()
        {
            GetRich();
            yield return OpenApp("vehicules");
            Click(Root.Q<Button>("vehicule-voiture"));
            yield return Frames(2);
            Click(Root.Q<Button>("vehicule-acheter"));
            yield return Frames(3);
            Assert.AreEqual("voiture", Profile.Garage.Out.Definition.Id);
            Assert.IsNotNull(Mine, "Elle attend dehors.");
            Vector3 spot = Game.Space.ParkingSpot.position;
            Assert.Less(Vector3.Distance(Mine.transform.position, spot), 0.1f);

            // Une couleur s'essaie avant de s'acheter.
            Money before = Profile.Wallet.Balance;
            Click(Root.Q<Button>("option-peinture-rouge"));
            yield return Frames(2);
            Assert.AreEqual(before, Profile.Wallet.Balance);
            Click(Root.Q<Button>("vehicule-poser"));
            yield return Frames(2);
            Assert.AreEqual("peinture-rouge", Profile.Garage.Out.Current(VehicleSlot.Paint).Id);
            Click(Root.Q<Button>("garage-Upgrades"));
            yield return Frames(2);
            Click(Root.Q<Button>("ameliorer-Engine"));
            yield return Frames(2);
            Assert.AreEqual(1, Profile.Garage.Out.Level(VehiclePart.Engine));
            yield return Tap(Keys.escapeKey);

            yield return Climb();
            Assert.IsTrue(Has("hud", "hud--conduite"));
            Vector3 start = Mine.transform.position;
            Press(Keys.wKey);
            yield return Frames(70);
            Release(Keys.wKey);
            Assert.Greater(Vector3.Distance(Mine.transform.position, start), 1.5f, "Elle avance.");
            Assert.Greater(Mine.Speed, 1.5f);
            Assert.Less(Mine.transform.position.y, 0.05f, "Elle reste au sol.");
            Assert.Greater(int.Parse(Text("conduite-vitesse")), 3, "Le compteur suit.");
            Press(Keys.spaceKey);
            yield return Frames(90);
            Release(Keys.spaceKey);
            Assert.AreEqual(0f, Mine.Speed, 0.01f, "Le frein à main l'arrête.");

            yield return Tap(Keys.eKey);
            Assert.IsFalse(Game.Player.Driver.IsDriving);
            yield return Frames(30);
            Assert.Less(Vector3.Distance(Player.position, Mine.transform.position), 3f);
            Assert.Less(Player.position.y, 0.2f);
            Assert.AreEqual(1.64f, Head.localPosition.y, 0.01f, "La vue revient dans les yeux.");
            start = Player.position;
            Press(Keys.sKey);
            yield return Frames(20);
            Release(Keys.sKey);
            Assert.Greater(Vector3.Distance(Player.position, start), 0.2f, "On remarche.");

            // La rappeler la ramène devant chez soi.
            Game.Gateway.Send(new CallVehicleCommand("voiture"));
            yield return Frames(2);
            Assert.Less(Vector3.Distance(Mine.transform.position, spot), 0.1f);
        }

        [UnityTest]
        public IEnumerator On_ne_traverse_ni_les_murs_ni_les_limites()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("camion"));
            yield return Frames(2);
            yield return Climb();
            // Droit sur la façade, à pleine vitesse.
            foreach ((Vector3 from, float yaw, string what) in new[] { (new Vector3(-1f, -0.06f, -8.5f), 0f, "sa maison"), (new Vector3(-13.5f, -0.06f, 30f), 180f, "une maison de derrière"), (new Vector3(47f, -0.06f, 5f), 90f, "la clôture de l'est"), (new Vector3(20f, -0.06f, 103f), 0f, "les immeubles du boulevard") })
            {
                Mine.PlaceAt(from, yaw);
                Press(Keys.wKey);
                yield return Frames(200);
                Release(Keys.wKey);
                Vector3 place = Mine.transform.position;
                Assert.Less(Mathf.Abs(Mine.Speed), 1.5f, "Arrêté par " + what);
                Assert.Less(Vector3.Dot(place - from, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward), 19f, "Traverse " + what);
                Assert.Less(place.y, 0.4f, what);
            }
            Game.Gateway.Send(new StoreVehicleCommand());
            yield return Frames(3);
            Assert.IsNull(Mine);
            Assert.IsFalse(Game.Player.Driver.IsDriving, "On descend avant de le ranger.");
        }

        [UnityTest]
        public IEnumerator La_route_mene_au_magasin()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("quad"));
            yield return Frames(2);
            yield return Climb();
            Assert.IsNotNull(Mine.Seat.GetComponentInChildren<AvatarView>(), "On se voit sur le quad.");
            // De bout en bout du trajet, rien ne barre la route.
            Vector3[] way = { new Vector3(4f, 0f, -11.9f), new Vector3(51.5f, 0f, -11.9f), new Vector3(51.5f, 0f, 41f), new Vector3(10f, 0f, 42.5f), new Vector3(11f, 0f, 48.5f) };
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector3 along = way[i + 1] - way[i];
                Quaternion turn = Quaternion.LookRotation(along);
                for (float d = 0f; d < along.magnitude; d += 1f)
                {
                    Vector3 place = way[i] + along.normalized * d;
                    Mine.PlaceAt(place, turn.eulerAngles.y);
                    Physics.SyncTransforms();
                    Collider[] hits = Physics.OverlapBox(Mine.Box.bounds.center, Mine.Box.size / 2f, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(item => item != Mine.Box).ToArray();
                    Assert.IsEmpty(hits.Select(item => item.name), $"Rien au milieu de la route en {place}");
                    Assert.Less(Mathf.Abs(Mine.transform.position.y), 0.3f, $"Un sol plat en {place}");
                }
            }
            yield return Tap(Keys.eKey);
            yield return Frames(10);

            // Le magasin : on entre, on essaie, on achète.
            Vector3 front = Game.Shop.transform.position;
            yield return StandAndLookAt(front + new Vector3(0f, 0.1f, 1.5f), front + new Vector3(0f, 1.5f, 5f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("Fil Rouge", Text("lieu"));
            ScreenInteractable podium = Game.Shop.GetComponentsInChildren<ScreenInteractable>().Single(item => item.DisplayName == "Votre tenue");
            Vector3 target = podium.GetComponent<Collider>().bounds.center;
            yield return StandAndLookAt(new Vector3(target.x, front.y + 0.1f, target.z - 1.7f), target);
            Assert.AreSame(podium, Game.Player.Interactor.Target);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("essayage", "voile--visible"));

            Money before = Profile.Wallet.Balance;
            Click(Root.Q<Button>("tenue-haut-sweat"));
            yield return Frames(2);
            Assert.AreEqual("haut-aucun", Profile.Avatar.Current(AvatarSlot.Top).Id, "Essayer n'achète rien.");
            Assert.AreEqual(3, Game.Shop.Mannequin.ClothesCount, "Le miroir montre le sweat et ses deux manches.");
            Click(Root.Q<Button>("rayon-Hat"));
            yield return Frames(2);
            Click(Root.Q<Button>("tenue-tete-casquette"));
            yield return Frames(2);
            Click(Root.Q<Button>("essayage-acheter"));
            yield return Frames(3);
            Assert.AreEqual("haut-sweat", Profile.Avatar.Current(AvatarSlot.Top).Id);
            Assert.AreEqual("tete-casquette", Profile.Avatar.Current(AvatarSlot.Hat).Id);
            Assert.AreEqual(before - Money.FromEuros(175), Profile.Wallet.Balance);

            // Un essai abandonné ne reste pas sur le mannequin.
            Click(Root.Q<Button>("tenue-tete-aucun"));
            yield return Frames(2);
            Click(Root.Q<Button>("tenue-tete-couronne"));
            yield return Frames(2);
            Assert.AreEqual(4, Game.Shop.Mannequin.ClothesCount);
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("essayage", "voile--visible"));
            Assert.AreEqual(3, Game.Shop.Mannequin.ClothesCount);
        }

        private void Send(IGameCommand command)
        {
            RejectionReason? refused = null;
            void OnRejected(RejectionReason reason) => refused = reason;
            Game.Gateway.CommandRejected += OnRejected;
            Game.Gateway.Send(command);
            Game.Gateway.CommandRejected -= OnRejected;
            Assert.IsNull(refused, command.GetType().Name);
        }

        /// <summary>Un PC complet, fermé, dans les bras.</summary>
        private IEnumerator BuildAndCarryPc()
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 40000000, experience = 60 * 9 * 8 };
            save.hardware.format = 1;
            foreach (string part in ProductKit.All[0].ProductIds) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Stored });
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem item = Profile.Hardware.Items.FirstOrDefault(candidate => candidate.Place == ItemPlace.Stored && candidate.Product.Category == category);
                if (item == null) continue;
                Send(new TakeItemCommand(item.Id));
                if (category == ComponentCategory.Case) Send(new PlaceHeldCommand(Game.Space.ToPlacement(Vector3.zero, 0f)));
                else Send(new InstallHeldCommand(Profile.Hardware.Computers[0].Id));
            }
            IReadOnlyComputer computer = Profile.Hardware.Computers[0];
            for (int i = 0; i < 8 && computer.Build.NextCable != null; i++) Send(new ConnectCableCommand(computer.Id));
            Send(new LiftComputerCommand(computer.Id));
            yield return Frames(5);
            Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
        }

        private IEnumerator OpenApp(string id)
        {
            Game.Screens.Open(GameScreen.Tablet);
            yield return Frames(3);
            Click(Root.Q<Button>("icone-" + id) );
            yield return Frames(3);
            Assert.IsNotNull(Root.Q("fenetre-" + id), "L'application s'ouvre.");
        }
    }
}
