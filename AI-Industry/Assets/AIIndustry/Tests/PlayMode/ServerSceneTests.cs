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
    /// <summary>L'entrepôt et le centre de données : l'escalier, le chariot élévateur, les serveurs.</summary>
    public class ServerSceneTests : GameSceneTest
    {
        private void Send(IGameCommand command) => Game.Gateway.Send(command);
        private Vector3 At(float x, float y, float z) => Game.Space.transform.TransformPoint(new Vector3(x, y, z));
        private ForkliftView Forklift => Game.Space.Forklift;

        private IEnumerator LiveIn(Premises premises)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 500000000, experience = 60 * 40 * 39, premises = (int)premises };
            foreach (string part in ProductKit.Servers[0].ProductIds.Skip(1).Append("cordon-5").Append("reseau-20")) save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Stored });
            save.hardware.format = 1;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
            Assert.AreEqual(premises, Game.Space.Premises);
        }

        private IEnumerator WaitForServer()
        {
            Send(new OrderCommand(new[] { ProductKit.Servers[0].ProductIds[0] }));
            for (int i = 0; i < 1200 && Profile.Hardware.Computers.Count == 0; i++) yield return null;
            Assert.AreEqual(1, Profile.Hardware.Computers.Count, "La baie est sur le quai.");
            yield return Frames(5);
        }

        [UnityTest]
        public IEnumerator On_monte_a_letage_par_lescalier_et_on_en_redescend([Values(Premises.SmallChalet, Premises.LargeChalet, Premises.Warehouse, Premises.DataCenter, Premises.Refuge, Premises.Observatory)] Premises premises)
        {
            yield return LiveIn(premises);
            UpperFloor upper = Game.Space.Layout.Upper;
            float ground = Game.Space.transform.position.y, x = (float)upper.StairsX - 0.42f;
            yield return StandAndLookAt(At(x, 0f, (float)upper.StairsStart - 0.45f), At(x, 1.64f, 20f));
            Press(Keys.wKey);
            yield return Frames(230);
            Release(Keys.wKey);
            Assert.AreEqual((float)upper.Height, Player.position.y - ground, 0.12f, "Il est à l'étage.");
            yield return StandAndLookAt(At(1f, (float)upper.Height, 1f), At(1f, (float)upper.Height + 1.64f, -20f));
            Press(Keys.wKey);
            yield return Frames(200);
            Release(Keys.wKey);
            Assert.AreEqual((float)upper.Height, Player.position.y - ground, 0.12f, "Le garde-corps l'arrête.");
            yield return StandAndLookAt(At(x, (float)upper.Height, (float)upper.StairsEnd + 0.5f), At(x, (float)upper.Height + 1.64f, -20f));
            Press(Keys.wKey);
            yield return Frames(200);
            Release(Keys.wKey);
            Assert.AreEqual(0f, Player.position.y - ground, 0.12f, "Il est redescendu.");
        }

        [UnityTest]
        public IEnumerator Le_chariot_leve_une_baie_au_quai_et_la_repose([Values(Premises.Warehouse, Premises.DataCenter, Premises.Refuge, Premises.Observatory)] Premises premises)
        {
            yield return LiveIn(premises);
            yield return WaitForServer();
            MachineView server = Game.Space.Machines.All.Single();
            Assert.IsTrue(server.Data.Build.IsServer);
            Vector3 dock = server.Ground;
            Assert.IsTrue(Notifications.Any(text => text.Contains("quai")), "Le joueur est prévenu.");

            Vector3 seat = Forklift.transform.position;
            yield return StandAndLookAt(seat - Forklift.transform.forward * 1.5f, Forklift.Box.bounds.center);
            Assert.AreSame(Forklift, Game.Player.Interactor.Target);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Profile.Hardware.IsOnForklift);
            Assert.IsTrue(Has("hud", "hud--conduite"));

            // Face à la porte de l'armoire, les fourches s'avancent dessous.
            Vector3 front = server.transform.rotation * Quaternion.Euler(0f, (float)server.Data.Placement.Yaw, 0f) * Vector3.back;
            Forklift.transform.SetPositionAndRotation(dock + front * 2.4f, Quaternion.LookRotation(-front));
            Physics.SyncTransforms();
            Press(Keys.wKey);
            for (int i = 0; i < 200 && Forklift.Target == null; i++) yield return null;
            Release(Keys.wKey);
            Assert.AreSame(server, Forklift.Target, "Les fourches sont dessous.");
            yield return Frames(20);
            yield return Tap(Keys.eKey);
            yield return Frames(60);
            Assert.AreEqual(HandsContent.Computer, Profile.Hardware.Hands);
            Assert.Greater(server.Slot(ComponentCategory.Case).transform.position.y, dock.y + 0.1f, "Elle quitte le sol.");

            Press(Keys.sKey);
            yield return Frames(50);
            Release(Keys.sKey);
            yield return Frames(30);
            Assert.IsTrue(Forklift.CanPutDown);
            yield return Tap(Keys.eKey);
            yield return Frames(60);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            Assert.Greater(Vector3.Distance(server.Ground, dock), 0.5f, "Elle a changé de place.");
            Assert.AreEqual(dock.y, server.Ground.y, 0.02f);

            yield return Tap(Keys.fKey);
            yield return Frames(5);
            Assert.IsFalse(Profile.Hardware.IsOnForklift);
            Assert.IsFalse(Game.Player.Driver.IsDriving);
            Assert.IsTrue(Game.Space.Contains(Player.position));
        }

        [UnityTest]
        public IEnumerator Un_serveur_se_monte_piece_par_piece_se_branche_et_demarre()
        {
            yield return LiveIn(Premises.Warehouse);
            yield return WaitForServer();
            IReadOnlyComputer server = Profile.Hardware.Computers.Single();
            Send(new RideForkliftCommand(true));
            Send(new LiftServerCommand(server.Id));
            Send(new PlaceHeldCommand(Game.Space.Layout.ServerSpot(0)));
            Send(new RideForkliftCommand(false));
            yield return Frames(40);
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem item = Profile.Hardware.Items.FirstOrDefault(candidate => candidate.Place == ItemPlace.Stored && candidate.Product.Category == category);
                if (item == null) continue;
                Send(new TakeItemCommand(item.Id));
                Send(new InstallHeldCommand(server.Id));
                Assert.IsNotNull(server.Build.Installed(category), category.ToString());
                if (Profile.Hardware.Hands == HandsContent.CableEnd) Send(new PlugEndCommand());
                yield return Frames(3);
            }
            while (server.Build.NextCable != null) Send(new ConnectCableCommand(server.Id));
            Assert.IsEmpty(server.Build.FindFaults());
            Send(new ToggleComputerCommand(server.Id));
            yield return Frames(80);
            Assert.IsTrue(server.Build.IsRunning);
            Assert.Greater(Profile.Compute, 1000);
            MachineView view = Game.Space.Machines.All.Single();
            foreach (ComponentCategory cord in new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable })
                foreach (Vector3 point in view.Cord(cord).Points) Assert.Greater(point.y, Game.Space.transform.position.y - 0.001f, "Un câble traverse le sol.");
        }

        [UnityTest]
        public IEnumerator La_boutique_a_un_rayon_serveurs()
        {
            yield return LiveIn(Premises.Warehouse);
            Send(new ToggleDeviceCommand(Game.Gateway.LocalPlayer, "ordinateur"));
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>("icone-boutique"));
            yield return Frames(2);
            Click(Root.Q<Button>("categorie-serveurs"));
            yield return Frames(2);
            foreach (ProductDefinition product in ProductCatalog.All.Where(product => product.IsServer)) Assert.IsNotNull(Root.Q($"article-{product.Id}"), product.Name);
            Click(Root.Q<Button>("kit-serveur-h1"));
            yield return Frames(2);
            Assert.AreEqual(ProductKit.Servers[0].Price.ToString().Replace('\u00A0', ' '), Text("panier-total"));
            Click(Root.Q<Button>("categorie-Case"));
            yield return Frames(2);
            Assert.IsNull(Root.Q("article-serveur-baie"), "Un serveur n'est pas un boîtier de PC.");
        }
    }
}
