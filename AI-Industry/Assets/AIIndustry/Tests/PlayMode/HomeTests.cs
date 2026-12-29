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
    /// <summary>Logements de la 0.18 : vitrines du menuisier, chambre à l'étage, ascenseur, atelier et équipe.</summary>
    public class HomeTests : GameSceneTest
    {
        private void Send(IGameCommand command) => Game.Gateway.Send(command);
        private Vector3 At(float x, float y, float z) => Game.Space.transform.TransformPoint(new Vector3(x, y, z));

        private IEnumerator LiveIn(Premises premises, bool withComputer = false)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 9000000000, experience = 60 * 40 * 39, premises = (int)premises };
            save.hardware.format = 2;
            if (withComputer)
            {
                save.hardware.computers.Add(new ComputerSave { cables = 3 });
                foreach (string part in ProductKit.All[0].ProductIds) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = 0 });
            }
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
            Assert.AreEqual(premises, Game.Space.Premises);
        }

        [UnityTest]
        public IEnumerator Chaque_logement_a_ses_vitrines_a_hauteur_du_joueur([Values] Premises premises)
        {
            yield return LiveIn(premises);
            ShowcaseSpot[] spots = Profile.Showcases.Spots.ToArray();
            Assert.GreaterOrEqual(spots.Length, premises == Premises.Bedroom ? 1 : 2);
            CollectionAssert.AllItemsAreUnique(spots.Select(spot => spot.Id));
            foreach (ShowcaseSpot spot in spots)
            {
                double height = spot.Placement.Y - Game.Space.Layout.FloorAt(spot.Placement.Y);
                Assert.That(height, Is.InRange(0.9, SpaceLayout.MaxHeight), spot.Id);
            }
            Assert.IsTrue(Game.Space.Showcases.All(view => !view.GetComponentsInChildren<Renderer>().Any()), "Rien au mur avant le menuisier.");
        }

        [UnityTest]
        public IEnumerator Emile_pose_la_vitrine_et_lon_y_expose_son_PC()
        {
            yield return LiveIn(Premises.Bedroom, withComputer: true);
            ShowcaseView view = Game.Space.Showcases[0];
            Send(new OrderShowcaseCommand(view.SpotId, ShowcaseFinish.Black, ShowcaseLight.Blue, ShowcaseBack.Felt));
            Time.timeScale = 4f;
            for (int i = 0; i < 1200 && !view.Carpenter.gameObject.activeSelf; i++) yield return null;
            Assert.IsTrue(view.Carpenter.gameObject.activeSelf, "Émile travaille devant le mur.");
            for (int i = 0; i < 1200 && !view.IsInstalled; i++) yield return null;
            Time.timeScale = 1f;
            Assert.IsTrue(view.IsInstalled);
            Assert.IsFalse(view.Carpenter.gameObject.activeSelf, "Il est reparti.");
            yield return Frames(3);

            Vector3 front = view.Doors[0].GetComponent<Collider>().bounds.center, feet = view.transform.TransformPoint(view.transform.InverseTransformPoint(front).x, 0f, -1.25f);
            feet.y = Game.Space.transform.position.y;
            yield return StandAndLookAt(feet, front);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(view.Doors[0].IsOpen, "La vitre s'ouvre.");
            yield return Frames(60);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, view.Doors[0].transform.localRotation), 90f);

            Send(new LiftComputerCommand(Profile.Hardware.Computers[0].Id));
            Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
            yield return Frames(3);
            yield return StandAndLookAt(feet, view.Places[0].GetComponent<Collider>().bounds.center);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands, string.Join(" | ", Notifications));
            Assert.IsNotNull(view.ComputerIn(0), "Le PC est exposé.");
            yield return Frames(5);

            // Il doit tenir tout entier dans la vitrine.
            MachineView machine = Game.Space.Machines.Find(view.ComputerIn(0).Id);
            Assert.AreEqual(view.transform.position.y, machine.Ground.y, 0.03f);
            foreach (MeshRenderer part in machine.GetComponentsInChildren<MeshRenderer>().Where(item => item.enabled && item.GetComponentInParent<ProductModel>() != null))
            {
                Bounds box = part.localBounds;
                foreach (Vector3 corner in new[] { box.min, box.max })
                {
                    float depth = -view.transform.InverseTransformPoint(part.transform.TransformPoint(corner)).z;
                    Assert.That(depth, Is.InRange(0.005f, (float)ShowcaseCatalog.ShelfDepth), $"{part.transform.parent.name}/{part.name} : ni dans le fond, ni à travers la porte.");
                }
            }
        }

        [UnityTest]
        public IEnumerator Lascenseur_dessert_les_trois_niveaux()
        {
            yield return LiveIn(Premises.Observatory);
            ElevatorView lift = Game.Space.Elevator;
            float ground = Game.Space.transform.position.y;
            Vector3 cabin = lift.transform.position;
            yield return StandAndLookAt(new Vector3(cabin.x, ground, cabin.z), new Vector3(cabin.x, ground + 1.6f, cabin.z) + Game.Space.transform.forward);
            foreach (int floor in new[] { 2, 1, 0 })
            {
                lift.Go(floor);
                for (int i = 0; i < 1500 && (lift.Floor != floor || lift.IsMoving || !lift.IsOpen); i++) yield return null;
                yield return Frames(20);
                double height = floor == 2 ? Game.Space.Layout.Top.Height : floor == 1 ? Game.Space.Layout.Upper.Height : 0;
                Assert.AreEqual((float)height, Player.position.y - ground, 0.15f, $"Niveau {floor}.");
            }
        }

        [UnityTest]
        public IEnumerator Le_PC_principal_et_le_lit_sont_a_letage([Values(Premises.SmallChalet, Premises.LargeChalet, Premises.Warehouse, Premises.DataCenter, Premises.Refuge, Premises.Observatory, Premises.SmallVilla, Premises.LargeVilla, Premises.Marina, Premises.LagoonPalace)] Premises premises)
        {
            yield return LiveIn(premises);
            float ground = Game.Space.transform.position.y;
            double home = Game.Space.Layout.Top != null ? Game.Space.Layout.Top.Height : Game.Space.Layout.Upper.Height;
            Assert.AreEqual((float)home, Player.position.y - ground, 0.2f, "On se réveille à l'étage.");
            Assert.Greater(Device("ordinateur").transform.position.y - ground, (float)home);
        }

        [UnityTest]
        public IEnumerator Lequipe_travaille_a_latelier_et_le_livreur_prend_lascenseur()
        {
            yield return LiveIn(Premises.Observatory);
            Send(new HireCommand("mika"));
            Send(new HireCommand("frida"));
            yield return Frames(5);
            EmployeeView[] team = Object.FindObjectsByType<EmployeeView>(FindObjectsSortMode.None);
            Assert.AreEqual(2, team.Length, "Chacun a sa place dans l'atelier.");
            for (int i = 0; i < 300 && Profile.Orders.All.Count == 0; i++) yield return null;
            string customer = Profile.Orders.All[0].Customer.Id;
            Send(new EntrustOrderCommand(customer));
            Time.timeScale = 12f;
            for (int i = 0; i < 1500 && Profile.Staff.JobFor(customer)?.Stage != JobStage.Delivering; i++) yield return null;
            Time.timeScale = 2f;
            Assert.AreEqual(JobStage.Delivering, Profile.Staff.JobFor(customer).Stage);
            bool hasGoneDown = false;
            for (int i = 0; i < 1600 && !hasGoneDown; i++)
            {
                hasGoneDown = Game.Space.Elevator.Target == 0 && Game.Space.Elevator.IsMoving && Game.Space.Elevator.Floor != 0;
                yield return null;
            }
            Assert.IsTrue(hasGoneDown, "Il descend par l'ascenseur.");
            Time.timeScale = 12f;
            for (int i = 0; i < 1500 && Profile.Staff.Sold == 0; i++) yield return null;
            Time.timeScale = 1f;
            Assert.AreEqual(1, Profile.Staff.Sold);
        }

        [UnityTest]
        public IEnumerator Les_applications_Menuisier_et_Equipe_commandent_et_recrutent()
        {
            yield return LiveIn(Premises.Observatory);
            Send(new ToggleDeviceCommand(Game.Gateway.LocalPlayer, "ordinateur"));
            yield return null;
            Game.Screens.Open(GameScreen.PersonalDesktop);
            yield return Frames(3);
            foreach (string id in new[] { "menuisier", "equipe" }) Assert.IsNotNull(Root.Q<Button>($"icone-{id}"), id);
            yield return OpenApp("icone-menuisier");
            Click(Root.Q<Button>("vitrine-lumiere-7"));
            yield return Frames(3);
            Click(Root.Q<Button>("menuisier-commander"));
            yield return Frames(3);
            Assert.AreEqual(ShowcaseLight.Rainbow, Profile.Showcases.Job.Light);
            Assert.IsNotNull(Root.Q("menuisier-avancee"));
            yield return OpenApp("icone-equipe");
            Click(Root.Q<Button>("recruter-awa"));
            yield return Frames(3);
            Assert.AreEqual("awa", Profile.Staff.Team.Single().Definition.Id);
        }

        private IEnumerator OpenApp(string name)
        {
            Click(Root.Q<Button>(name));
            yield return Frames(4);
        }
    }
}
