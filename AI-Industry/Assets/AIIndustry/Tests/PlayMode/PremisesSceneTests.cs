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
    /// <summary>Déménager, et vivre dans chaque local : entrer, sortir, brancher un PC à chaque place.</summary>
    public class PremisesSceneTests : GameSceneTest
    {
        private void Send(IGameCommand command) => Game.Gateway.Send(command);

        /// <summary>Une partie avancée : l'IA est assez grande pour tous les locaux.</summary>
        private IEnumerator OpenAdvancedGame(params ItemSave[] items)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 200000000, experience = 60 * 13 * 12, lab = new LabSave { hasModel = true, model = new ModelSave { name = "Nova", version = 16 } } };
            save.hardware.items.AddRange(items);
            save.hardware.format = 1;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
        }

        /// <summary>Un déménagement recharge la scène.</summary>
        private IEnumerator WaitForMove(Premises premises)
        {
            float limit = Time.realtimeSinceStartup + 60f;
            GameBootstrap current = null;
            while (Time.realtimeSinceStartup < limit)
            {
                yield return null;
                current = Object.FindFirstObjectByType<GameBootstrap>();
                if (current != null && current.Game != null && current.Game.Space.Premises == premises) break;
            }
            FindGame();
            Assert.AreEqual(premises, Game.Space.Premises);
            yield return Frames(30);
        }

        [UnityTest]
        public IEnumerator Limmobilier_vend_le_garage_et_on_y_emmenage()
        {
            Send(new ToggleDeviceCommand(Game.Gateway.LocalPlayer, "ordinateur"));
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>("icone-immobilier"));
            yield return Frames(2);
            Assert.AreEqual("Garage", Text("immobilier-nom"), "Il propose le local suivant.");
            Assert.IsFalse(Root.Q<Button>("immobilier-acheter").enabledSelf);
            Click(Root.Q<Button>("local-3"));
            yield return null;
            Assert.IsNull(Root.Q("immobilier-acheter"), "On n'achète que le local suivant.");
            Click(Root.Q<Button>("local-1"));
            Send(new DebugAdjustMoneyCommand(Money.FromEuros(6000)));
            yield return null;
            Click(Root.Q<Button>("immobilier-acheter"));
            Assert.AreEqual(Premises.Bedroom, Profile.Progress.Premises, "Il faut confirmer.");
            Click(Root.Q<Button>("immobilier-confirmer"));
            Assert.AreEqual(Premises.Garage, Profile.Progress.Premises);
            Assert.AreEqual(Money.FromEuros(500), Profile.Wallet.Balance);
            Assert.IsFalse(Game.Player.Input.GameplayEnabled);
            yield return WaitForMove(Premises.Garage);
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
            Assert.IsTrue(Game.Space.Contains(Player.position));
            Assert.AreEqual("Garage", Text("lieu"));
        }

        [UnityTest]
        public IEnumerator Chaque_local_a_une_place_et_une_prise_pour_chaque_PC()
        {
            yield return OpenAdvancedGame();
            foreach (Premises premises in new[] { Premises.Bedroom, Premises.Garage, Premises.Warehouse, Premises.DataCenter })
            {
                if (premises != Premises.Bedroom)
                {
                    Send(new MoveCommand());
                    yield return WaitForMove(premises);
                }
                SocketView[] sockets = Game.Space.GetComponentsInChildren<SocketView>(true);
                Assert.AreEqual(sockets.Length, sockets.Select(socket => socket.SocketId).Distinct().Count(), "Deux prises portent le même nom.");
                Assert.AreEqual(1, Game.Spaces.Count(space => space.gameObject.activeInHierarchy), "Le nouveau bâtiment remplace l'ancien.");
                Assert.Less(Mathf.Abs(Game.Space.transform.position.x), 0.01f, "Il est sur le même terrain.");
                Physics.SyncTransforms();
                foreach (SocketView socket in sockets.Where(socket => socket.gameObject.activeInHierarchy))
                {
                    Vector3 plug = socket.PlugPoint.position, away = socket.PlugPoint.parent.rotation * Vector3.back;
                    float floor = Game.Space.FloorUnder(plug);
                    yield return StandAndLookAt(new Vector3(plug.x, floor, plug.z) + away * 0.9f, socket.GetComponent<Collider>().bounds.center);
                    Assert.IsTrue(Physics.Raycast(Head.position, Head.forward, out RaycastHit hit, 2.5f, ~(1 << 2)), socket.SocketId);
                    Assert.AreSame(socket, hit.collider.GetComponentInParent<SocketView>(), $"{premises} : {socket.SocketId} est cachée par {hit.collider.name}.");
                }
                int power = sockets.Count(socket => Game.Space.Layout.Sockets.First(item => item.Id == socket.SocketId).Kind == SocketKind.Power);
                Assert.Greater(power, 3);
            }
        }

        [UnityTest]
        public IEnumerator Le_portail_du_garage_souvre_et_on_sort_par_la()
        {
            Send(new DebugAdjustMoneyCommand(Money.FromEuros(10000)));
            Send(new MoveCommand());
            yield return WaitForMove(Premises.Garage);
            DeviceView gate = Device(EnergyCatalog.GateId);
            Vector3 center = gate.transform.position, inside = center + new Vector3(0f, 0f, 1.6f);
            yield return StandAndLookAt(inside, new Vector3(center.x, 1.64f, center.z - 10f));
            Press(Keys.wKey);
            yield return Frames(70);
            Release(Keys.wKey);
            Assert.Greater(Player.position.z, center.z, "Fermé, il arrête le joueur.");
            gate.Interact(Game.Gateway);
            yield return Frames(170);
            yield return StandAndLookAt(inside, new Vector3(center.x, 1.64f, center.z - 10f));
            Press(Keys.wKey);
            yield return Frames(110);
            Release(Keys.wKey);
            Assert.Less(Player.position.z, center.z - 0.8f, "Ouvert, il laisse passer.");
        }

        [UnityTest]
        public IEnumerator Les_PC_et_leurs_cables_suivent_le_demenagement()
        {
            string[] parts = ProductKit.All[0].ProductIds.Append("cordon-5").Append("reseau-20").ToArray();
            yield return OpenAdvancedGame(parts.Concat(parts).Select(part => new ItemSave { product = part, place = (int)ItemPlace.Stored }).ToArray());

            for (int copy = 0; copy < 2; copy++)
            {
                IReadOnlyComputer computer = null;
                foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                {
                    IReadOnlyHardwareItem item = Profile.Hardware.Items.FirstOrDefault(candidate => candidate.Place == ItemPlace.Stored && candidate.Product.Category == category);
                    if (item == null) continue;
                    Send(new TakeItemCommand(item.Id));
                    if (category == ComponentCategory.Case)
                    {
                        Send(new PlaceHeldCommand(Game.Space.ToPlacement(copy == 0 ? new Vector3(0.3f, 0f, 1.05f) : new Vector3(-1.3f, 0f, -0.9f), 0f)));
                        computer = Profile.Hardware.Computers.Last();
                    }
                    else Send(new InstallHeldCommand(computer.Id));
                    if (Profile.Hardware.Hands == HandsContent.CableEnd) Send(new PlugEndCommand());
                }
                while (computer.Build.NextCable != null) Send(new ConnectCableCommand(computer.Id));
                Assert.IsEmpty(computer.Build.FindFaults());
                Send(new ToggleComputerCommand(computer.Id));
                Assert.IsTrue(computer.Build.IsRunning);
            }
            Assert.AreEqual(2, Game.Space.Machines.All.Count());
            foreach (Premises premises in new[] { Premises.Garage, Premises.Warehouse, Premises.DataCenter })
            {
                Send(new MoveCommand());
                yield return WaitForMove(premises);
                Assert.AreEqual(2, Game.Space.Machines.All.Count(), "Les deux PC sont là.");
                foreach (MachineView machine in Game.Space.Machines.All)
                {
                    Assert.IsTrue(Game.Space.Contains(machine.Slot(ComponentCategory.Case).transform.position));
                    float floor = Game.Space.FloorUnder(machine.Ground + Vector3.up * 0.1f);
                    if (premises != Premises.Garage) Assert.Greater(machine.Ground.y - Game.Space.transform.position.y, 3f, "Les PC vont à l'étage.");
                    foreach (Vector3 point in machine.Cord(ComponentCategory.PowerCord).Points) Assert.Greater(point.y, floor, "Un câble traverse le sol.");
                }
                Assert.IsTrue(Profile.Hardware.Computers.All(computer => computer.Build.PluggedInto(ComponentCategory.PowerCord) != null), "Branchés par les déménageurs.");
            }
        }
    }
}
