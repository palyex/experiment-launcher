using System.Collections;
using System.IO;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AIIndustry.Tests
{
    /// <summary>Aller et revenir entre la ville et la montagne par le tunnel, en vrai : on y roule ou on y marche.</summary>
    public class TunnelTests : GameSceneTest
    {
        private VehicleView Mine => Game.Vehicles.Mine;

        private IEnumerator Open(Premises premises)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 500000000, experience = 60 * 21 * 20, premises = (int)premises };
            save.hardware.format = 1;
            save.hardware.items.Add(new ItemSave { product = "cordon-2", place = (int)ItemPlace.Stored });
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
        }

        /// <summary>Avance tout droit jusqu'à ce que l'autre carte s'ouvre.</summary>
        private IEnumerator GoTo(Region region)
        {
            Press(Keys.wKey);
            float limit = Time.realtimeSinceStartup + 45f;
            bool isThere = false;
            while (!isThere && Time.realtimeSinceStartup < limit)
            {
                yield return null;
                GameBootstrap current = Object.FindFirstObjectByType<GameBootstrap>();
                isThere = current != null && current.Game != null && current.Game.Region.Region == region;
            }
            Release(Keys.wKey);
            // Une fois la scène changée, l'ancien joueur n'existe plus : on ne le regarde qu'en cas d'échec.
            if (!isThere) Assert.Fail($"Le joueur est resté bloqué en {Player.position}.");
            FindGame();
            yield return Frames(30);
            Assert.AreEqual(region, Game.Region.Region, "On ne repart pas aussitôt dans l'autre sens.");
        }

        private void DriveFrom(Vector3 place, float yaw)
        {
            Mine.PlaceAt(place, yaw);
            if (!Game.Player.Driver.IsDriving) Game.Player.Driver.Enter(Mine);
            Assert.IsTrue(Game.Player.Driver.IsDriving);
        }

        private void AssertOnTheRoad(TunnelView tunnel)
        {
            Assert.IsFalse(tunnel.Contains(Player.position));
            Assert.Less(Vector3.Distance(Player.position, tunnel.transform.position), 14f, "On sort devant le tunnel.");
            Assert.IsTrue(Physics.Raycast(Player.position + Vector3.up, Vector3.down, out RaycastHit ground, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore), "Il y a une route sous le joueur.");
            Assert.Less(Mathf.Abs(ground.point.y - tunnel.transform.position.y), 0.4f);
        }

        [UnityTest]
        public IEnumerator Le_voyage_rapide_mene_partout_et_ramene_chez_soi()
        {
            yield return Open(Premises.SmallVilla);
            Money money = Profile.Wallet.Balance;
            foreach (Region region in new[] { Region.Town, Region.Mountain, Region.Islands })
            {
                Game.TravelTo(region);
                float limit = Time.realtimeSinceStartup + 45f;
                GameBootstrap current = null;
                while ((current == null || current.Game == null || current.Game.Region.Region != region) && Time.realtimeSinceStartup < limit)
                {
                    yield return null;
                    current = Object.FindFirstObjectByType<GameBootstrap>();
                }
                FindGame();
                yield return Frames(30);
                Assert.AreEqual(region, Game.Region.Region);
                Assert.IsTrue(Physics.Raycast(Player.position + Vector3.up, Vector3.down, 2.5f, ~(1 << 2), QueryTriggerInteraction.Ignore), "On arrive sur la terre ferme.");
            }
            Assert.Less(Vector3.Distance(Player.position, Game.Space.SpawnPoint.position), 2f, "Dans sa région, on arrive chez soi.");
            Assert.AreEqual(Premises.SmallVilla, Profile.Progress.Premises);
            Assert.GreaterOrEqual(Profile.Wallet.Balance.Cents, money.Cents);
        }

        [UnityTest]
        public IEnumerator On_va_a_la_montagne_en_voiture_et_on_en_revient([Values(1f)] float side)
        {
            yield return Open(Premises.Garage);
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            Money money = Profile.Wallet.Balance;
            Vector3 home = Game.Space.transform.position;
            yield return Frames(5);
            // Rue de la ville, voie de droite : la barrière puis le tunnel.
            DriveFrom(new Vector3(side * 48f, -0.17f, -13.4f - side * 1.5f), side * 90f);
            yield return GoTo(Region.Mountain);

            Assert.IsTrue(Game.Player.Driver.IsDriving, "On est encore au volant.");
            AssertOnTheRoad(Game.Region.Tunnels[0]);
            Assert.AreEqual(Premises.Garage, Profile.Progress.Premises, "On visite : on n'a pas déménagé.");
            Assert.AreEqual(1, Profile.Hardware.Items.Count);
            Assert.IsTrue(Profile.Wallet.Balance >= money, "Le tunnel est gratuit.");
            Assert.Greater(Vector3.Distance(Game.Space.transform.position, Player.position), 1000f, "Sa maison n'est pas sur cette carte.");
            Assert.IsTrue(Game.Region.FreeHouses.All(house => house.activeInHierarchy), "Tous les terrains ont leur maison.");
            Assert.AreEqual("La montagne", Text("lieu"));

            // Montée des Sapins, vers l'ouest.
            DriveFrom(new Vector3(-60f, MountainFloor, 151.5f), -90f);
            yield return GoTo(Region.Town);
            Assert.IsTrue(Game.Player.Driver.IsDriving);
            AssertOnTheRoad(Game.Region.Tunnels[0]);
            Assert.AreEqual(home, Game.Space.transform.position, "Sa maison l'attendait.");
            Assert.AreEqual(Premises.Garage, Game.Space.Premises);
            Assert.AreEqual("Dehors", Text("lieu"));
        }

        [UnityTest]
        public IEnumerator Lavion_relie_les_iles_et_la_montagne()
        {
            yield return Open(Premises.SmallVilla);
            AirplaneView plane = Game.Region.Airplane;
            CollectionAssert.AreEqual(new[] { Region.Town, Region.Mountain }, plane.Flights);
            yield return Fly(plane, true, Region.Mountain);
            Assert.AreEqual(Premises.SmallVilla, Profile.Progress.Premises, "On visite : on n'a pas déménagé.");

            plane = Game.Region.Airplane;
            CollectionAssert.AreEqual(new[] { Region.Islands }, plane.Flights);
            yield return Fly(plane, false, Region.Islands);
        }

        [UnityTest]
        public IEnumerator Depuis_la_ville_lavion_ne_va_qua_la_montagne()
        {
            yield return Open(Premises.Garage);
            AirplaneView plane = Game.Region.Airplane;
            CollectionAssert.AreEqual(new[] { Region.Mountain }, plane.Flights);
            Assert.IsNull(plane.SecondaryText);
            // On y va à pied, par le passage entre les maisons de la rue des Cerisiers.
            yield return StandAndLookAt(new Vector3(6.4f, 0.1f, -76f), new Vector3(6.4f, 1.6f, -107f));
            Press(Keys.wKey);
            for (float limit = Time.realtimeSinceStartup + 20f; Player.position.z > -101f && Time.realtimeSinceStartup < limit;) yield return null;
            Release(Keys.wKey);
            Assert.Less(Player.position.z, -100.5f, $"Bloqué en {Player.position}");
            yield return Fly(plane, false, Region.Mountain);
        }

        /// <summary>Embarque, regarde l'avion quitter le sol, et vérifie que l'on descend au bon aérodrome.</summary>
        private IEnumerator Fly(AirplaneView plane, bool isSecond, Region region)
        {
            Vector3 parked = plane.transform.position;
            yield return StandAndLookAt(plane.Exit.position, parked + Vector3.up * 1.6f);
            if (isSecond) plane.InteractSecondary(Game.Gateway);
            else plane.Interact(Game.Gateway);
            float highest = 0f, farthest = 0f;
            GameBootstrap current = null;
            for (float limit = Time.realtimeSinceStartup + 75f; (current == null || current.Game == null || current.Game.Region.Region != region) && Time.realtimeSinceStartup < limit;)
            {
                yield return null;
                if (plane != null)
                {
                    highest = Mathf.Max(highest, plane.transform.position.y - parked.y);
                    farthest = Mathf.Max(farthest, Vector3.Distance(plane.transform.position, parked));
                }
                current = Object.FindFirstObjectByType<GameBootstrap>();
            }
            FindGame();
            yield return Frames(30);
            Assert.AreEqual(region, Game.Region.Region);
            Assert.Greater(highest, 15f, "L'avion a décollé.");
            Assert.Greater(farthest, 100f);
            Assert.Less(Vector3.Distance(Player.position, Game.Region.Airplane.Exit.position), 1.5f, "On descend au pied de l'avion.");
            Assert.IsTrue(Physics.Raycast(Player.position + Vector3.up, Vector3.down, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore), "On arrive sur le parking.");
        }

        private const float MountainFloor = -54.95f;

        [UnityTest]
        public IEnumerator Celui_qui_vit_a_la_montagne_se_promene_en_ville_a_pied()
        {
            yield return Open(Premises.SmallChalet);
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            yield return Frames(5);
            yield return StandAndLookAt(new Vector3(-104f, MountainFloor, 150f), new Vector3(-120f, MountainFloor + 1.6f, 150f));
            yield return GoTo(Region.Town);
            Assert.IsFalse(Game.Player.Driver.IsDriving);
            AssertOnTheRoad(Game.Region.Tunnels[0]);
            Assert.AreEqual(Premises.SmallChalet, Profile.Progress.Premises);
            Assert.AreEqual(0, Game.Customers.Count, "Les clients sont restés là-haut.");

            // Il ressort par le même tunnel, et retrouve son chalet.
            Vector3 mouth = Game.Region.Tunnels[0].transform.position;
            yield return StandAndLookAt(Player.position, new Vector3(mouth.x + 5f, 1.5f, Player.position.z));
            yield return GoTo(Region.Mountain);
            Assert.AreEqual(8, Game.Customers.Count);
            Assert.AreEqual(1, Game.Region.FreeHouses.Count(house => !house.activeInHierarchy), "Son chalet a repris sa place.");
            Assert.Less(Mathf.Abs(Mine.transform.position.y), 1f, "Sa voiture est restée devant chez lui.");
        }
    }
}
