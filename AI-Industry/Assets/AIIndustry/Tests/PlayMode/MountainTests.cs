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
    /// <summary>Partir à la montagne, s'y repérer, et livrer un PC à un habitant.</summary>
    public class MountainTests : GameSceneTest
    {
        private void Send(IGameCommand command) => Game.Gateway.Send(command);

        private IEnumerator Open(PlayerSave save)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            save.hardware.format = 1;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
        }

        private static PlayerSave Rich(Premises premises, int version) =>
            new PlayerSave { moneyCents = 500000000, experience = 60 * 21 * 20, premises = (int)premises, lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = version } } };

        private IEnumerator OpenApp(string id)
        {
            if (!Device("ordinateur").State.IsRunning) Device("ordinateur").Interact(Game.Gateway);
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>($"icone-{id}"));
            yield return Frames(4);
        }

        private IEnumerator WaitForMove(Premises premises)
        {
            float limit = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < limit)
            {
                yield return null;
                GameBootstrap current = Object.FindFirstObjectByType<GameBootstrap>();
                if (current != null && current.Game != null && current.Game.Space.Premises == premises) break;
            }
            FindGame();
            Assert.AreEqual(premises, Game.Space.Premises);
            yield return Frames(30);
        }

        [UnityTest]
        public IEnumerator On_part_a_la_montagne_avec_argent_vehicules_avatar_et_animaux_seulement()
        {
            yield return Open(Rich(Premises.DataCenter, 20));
            Assert.AreEqual(Region.Town, Game.Region.Region);
            Send(new BuyVehicleCommand("voiture"));
            Send(new CallPetCommand(PetCatalog.All[0].Id));
            Send(new OrderCommand("boitier-compact"));
            Money before = Profile.Wallet.Balance;
            int pets = Profile.Pets.Owned.Count;

            yield return OpenApp("region");
            Assert.AreEqual("La montagne", Text("region-nom"));
            Click(Root.Q<Button>("region-partir"));
            Assert.AreEqual(Premises.DataCenter, Profile.Progress.Premises, "Il faut confirmer.");
            Click(Root.Q<Button>("region-confirmer"));
            yield return WaitForMove(Premises.SmallChalet);

            Assert.AreEqual(Region.Mountain, Game.Region.Region);
            Assert.AreEqual(1, Object.FindObjectsByType<RegionView>(FindObjectsSortMode.None).Count(region => region == Game.Region));
            Assert.AreEqual(8, Game.Customers.Count, "Les huit clients du village.");
            Assert.AreEqual(1, Profile.Garage.Vehicles.Count);
            Assert.AreEqual(pets, Profile.Pets.Owned.Count);
            Assert.AreEqual(0, Profile.Hardware.Items.Count);
            Assert.AreEqual(0, Profile.Lab.Model?.Version ?? 0);
            Assert.IsTrue(Profile.Wallet.Balance <= before - RegionCatalog.Get(Region.Mountain).Price + Money.FromEuros(100), "Le chalet est payé.");
            Assert.IsTrue(Profile.Wallet.Balance > Money.FromEuros(2500000), "Le reste de l'argent est gardé.");
            Assert.IsTrue(Game.Space.Contains(Player.position));

            yield return OpenApp("region");
            Assert.AreEqual("Les îles", Text("region-nom"), "La suite du voyage est annoncée.");
            Assert.IsFalse(Root.Q<Button>("region-partir").enabledSelf, "Il faut d'abord finir la montagne.");
        }

        [UnityTest]
        public IEnumerator Chaque_logement_de_montagne_a_une_prise_visible_pour_chaque_PC()
        {
            foreach (Premises premises in new[] { Premises.SmallChalet, Premises.LargeChalet, Premises.Refuge, Premises.Observatory })
            {
                yield return Open(Rich(premises, 20));
                Assert.AreEqual(premises, Game.Space.Premises);
                Assert.IsTrue(Game.Space.Contains(Player.position), $"{premises} : on arrive à l'intérieur.");
                Physics.SyncTransforms();
                SocketView[] sockets = Game.Space.GetComponentsInChildren<SocketView>(true);
                Assert.AreEqual(sockets.Length, sockets.Select(socket => socket.SocketId).Distinct().Count(), "Deux prises portent le même nom.");
                foreach (SocketView socket in sockets.Where(socket => socket.gameObject.activeInHierarchy))
                {
                    Vector3 plug = socket.PlugPoint.position, away = socket.PlugPoint.parent.rotation * Vector3.back;
                    yield return StandAndLookAt(new Vector3(plug.x, Game.Space.FloorUnder(plug), plug.z) + away * 0.9f, socket.GetComponent<Collider>().bounds.center);
                    Assert.IsTrue(Physics.Raycast(Head.position, Head.forward, out RaycastHit hit, 2.5f, ~(1 << 2)), socket.SocketId);
                    Assert.AreSame(socket, hit.collider.GetComponentInParent<SocketView>(), $"{premises} : {socket.SocketId} est cachée par {hit.collider.name}.");
                }
            }
        }

        /// <summary>Le maillage d'origine : celui de la scène est fondu avec le reste du décor.</summary>
        private static Vector3[] RoadPoints(string lane) =>
            Directory.GetFiles("Assets/AIIndustry/Art/Maillages", "Decor_*.asset").SelectMany(UnityEditor.AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().First(mesh => mesh.name == "Montagne_" + lane).vertices;

        [UnityTest]
        public IEnumerator La_route_descend_sans_obstacle_jusqu_au_village()
        {
            yield return Open(Rich(Premises.SmallChalet, 1));
            Transform[] lanes = Game.Region.GetComponentsInChildren<Transform>(true).Concat(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                .Where(item => item.name.StartsWith("Chaussee_")).Distinct().OrderBy(item => int.Parse(item.name.Substring(9))).ToArray();
            Assert.Greater(lanes.Length, 3);
            Physics.SyncTransforms();
            Vector3? last = null;
            int start = 0;
            float top = float.MinValue, bottom = float.MaxValue;
            foreach (Transform lane in lanes)
            {
                Vector3[] points = RoadPoints(lane.name);
                for (int row = 0; row + 3 < points.Length; row += 4)
                {
                    Vector3 center = lane.TransformPoint((points[row] + points[row + 3]) / 2f);
                    top = Mathf.Max(top, center.y);
                    bottom = Mathf.Min(bottom, center.y);
                    Assert.IsTrue(Physics.Raycast(center + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 4f, ~(1 << 2)), $"Pas de sol en {center}");
                    Assert.Less(Mathf.Abs(ground.point.y - center.y), 0.35f, $"Le sol n'est pas à la hauteur de la route en {center}.");
                    Vector3 here = center + Vector3.up * 1.4f;
                    Vector3 across = (points[row + 3] - points[row]).normalized;
                    foreach (Vector3 side in new[] { across, -across })
                        if (start++ > 12) Assert.IsTrue(Physics.Raycast(here, lane.TransformDirection(side), 14f, 1 << 2), $"Rien ne retient le joueur au bord de la route en {here}.");
                    if (last.HasValue && (here - last.Value).sqrMagnitude > 0.01f && Physics.SphereCast(last.Value, 1f, (here - last.Value).normalized, out RaycastHit wall, (here - last.Value).magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        Assert.Fail($"{wall.collider.name} barre la route en {here}.");
                    last = here;
                }
            }
            Assert.Greater(top - bottom, 45f, "On descend vraiment dans la vallée.");
        }

        [UnityTest]
        public IEnumerator On_livre_un_PC_a_un_habitant()
        {
            PlayerSave save = Rich(Premises.SmallChalet, 1);
            // Un PC meilleur que tout ce qu'un débutant peut acheter : il convient à n'importe quelle première commande.
            foreach (string part in ProductKit.All.First(kit => kit.Id == "atelier").ProductIds) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Stored });
            save.experience = 0;
            yield return Open(save);
            Time.timeScale = 20f;
            yield return new WaitUntil(() => Profile.Orders.All.Count > 0);
            Time.timeScale = 1f;
            yield return OpenApp("clients");
            IReadOnlyPcOrder order = Profile.Orders.All[0];
            string customer = order.Customer.Id;
            CustomerView door = Game.Customers.First(item => item.CustomerId == customer);
            Assert.IsFalse(door.IsWaiting);
            Click(Root.Q<Button>($"commande-accepter-{customer}"));
            yield return Frames(3);
            Assert.IsTrue(door.IsWaiting, "Le faisceau signale la porte.");

            Click(Root.Q<Button>($"commande-carte-{customer}"));
            yield return Frames(4);
            Assert.AreEqual("La montagne", Text("carte-region"));
            Assert.IsNotNull(Root.Q(className: "repere--client"), "Le client est sur la carte.");
            Click(Root.Q<Button>("carte-plus"));
            for (int i = 0; i < 4 && !Game.Player.Input.GameplayEnabled; i++) yield return Tap(Keys.escapeKey);
            yield return Frames(10);

            IReadOnlyComputer computer = null;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem item = Profile.Hardware.Items.FirstOrDefault(candidate => candidate.Place == ItemPlace.Stored && candidate.Product.Category == category);
                if (item == null) continue;
                Send(new TakeItemCommand(item.Id));
                if (category == ComponentCategory.Case)
                {
                    Send(new PlaceHeldCommand(Game.Space.ToPlacement(new Vector3(0f, 0f, 0f), 0f)));
                    computer = Profile.Hardware.Computers.Last();
                }
                else Send(new InstallHeldCommand(computer!.Id));
            }
            for (int i = 0; i < 8 && computer!.Build.NextCable != null; i++) Send(new ConnectCableCommand(computer.Id));
            Assert.AreEqual(RejectionReason.None, order.Check(computer!.Build), "Ce PC convient à la première commande.");
            Send(new LiftComputerCommand(computer.Id));
            Assert.IsTrue(computer.IsCarried);
            yield return null;
            Transform hands = Game.Player.GetComponentInChildren<HeldItemView>(true).CarryPoint;
            Assert.IsNotEmpty(hands.GetComponentsInChildren<ProductModel>(true), "Le PC est dans les mains.");

            Money before = Profile.Wallet.Balance, reward = order.Reward;
            Vector3 front = door.transform.position;
            yield return StandAndLookAt(front - door.transform.forward * 1.5f + Vector3.down * 0.9f, door.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreEqual("Livrer le PC", Game.Player.Interactor.Target?.ActionText, $"depuis {Player.position} vers {door.GetComponentInChildren<Collider>().bounds}");
            yield return Tap(Keys.eKey);
            Assert.AreEqual(1, Profile.Orders.Delivered);
            Assert.AreEqual(0, Profile.Hardware.Computers.Count);
            yield return null;
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            Assert.IsEmpty(hands.GetComponentsInChildren<ProductModel>(true), "Le client garde le PC : il ne reste rien dans les mains.");
            Assert.AreEqual(before.Cents + reward.Cents * 1.2, Profile.Wallet.Balance.Cents, 200, "Livré vite et intact : 20 % de pourboire.");
            Assert.IsFalse(door.IsWaiting);
        }
    }
}
