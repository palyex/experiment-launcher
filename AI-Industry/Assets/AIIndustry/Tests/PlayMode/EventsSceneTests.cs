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
    /// <summary>Ce qui arrive de temps en temps : un accident et ses pompiers, la trombe d'eau des îles et sa grande vague.</summary>
    public class EventsSceneTests : GameSceneTest
    {
        protected override bool HasTraffic => true;

        private static IEnumerator Until(System.Func<bool> condition, string message, float seconds)
        {
            // En secondes de jeu : la circulation avance avec elles.
            for (float end = Time.time + seconds; !condition() && Time.time < end;) yield return null;
            Assert.IsTrue(condition(), message);
        }

        private IEnumerator Live(Premises premises)
        {
            Object.DestroyImmediate(Object.FindFirstObjectByType<AutoSave>());
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(SavePath, JsonUtility.ToJson(new PlayerSave { moneyCents = 900000000000, experience = 60 * 21 * 20, premises = (int)premises }));
            yield return ReopenGame();
        }

        private IEnumerator Crash_and_rescue(Region region)
        {
            Assert.AreEqual(region, Game.Region.Region);
            TownLife town = Object.FindObjectsByType<TownLife>(FindObjectsSortMode.None).Single();
            RoadAccident accident = town.Accident;
            Assert.IsNotNull(accident);
            Assert.IsFalse(accident.Engine.IsOut);
            accident.Provoke();
            yield return Until(() => accident.Now >= RoadAccident.Step.Burning, "Deux voitures se heurtent, ou une dérape.", 240f);
            Assert.Greater(Vector3.Distance(accident.Fire.transform.position, Game.Space.transform.position), 12f, "Jamais devant chez soi.");
            Assert.IsTrue(accident.Wrecks.All(car => car.IsWrecked));
            Debug.Log($"[ACCIDENT] {region} : {accident.Wrecks.Count} voiture(s), choc {accident.Wrecks.Count(car => car.HasHit)}, tôle {accident.Wrecks[0].Sheets.Damage:0.00}, feu {accident.Fire.transform.position}");
            if (accident.Wrecks.Count > 1) Assert.IsTrue(accident.Wrecks.Any(car => car.HasHit), "Les deux voitures se sont vraiment heurtées.");
            yield return Until(() => accident.Engine.IsOut, "Les pompiers partent.", 30f);
            float start = Time.time;
            yield return Until(() => accident.Engine.HasArrived, "Ils arrivent.", 100f);
            float gap = Vector3.Distance(accident.Engine.transform.position, accident.Fire.transform.position);
            Debug.Log($"[ACCIDENT] camion arrivé en {Time.time - start:0} s, à {gap:0.0} m");
            Assert.Less(gap, 24f);
            yield return Until(() => accident.Fire.Water > 0.9f, "Ils arrosent.", 25f);
            yield return Until(() => !accident.Fire.IsBurning, "Le feu est éteint.", 40f);
            yield return Until(() => accident.Now == RoadAccident.Step.Quiet, "La route rouvre et le camion s'en va.", 240f);
            Debug.Log($"[ACCIDENT] fini en {Time.time - start:0} s");
            Assert.IsFalse(accident.Engine.IsOut);
            yield return Until(() => town.Cars.All(car => !car.IsWrecked && !car.IsKnocked), "Les voitures roulent à nouveau.", 60f);
        }

        [UnityTest]
        public IEnumerator Les_pompiers_eteignent_une_voiture_en_ville()
        {
            yield return Crash_and_rescue(Region.Town);
        }

        [UnityTest]
        public IEnumerator Les_pompiers_viennent_aussi_a_la_montagne()
        {
            yield return Live(Premises.SmallChalet);
            yield return Crash_and_rescue(Region.Mountain);
        }

        [UnityTest]
        public IEnumerator Les_pompiers_viennent_aussi_aux_iles()
        {
            yield return Live(Premises.SmallVilla);
            yield return Crash_and_rescue(Region.Islands);
        }

        [UnityTest]
        public IEnumerator Lorage_des_iles_amene_une_trombe_puis_une_grande_vague()
        {
            yield return Live(Premises.SmallVilla);
            SeaStorm storm = Game.Region.Storm;
            Assert.IsNotNull(storm);
            Assert.AreEqual(0f, storm.Force);
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Storm));
            yield return Until(() => storm.Force > 0.99f, "La trombe se forme.", 25f);
            float highest = float.MinValue, nearest = float.MaxValue;
            for (float end = Time.time + 110f; Time.time < end;)
            {
                Vector3 at = storm.Place;
                nearest = Mathf.Min(nearest, new Vector2((at.x - IslandsPlan.Center.x) / IslandsPlan.Half.x, (at.z - IslandsPlan.Center.y) / IslandsPlan.Half.y).magnitude);
                foreach (Vector3 place in new[] { Vector3.zero, new Vector3(0f, 0f, 20f), new Vector3(60f, 0f, -13f), new Vector3(-40f, 0f, -30f) }) highest = Mathf.Max(highest, SeaView.HeightAt(place));
                yield return null;
            }
            Assert.IsFalse(storm.IsWaving, "La vague est passée.");
            Assert.AreEqual(0f, SeaView.SurgeHeight);
            Assert.Greater(nearest, 1.3f, "La trombe reste en mer.");
            Assert.Greater(highest, SeaView.Level + 0.5f, "La mer monte sur la plage.");
            Assert.Less(highest, TownLife.RoadY - 0.1f, "L'eau n'atteint ni la rue ni les maisons.");
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Clear));
            yield return Until(() => storm.Force <= 0f, "Elle se défait avec l'orage.", 25f);
        }
    }
}
