using System.Collections;
using System.Collections.Generic;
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
    /// <summary>Les îles en vrai : bateau, pontons, livraison d'une île à l'autre, nage et retour en ville.</summary>
    public class IslandsSceneTests : GameSceneTest
    {
        private VehicleView Mine => Game.Vehicles.Mine;

        private IEnumerator Open(Premises premises = Premises.SmallVilla, params string[] customers)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 900000000000, experience = 60 * 21 * 20, premises = (int)premises };
            save.hardware.format = 2;
            foreach (string customer in customers)
            {
                int index = save.hardware.computers.Count;
                save.hardware.computers.Add(new ComputerSave { cables = 3, at = new PlacementSave { x = index * 0.5 - 0.5, z = 0.4 } });
                foreach (string part in ProductKit.Minis[0].ProductIds) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = index });
                save.orders.orders.Add(new OrderSave { customer = customer, compute = 10, memory = 1, rewardCents = 100000000, accepted = true, secondsLeft = OrderCatalog.DeliverySeconds });
            }
            save.orders.random = 7;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
        }

        private void Send(IGameCommand command) => Game.Gateway.Send(command);

        private static IEnumerator Until(System.Func<bool> condition, string message, float seconds = 20f)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !condition() && Time.realtimeSinceStartup < end;) yield return null;
            Assert.IsTrue(condition(), message);
        }

        [UnityTest]
        public IEnumerator Le_bateau_attend_au_ponton_et_prend_la_mer()
        {
            yield return Open();
            Assert.AreEqual(Region.Islands, Game.Region.Region);
            Send(new BuyVehicleCommand("barque"));
            yield return Frames(20);
            Assert.IsTrue(Mine.IsBoat);
            Assert.Less(Vector3.Distance(Mine.transform.position, Game.Space.MooringSpot.position), 1.5f, "Il est amarré derrière la villa.");
            Assert.Greater(SeaView.DepthAt(Mine.transform.position), 0.8f, "Il y a assez d'eau sous la coque.");
            Assert.IsTrue(Mine.TryLand(out Vector3 pier), "On monte depuis le ponton.");
            Assert.Less(Mathf.Abs(pier.y - IslandsPlan.Deck), 0.4f);

            Game.Player.GetComponent<PlayerMotor>().Teleport(pier, 0f);
            yield return Frames(3);
            Game.Player.Driver.Enter(Mine);
            Vector3 start = Mine.transform.position;
            Press(Keys.wKey);
            for (int i = 0; i < 360; i++)
            {
                yield return null;
                Assert.Less(Mathf.Abs(Mine.transform.position.y - SeaView.Level), 0.9f, "Il flotte.");
            }
            Release(Keys.wKey);
            Assert.Greater(Vector3.Distance(start, Mine.transform.position), 18f, "Il quitte le ponton sans rien heurter.");
            Assert.IsFalse(Mine.TryLand(out _), "En pleine mer, on ne descend pas.");
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Game.Player.Driver.IsDriving, "On reste à bord.");
        }

        [UnityTest]
        public IEnumerator On_accoste_et_on_marche_jusqua_la_porte_de_chaque_client()
        {
            yield return Open();
            Send(new BuyVehicleCommand("barque"));
            yield return Frames(5);
            var problems = new List<string>();
            foreach (IslandsPlan.Islet islet in IslandsPlan.Islets)
            {
                CustomerView door = Game.Customers.Single(customer => customer.CustomerId == islet.Customer);
                Vector2 end = islet.Center + islet.Way * (islet.Radius + 8f), side = new Vector2(islet.Way.y, -islet.Way.x);
                // On longe le ponton comme le ferait un joueur : la bonne place est la première où l'on peut poser le pied.
                bool lands = false;
                Vector3 foot = default;
                for (float along = -14f; along <= 26f && !lands; along += 2f)
                    foreach (float off in new[] { 2.6f, -2.6f })
                    {
                        Vector2 at = end + islet.Way * along + side * off;
                        var place = new Vector3(at.x, SeaView.Level, at.y);
                        if (SeaView.DepthAt(place) < 0.7f) continue;
                        Mine.PlaceAt(place, islet.Dock);
                        Physics.SyncTransforms();
                        if (Mine.TryLand(out foot) && Mathf.Abs(foot.y - IslandsPlan.Deck) < 0.4f) { lands = true; break; }
                    }
                if (!lands) { problems.Add($"{islet.Name} : aucun ponton où accoster"); continue; }

                // Puis à pied, tout droit vers la porte.
                yield return StandAndLookAt(foot, door.transform.position + Vector3.up * 1.4f);
                Press(Keys.wKey);
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < 1500 && nearest > 2.2f; i++)
                {
                    yield return null;
                    Vector3 way = door.GetComponent<Collider>().bounds.center - Head.position;
                    nearest = Mathf.Min(nearest, new Vector2(way.x, way.z).magnitude);
                    float turn = Mathf.DeltaAngle(Player.eulerAngles.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                    MoveMouse(new Vector2(Mathf.Clamp(turn, -4f, 4f), 0f) / (0.09f * Game.Preferences.MouseSensitivity));
                }
                Release(Keys.wKey);
                MoveMouse(Vector2.zero);
                yield return null;
                if (nearest > 2.2f) problems.Add($"{islet.Name} : bloqué à {nearest:0.0} m de la porte, en {Player.position}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator On_livre_un_mini_PC_en_bateau_et_le_recu_sort()
        {
            yield return Open(Premises.SmallVilla, "tortues");
            Send(new BuyVehicleCommand("barque"));
            yield return Frames(5);
            IReadOnlyComputer mini = Profile.Hardware.Computers[0];
            Send(new LiftComputerCommand(mini.Id));
            for (int i = 0; i < 60 && !Has("livraison", "livraison--visible"); i++) yield return null;
            Assert.IsTrue(Has("livraison", "livraison--visible"), $"Le PC en main convient, la flèche apparaît. Bandeau de montage : {Has("montage", "montage--visible")}, commande : {Profile.Orders.Find("tortues")?.Check(mini.Build)}");
            Assert.AreEqual("Le refuge des tortues", Text("livraison-nom"));
            Send(new LoadVehicleCommand());
            yield return Frames(40);
            Assert.IsTrue(mini.IsLoaded);
            Assert.IsTrue(Has("livraison", "livraison--visible"));
            Assert.AreEqual("PC intact", Text("livraison-etat"));

            // Un choc à pleine vitesse, puis la livraison.
            Game.Player.GetComponent<PlayerMotor>().Teleport(Mine.transform.position + Vector3.up, 0f);
            yield return null;
            Send(new BoardVehicleCommand(Game.Gateway.LocalPlayer, 0));
            yield return Frames(3);
            Assert.IsTrue(Game.Player.Driver.IsDriving);
            Send(new JoltCargoCommand(Game.Gateway.LocalPlayer, 0.5));
            yield return Frames(8);
            Assert.AreEqual("PC un peu secoué", Text("livraison-etat"));
            Send(new LeaveVehicleCommand());
            yield return Frames(3);

            CustomerView door = Game.Customers.Single(customer => customer.CustomerId == "tortues");
            Assert.IsTrue(door.IsWaiting);
            Send(new UnloadComputerCommand(mini.Id));
            Collider bell = door.GetComponent<Collider>();
            yield return StandAndLookAt(door.transform.position - door.transform.forward * 1.6f + Vector3.up * 0.2f, bell.bounds.center);
            Money before = Profile.Wallet.Balance;
            CustomerRoom room = door.Room;
            Assert.IsFalse(room.IsOpen);
            Assert.AreEqual(InstallStep.Place, room.Step);
            door.Interact(Game.Gateway);
            yield return Until(() => room.IsOpen, "Le client n'ouvre pas.");
            yield return new WaitForSeconds(1.2f);

            // On entre pour de bon : de la terrasse jusqu'au bureau, sans rien heurter.
            Press(Keys.wKey);
            for (int i = 0; i < 900 && room.Desk.transform.InverseTransformPoint(Player.position).z < -1.15f; i++) yield return null;
            Release(Keys.wKey);
            Vector3 seat = room.Desk.transform.InverseTransformPoint(Player.position);
            Assert.Greater(seat.z, -1.3f, $"Bloqué avant le bureau : {seat}");
            Assert.IsTrue(room.Desk.IsAvailable);
            room.Desk.Interact(Game.Gateway);
            yield return Frames(6);
            Assert.AreEqual("tortues", mini.AtCustomer);
            Assert.AreEqual(InstallStep.Connect, room.Step);
            yield return Until(() => Has("livraison", "livraison--visible") && Text("livraison-etat") == "Câbles branchés : 0 sur 3", "Le bandeau ne parle pas des câbles.");
            foreach (InstallCable cable in room.Cables)
            {
                yield return new WaitForSeconds(0.4f);
                yield return StandAndLookAt(Player.position, cable.GetComponent<Collider>().bounds.center);
                yield return Frames(3);
                Assert.AreSame(cable, Game.Player.GetComponent<PlayerInteractor>().Target, "On vise bien ce câble.");
                Assert.IsTrue(cable.IsAvailable);
                cable.Interact(Game.Gateway);
                yield return Frames(3);
                Assert.IsTrue(cable.IsPlugged);
            }
            Assert.AreEqual(InstallStep.Start, room.Step);
            Assert.AreEqual("Aucun signal", room.Screen.Headline);
            room.Desk.Interact(Game.Gateway);
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(InstallStep.Wait, room.Step);
            StringAssert.StartsWith("Installation de", room.Screen.Headline);
            yield return Until(() => room.Step == InstallStep.Done, "L'IA ne s'installe pas.");
            yield return Frames(6);
            Assert.AreEqual("Bonjour Hina", room.Screen.Headline);
            yield return Frames(4);
            Assert.AreEqual(1, Profile.Orders.Delivered);
            Assert.IsTrue(Profile.Wallet.Balance > before);
            Assert.IsTrue(Has("recu", "recu--visible"));
            Assert.AreEqual("Le refuge des tortues", Text("recu-client"));
            // Les étoiles s'allument une à une, au rythme de l'horloge.
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(4, Root.Q("recu").Query(className: "recu__etoile--gagnee").ToList().Count, "Un peu secoué : quatre étoiles.");
            Assert.IsFalse(Has("livraison", "livraison--visible"));
        }

        [UnityTest]
        public IEnumerator On_nage_et_on_revient_sur_la_plage()
        {
            yield return Open();
            Vector3 pier = Game.Space.MooringSpot.position;
            yield return StandAndLookAt(pier + new Vector3(8f, 1f, 6f), Game.Space.transform.position + Vector3.up);
            yield return Frames(120);
            PlayerMotor motor = Game.Player.GetComponent<PlayerMotor>();
            Assert.IsTrue(motor.IsSwimming, "Il flotte au lieu de couler.");
            Assert.Greater(Head.position.y, SeaView.Level, "La tête reste hors de l'eau.");
            Press(Keys.wKey);
            for (int i = 0; i < 1800 && Player.position.y < SeaView.Level; i++) yield return null;
            Release(Keys.wKey);
            Assert.IsFalse(motor.IsSwimming);
            Assert.GreaterOrEqual(Player.position.y, SeaView.Level, "Il ressort sur le sable, au sec.");
        }

        [UnityTest]
        public IEnumerator Le_ferry_ramene_en_ville()
        {
            yield return Open();
            TunnelView ferry = Game.Region.Tunnels.Single();
            Assert.AreEqual(Region.Town, ferry.LeadsTo);
            Vector3 mouth = ferry.transform.position;
            yield return StandAndLookAt(new Vector3(IslandsPlan.Ferry - 14f, 0.2f, IslandsPlan.RoadZ), new Vector3(mouth.x, 1.6f, IslandsPlan.RoadZ));
            Press(Keys.wKey);
            bool isThere = false;
            bool hasSailed = false;
            FerryView boat = ferry.GetComponent<FerryView>();
            for (float limit = Time.realtimeSinceStartup + 75f; !isThere && Time.realtimeSinceStartup < limit;)
            {
                yield return null;
                if (boat != null && boat.IsSailing)
                {
                    hasSailed |= boat.transform.position.x > mouth.x + 12f;
                    Assert.Less(Mathf.Abs(boat.transform.InverseTransformPoint(Player.position).x), 4.4f, "Le joueur part avec le ferry.");
                    Assert.Greater(Player.position.y, -0.5f, "Il ne tombe pas à l'eau.");
                }
                GameBootstrap current = Object.FindFirstObjectByType<GameBootstrap>();
                isThere = current != null && current.Game != null && current.Game.Region.Region == Region.Town;
            }
            Release(Keys.wKey);
            Assert.IsTrue(isThere, isThere ? "" : $"Bloqué en {Player.position}");
            Assert.IsTrue(hasSailed, "Le ferry a pris le large.");
            FindGame();
            yield return Frames(30);
            Assert.AreEqual(Region.Town, Game.Region.Region);
            Assert.AreEqual(Premises.SmallVilla, Profile.Progress.Premises);
        }

        [UnityTest]
        public IEnumerator Chaque_villa_souvre_et_a_sa_place_de_bateau([Values(Premises.SmallVilla, Premises.LargeVilla, Premises.Marina, Premises.LagoonPalace)] Premises premises)
        {
            yield return Open(premises);
            Assert.AreEqual(premises, Game.Space.Premises);
            Assert.IsNotNull(Game.Space.MooringSpot);
            foreach (string id in new[] { "barque", "horsbord", "caboteur" })
            {
                Send(new BuyVehicleCommand(id));
                yield return Frames(15);
                Assert.AreEqual(id, Mine.VehicleId);
                Assert.Greater(SeaView.DepthAt(Mine.transform.position), 0.7f, id);
                Assert.IsTrue(Mine.TryLand(out _), $"On rejoint le ponton depuis « {id} ».");
            }
            Send(new BuyVehicleCommand("voiture"));
            yield return Frames(10);
            Assert.Greater(Mine.transform.position.y, -0.5f, "La voiture se gare dans la rue, pas dans l'eau.");
        }

        /// <summary>Baie fermée, on bute dessus ; ouverte, on sort sur le balcon, et son garde-corps retient.</summary>
        [UnityTest]
        public IEnumerator On_sort_sur_le_balcon_par_la_baie([Values(Premises.SmallChalet, Premises.LargeChalet, Premises.Refuge, Premises.Observatory, Premises.SmallVilla, Premises.LargeVilla, Premises.Marina, Premises.LagoonPalace)] Premises premises)
        {
            yield return Open(premises);
            foreach (string id in premises == Premises.LagoonPalace || premises == Premises.Observatory ? new[] { EnergyCatalog.UpperBayId, EnergyCatalog.TopBayId } : new[] { EnergyCatalog.UpperBayId })
            {
                Transform bay = Device(id).transform, home = Game.Space.transform;
                Vector3 inside = bay.position - home.forward * 0.7f, outside = home.forward;
                Assert.IsTrue(Device(id).State.IsOn, "La baie est ouverte à l'arrivée.");
                Send(new ToggleDeviceCommand(Profile.Id, id));
                yield return new WaitForSeconds(1.4f);
                yield return StandAndLookAt(inside, inside + outside * 3f + Vector3.up * 1.6f);
                Assert.AreEqual(id, Object.FindFirstObjectByType<PlayerInteractor>().Target?.GetComponentInParent<DeviceView>()?.DeviceId, "On vise la vitre pour l'ouvrir.");
                Press(Keys.wKey);
                yield return new WaitForSeconds(1.5f);
                Release(Keys.wKey);
                Assert.Less(Vector3.Dot(Player.position - bay.position, outside), 0.2f, $"{id} : fermée, on ne passe pas.");
                Send(new ToggleDeviceCommand(Profile.Id, id));
                yield return new WaitForSeconds(1.4f);
                Press(Keys.wKey);
                yield return new WaitForSeconds(2.5f);
                Release(Keys.wKey);
                float reach = Vector3.Dot(Player.position - bay.position, outside);
                Assert.That(reach, Is.InRange(1f, 2.6f), $"{id} : ouverte, on sort jusqu'au garde-corps.");
                Assert.AreEqual(bay.position.y, Player.position.y, 0.15f, "On est toujours à l'étage.");
            }
        }

        [UnityTest]
        public IEnumerator La_boutique_vend_les_mini_PC()
        {
            yield return Open();
            Game.Screens.Open(GameScreen.PersonalDesktop);
            yield return Frames(3);
            Click(Root.Q<Button>("icone-boutique"));
            yield return Frames(3);
            Click(Root.Q<Button>("categorie-minis"));
            yield return Frames(2);
            Assert.IsNotNull(Root.Q<Button>("kit-mini-plage"));
            Assert.IsNotNull(Root.Q<Button>("acheter-mini-boitier-galet"));
            Click(Root.Q<Button>("kit-mini-plage"));
            yield return null;
            Assert.AreEqual(ProductKit.Minis[0].ProductIds.Count, Root.Q<ScrollView>("panier").contentContainer.childCount);
        }

        /// <summary>Un PC exclusif arrive branché contre le mur : aucun de ses câbles ne doit grimper au plafond.</summary>
        [UnityTest]
        public IEnumerator Les_cables_des_PC_exclusifs_restent_en_bas([Values("palyex", "jojolebg35120")] string edition)
        {
            yield return Open();
            Send(new ReceiveEditionCommand(edition, 3));
            yield return new WaitForSeconds(1.5f);
            MachineView machine = Game.Space.Machines.All.Last();
            float floor = Game.Space.transform.position.y;
            foreach (ComponentCategory cord in new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable })
            {
                string plugged = Profile.Hardware.Computers.Last().Build.PluggedInto(cord);
                Assert.IsNotNull(plugged, cord.ToString());
                Assert.Less(machine.Cord(cord).Points.Max(point => point.y) - floor, 1f, $"{cord} vers {plugged} : {string.Join(" ", machine.Cord(cord).Points.Select(point => machine.transform.InverseTransformPoint(point).ToString("0.00")))}");
            }
            foreach (Renderer part in machine.GetComponentsInChildren<Renderer>())
                if (!(part is ParticleSystemRenderer)) Assert.Less(part.bounds.max.y - floor, 1.2f, part.name);
        }
    }
}
