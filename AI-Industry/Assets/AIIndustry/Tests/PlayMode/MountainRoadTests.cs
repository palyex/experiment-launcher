using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AIIndustry.Tests
{
    /// <summary>Les routes de la montagne : posées sur la neige, et dont aucun véhicule ne sort.</summary>
    public class MountainRoadTests : GameSceneTest
    {
        private const float HalfRoad = 3.6f, RiverZ = 222f;

        private IEnumerator OpenMountain()
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 500000000, experience = 60 * 21 * 20, premises = (int)Premises.SmallChalet };
            save.hardware.format = 1;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
            Assert.AreEqual(Region.Mountain, Game.Region.Region);
        }

        /// <summary>Milieux de chaussée, avec leur direction, lus sur les routes elles-mêmes.</summary>
        private static List<(Vector3 At, Vector3 Along, string Road)> Places(int every)
        {
            var places = new List<(Vector3, Vector3, string)>();
            foreach (MeshFilter lane in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(item => item.name.StartsWith("Chaussee_") || item.name.StartsWith("Rue_")).Where(item => item.GetComponent<MeshCollider>() != null))
            {
                Vector3[] points = lane.GetComponent<MeshCollider>().sharedMesh.vertices;
                for (int row = 1; row + 1 < points.Length / 4; row += every)
                {
                    Vector3 Middle(int r) => lane.transform.TransformPoint((points[r * 4 + 1] + points[r * 4 + 2]) / 2f);
                    places.Add((Middle(row), (Middle(row + 1) - Middle(row - 1)).normalized, lane.name));
                }
            }
            return places;
        }

        private static bool Ground(Vector3 at, out float height)
        {
            bool isHit = Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            height = hit.point.y;
            return isHit;
        }

        [UnityTest]
        public IEnumerator Les_routes_sont_posees_sur_la_neige()
        {
            yield return OpenMountain();
            List<(Vector3 At, Vector3 Along, string Road)> places = Places(1);
            Assert.Greater(places.Count, 150);
            var wrong = new List<string>();
            foreach ((Vector3 at, Vector3 along, string road) in places)
            {
                if (road.StartsWith("Rue_") && Mathf.Abs(at.z - RiverZ) < 13f || at.x < -108f) continue; // le pont et le tunnel
                Vector3 right = new Vector3(along.z, 0f, -along.x).normalized;
                if (Ground(at, out float middle) && middle > at.y + 0.12f) wrong.Add($"{road} {at} : recouverte ({middle - at.y:0.00})");
                if (!road.StartsWith("Rue_")) continue;
                foreach (float side in new[] { -6.2f, -5.2f, -4.3f, 4.3f, 5.2f, 6.2f })
                    if (!Ground(at + right * side, out float beside) || beside < at.y - 0.12f) wrong.Add($"{road} {at} à {side} m : creux de {at.y - beside:0.00} m");
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} endroits :\n" + string.Join("\n", wrong.Take(20)));
        }

        [UnityTest]
        public IEnumerator Les_passants_ont_des_chemins_degages()
        {
            yield return OpenMountain();
            TownLife village = Object.FindObjectsByType<TownLife>(FindObjectsSortMode.None).Single(town => town.isActiveAndEnabled);
            FootPaths paths = village.Plan.Paths;
            var wrong = new List<string>();
            foreach ((int a, int b, int crossing) in paths.Lines)
            {
                Vector3 from = paths.Corners[a], to = paths.Corners[b], along = (to - from).normalized, right = new Vector3(along.z, 0f, -along.x);
                for (float d = 0f; d <= Vector3.Distance(from, to); d += 0.4f)
                    foreach (float side in new[] { -0.24f, 0.24f })
                    {
                        Vector3 at = from + along * d + right * side;
                        Collider hit = Physics.OverlapCapsule(at + Vector3.up * 0.55f, at + Vector3.up * 1.35f, 0.24f, Physics.DefaultRaycastLayers | Physics.IgnoreRaycastLayer, QueryTriggerInteraction.Ignore).FirstOrDefault(item => item.GetComponentInParent<Passerby>() == null && item.GetComponentInParent<PlayerRig>() == null);
                        if (hit != null) wrong.Add($"{a}-{b} en {at} : {hit.transform.parent?.name}/{hit.name}");
                        else if (!Ground(at, out float ground) || Mathf.Abs(ground - at.y) > (crossing >= 0 ? 0.16f : 0.12f)) wrong.Add($"{a}-{b} en {at} : sol à {ground - at.y:0.00} m");
                    }
            }
            string[] kinds = wrong.GroupBy(text => text.Substring(0, text.IndexOf(' ')) + text.Substring(text.LastIndexOf(':'))).Select(group => $"{group.First()} ({group.Count()} fois)").ToArray();
            Assert.IsEmpty(kinds, $"{wrong.Count} endroits :\n" + string.Join("\n", kinds.Take(30)));
        }

        [UnityTest]
        public IEnumerator Ce_qui_borde_les_routes_est_solide()
        {
            yield return OpenMountain();
            string[] solids = { "muret", "barrage", "lanterne", "boite-lettres", "bonhomme" };
            Transform[] items = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(item => item.parent != null && !item.parent.name.StartsWith("rue-") && solids.Any(name => item.name.StartsWith("rue-" + name))).ToArray();
            Assert.Greater(items.Count(item => item.name.StartsWith("rue-muret")), 40);
            Assert.AreEqual(6, items.Count(item => item.name.StartsWith("rue-barrage")));
            const int solid = Physics.DefaultRaycastLayers | Physics.IgnoreRaycastLayer;
            string[] wrong = items.Where(item => !Physics.CheckSphere(item.position + Vector3.up * 0.5f, 0.12f, solid, QueryTriggerInteraction.Ignore)).Select(item => $"{item.name} {item.position}").ToArray();
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            foreach (MeshFilter mesh in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) Assert.IsFalse(mesh.name.Contains("congere"), "Plus de tas de neige creux.");
        }

        [UnityTest]
        public IEnumerator Aucun_vehicule_ne_quitte_la_route()
        {
            yield return OpenMountain();
            var wrong = new List<string>();
            foreach (string id in new[] { "quad", "camion" })
            {
                Game.Gateway.Send(new BuyVehicleCommand(id));
                Game.Gateway.Send(new CallVehicleCommand(id));
                yield return Frames(3);
                VehicleView mine = Game.Vehicles.Mine;
                Assert.IsNotNull(mine);
                Assert.AreEqual(id, mine.VehicleId);
                foreach ((Vector3 at, Vector3 along, string road) in Places(id == "quad" ? 5 : 9))
                {
                    if (road.StartsWith("Rue_") || at.z > 112f) continue; // dans le village, on peut quitter la rue
                    foreach (float side in new[] { 90f, -90f, 35f, -35f })
                    {
                        mine.PlaceAt(at, Quaternion.LookRotation(along).eulerAngles.y + side);
                        for (int i = 0; i < 130; i++) mine.Drive(Profile, Vector2.up, false, 0.03f);
                        float away = Places(1).Min(item => new Vector2(item.At.x - mine.transform.position.x, item.At.z - mine.transform.position.z).magnitude);
                        if (away > HalfRoad + 3f && mine.transform.position.y < -1f) wrong.Add($"{id}, {road} {at}, {side}° : à {away:0.0} m");
                    }
                }
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} sorties de route :\n" + string.Join("\n", wrong.Take(20)));
        }

        [UnityTest]
        public IEnumerator Tombe_a_l_eau_on_revient_sur_la_route_et_le_menu_ramene_chez_soi()
        {
            yield return OpenMountain();
            Game.Gateway.Send(new BuyVehicleCommand("quad"));
            yield return Frames(3);
            VehicleView mine = Game.Vehicles.Mine;
            Game.Player.Driver.Enter(mine);
            var road = new Vector3(20f, -54.95f, 196f);
            mine.PlaceAt(road, 90f);
            yield return new WaitForSeconds(5f);
            mine.PlaceAt(new Vector3(40f, -57.4f, RiverZ), 0f);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Vector3.Distance(mine.transform.position, road), 3f, "Ramené sur la dernière route.");
            Assert.IsTrue(Game.Player.Driver.IsDriving);

            Game.Rescue.GoHome();
            yield return Frames(3);
            Assert.Less(Vector3.Distance(mine.transform.position, Game.Space.ParkingSpot.position), 1.5f);
            Game.Player.Driver.Exit();
            Game.Player.GetComponent<PlayerMotor>().Teleport(new Vector3(40f, -57f, RiverZ), 0f);
            Game.Rescue.GoHome();
            yield return Frames(3);
            Assert.Less(Vector3.Distance(Player.position, Game.Space.SpawnPoint.position), 1.5f, "À pied aussi.");
        }
    }
}
