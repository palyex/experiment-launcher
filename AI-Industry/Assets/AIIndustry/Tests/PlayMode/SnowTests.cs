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
    /// <summary>Montagne : la circulation, la tempête qui recouvre la route et les déneigeuses qui la rouvrent.</summary>
    public class SnowTests : GameSceneTest
    {
        protected override bool HasTraffic => true;

        private TownLife Town => Object.FindObjectsByType<TownLife>(FindObjectsSortMode.None).Single();

        private IEnumerator OpenMountain()
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            var save = new PlayerSave { moneyCents = 500000000, experience = 60 * 21 * 20, premises = (int)Premises.SmallChalet };
            save.hardware.format = 1;
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(save));
            yield return ReopenGame();
            Assert.AreEqual(Region.Mountain, Game.Region.Region);
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Clear));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Des_habitants_emmitoufles_se_promenent_au_village()
        {
            yield return OpenMountain();
            Time.captureDeltaTime = 1f / 15f;
            Assert.GreaterOrEqual(Town.People.Count, 12);
            Vector3[] start = Town.People.Select(person => person.transform.position).ToArray();
            for (int frame = 0; frame < 15 * 45; frame++)
            {
                yield return null;
                foreach (Passerby person in Town.People)
                {
                    Vector3 at = person.transform.position;
                    foreach (TrafficCar car in Town.Cars.Where(car => !car.IsAway))
                    {
                        Vector3 gap = car.transform.InverseTransformPoint(at);
                        Assert.IsFalse(Mathf.Abs(gap.x) < 0.95f && Mathf.Abs(gap.z) < 2.1f && Mathf.Abs(gap.y) < 2f, $"{person.DisplayName} renversé en {at}.");
                    }
                    if (frame % 30 != 0) continue;
                    Assert.IsTrue(Physics.Raycast(at + Vector3.up * 1f, Vector3.down, out RaycastHit ground, 2.5f, Physics.DefaultRaycastLayers & ~(1 << person.gameObject.layer) | 1, QueryTriggerInteraction.Ignore), $"Rien sous {person.DisplayName} en {at}.");
                }
            }
            Assert.Greater(Town.People.Where((person, i) => (person.transform.position - start[i]).magnitude > 4f).Count(), 9, "Ils avancent.");
            string said = null;
            Game.Notifications.Posted += text => said = text;
            Town.People[0].Interact(Game.Gateway);
            StringAssert.StartsWith(Town.People[0].DisplayName, said);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Les_voitures_du_village_restent_sur_la_route()
        {
            yield return OpenMountain();
            Time.captureDeltaTime = 1f / 15f;
            float[] driven = new float[Town.Cars.Count];
            Vector3[] last = Town.Cars.Select(car => car.transform.position).ToArray();
            for (int frame = 0; frame < 15 * 100; frame++)
            {
                yield return null;
                for (int i = 0; i < driven.Length; i++)
                {
                    TrafficCar car = Town.Cars[i];
                    Vector3 at = car.transform.position;
                    if ((at - last[i]).magnitude < 5f) driven[i] += (at - last[i]).magnitude;
                    last[i] = at;
                    for (int k = 0; k < i; k++)
                    {
                        if (car.IsAway || Town.Cars[k].IsAway) continue;
                        Vector3 gap = car.transform.InverseTransformPoint(Town.Cars[k].transform.position);
                        Assert.IsFalse(Mathf.Abs(gap.x) < 1.5f && Mathf.Abs(gap.z) < 3.4f && Mathf.Abs(gap.y) < 2f && car.Distance > 12f, $"Voitures {i} et {k} l'une dans l'autre en {at} après {frame / 15} s.");
                    }
                    if (frame % 15 != 0 || car.IsAway || car.Distance < 14f || car.Distance > car.Route.Length - 14f) continue;
                    RaycastHit[] under = Physics.RaycastAll(at + Vector3.up * 1.2f, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(hit => hit.collider.GetComponentInParent<TrafficCar>() == null && hit.collider.GetComponentInParent<VehicleView>() == null).OrderBy(hit => hit.distance).ToArray();
                    Assert.IsNotEmpty(under, $"Rien sous la voiture {i} en {at}.");
                    Assert.AreEqual(under[0].point.y, at.y, 0.16f, $"Voiture {i} au-dessus ou au-dessous de {under[0].collider.name} en {at}.");
                    StringAssert.IsMatch("^Rue|Chaussee|Route|tunnel|pont", under[0].collider.name, $"Voiture {i} hors de la route en {at}.");
                }
            }
            Assert.IsTrue(driven.All(length => length > 60f), "Chaque voiture roule : " + string.Join(", ", driven.Select(length => length.ToString("0"))));
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator La_tempete_ferme_la_route_et_les_deneigeuses_la_rouvrent()
        {
            yield return OpenMountain();
            SnowyRoads snow = Town.Snow;
            Assert.AreEqual(0f, snow.Average);
            Assert.IsTrue(Town.Ploughs.All(plough => plough.Car.IsAway), "Sans neige, elles attendent dans le tunnel.");
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Storm));
            Time.captureDeltaTime = 1f / 10f;
            int limit = 10 * 120;
            while (!snow.IsClosed && limit-- > 0) yield return null;
            Assert.IsTrue(snow.IsClosed, $"Neige moyenne : {snow.Average:0.00}");
            limit = 10 * 60;
            while (Town.Ploughs.All(plough => plough.Car.IsAway) && limit-- > 0) yield return null;
            Assert.IsTrue(Town.Ploughs.Any(plough => !plough.Car.IsAway), "Les déneigeuses sortent.");

            SnowPlough first = Town.Ploughs.First(plough => !plough.Car.IsAway);
            for (int i = 0; i < 10 * 12; i++) yield return null;
            Vector3 behind = first.transform.position - first.transform.forward * 1f;
            Assert.Less(snow.DepthAt(behind), 0.1f, "Derrière la lame, la voie est dégagée.");

            Game.Gateway.Send(new DebugWeatherCommand(Weather.Clear));
            limit = 10 * 60 * 9;
            while (snow.IsClosed && limit-- > 0) yield return null;
            Assert.IsFalse(snow.IsClosed, $"Neige restante : {snow.Average:0.00}");
            limit = 10 * 60 * 9;
            while ((Town.Ploughs.Any(plough => !plough.Car.IsAway) || snow.Average > 0f) && limit-- > 0) yield return null;
            Assert.IsTrue(Town.Ploughs.All(plough => plough.Car.IsAway), "Leur travail fini, elles rentrent.");
            Assert.AreEqual(0f, snow.Average, 0.001f, "Le reste a fondu.");
            for (int i = 0; i < 10 * 40; i++) yield return null;
            Assert.IsTrue(Town.Cars.Any(car => !car.IsAway && car.Speed > 1f), "Les voitures circulent de nouveau.");
        }

        [UnityTest]
        public IEnumerator La_neige_fraiche_ralentit_et_garde_les_traces()
        {
            yield return OpenMountain();
            SnowyRoads snow = Town.Snow;
            var place = new Vector3(0f, 0f, -13.4f);
            snow.Cover(0.8f);
            Assert.AreEqual(0.8f, snow.DepthAt(place), 0.01f);
            Assert.AreEqual(0.8f, Town.SnowAt(place), 0.01f);
            Assert.Less(snow.Pace, 0.6f, "Les habitants lèvent le pied.");
            snow.Clear(place, Vector3.right, 1f, 1f, 0f);
            Assert.AreEqual(0f, snow.DepthAt(place), 0.01f);
            Assert.AreEqual(0.8f, snow.DepthAt(place + Vector3.right * 4f), 0.01f, "Plus loin, rien n'a bougé.");
        }
    }
}
