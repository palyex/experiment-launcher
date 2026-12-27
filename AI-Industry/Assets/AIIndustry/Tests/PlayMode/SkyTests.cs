using System.Collections;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AIIndustry.Tests
{
    /// <summary>Le jour, la nuit et la météo dans le vrai quartier.</summary>
    public class SkyTests : GameSceneTest
    {
        private SkyView Sky => Object.FindFirstObjectByType<SkyView>();
        private OutdoorAmbience Ambience => Object.FindFirstObjectByType<OutdoorAmbience>();
        private Light Sun => Sky.GetComponentsInChildren<Light>().Single(item => item.type == LightType.Directional);
        private static int LitLamps => Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(item => item.name == "Lumiere" && item.enabled && item.intensity > 1f && item.transform.position.y > 4f);

        private void Skip(double hours) => Game.Gateway.Send(new DebugSkipHoursCommand(hours));

        [UnityTest]
        public IEnumerator Le_soleil_se_couche_et_la_rue_sallume()
        {
            Assert.Greater(Sun.intensity, 1f);
            Assert.AreEqual(0, LitLamps);
            float day = RenderSettings.ambientSkyColor.grayscale;
            Quaternion morning = Sun.transform.rotation;

            Skip(4);
            yield return Frames(2);
            Assert.Greater(Quaternion.Angle(morning, Sun.transform.rotation), 30f, "Le soleil avance dans le ciel.");

            Skip(11);
            yield return Frames(2);
            Assert.IsTrue(Game.Gateway.World.IsNight);
            Assert.Less(Sky.Daylight, 0.05f);
            Assert.IsTrue(Sky.AreLampsLit);
            Assert.GreaterOrEqual(LitLamps, 5);
            Assert.Less(Sun.intensity, 1f, "La lune éclaire moins que le soleil.");
            Assert.Less(RenderSettings.ambientSkyColor.grayscale, day * 0.75f);
            Assert.Greater(RenderSettings.ambientSkyColor.grayscale, 0.15f, "On voit encore assez pour travailler chez soi.");
            yield return Frames(30);
            Assert.IsTrue(Ambience.Crickets.isPlaying);
            Assert.IsFalse(Ambience.Birds.isPlaying);
        }

        [UnityTest]
        public IEnumerator La_pluie_tombe_puis_sarrete()
        {
            Renderer drops = GameObject.Find("Quartier/Ciel/Gouttes").GetComponent<Renderer>();
            Assert.IsFalse(drops.enabled);
            float clearFog = RenderSettings.fogDensity;
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Rain));
            yield return Frames(60 * 15);
            Assert.IsTrue(drops.enabled);
            Assert.AreEqual(0.6f, Sky.Rain, 0.01f);
            Assert.IsTrue(Ambience.Rain.isPlaying);
            Assert.Greater(RenderSettings.fogDensity, clearFog);
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Clear));
            yield return Frames(60 * 15);
            Assert.IsFalse(drops.enabled);
            Assert.IsFalse(Ambience.Rain.isPlaying);
        }

        [UnityTest]
        public IEnumerator Lorage_gronde()
        {
            int thunder = 0;
            Sky.Thunder += near => thunder++;
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Storm));
            for (int i = 0; i < 60 * 40 && thunder == 0; i++) yield return null;
            Assert.Greater(thunder, 0);
        }

        [UnityTest]
        public IEnumerator Lheure_du_jeu_saffiche_et_se_retrouve_apres_avoir_quitte()
        {
            Skip(2.5);
            Game.Gateway.Send(new DebugWeatherCommand(Weather.Cloudy));
            yield return new WaitForSecondsRealtime(0.4f);
            StringAssert.StartsWith("10:3", Text("heure-valeur"));
            StringAssert.EndsWith("°C", Text("dehors-valeur"));
            yield return ReopenGame();
            Assert.AreEqual(10.5, Game.Gateway.World.Hour, 0.3);
            Assert.AreEqual(Weather.Cloudy, Game.Gateway.World.Weather);
            Assert.AreEqual(0f, Sky.Rain);
        }
    }
}
