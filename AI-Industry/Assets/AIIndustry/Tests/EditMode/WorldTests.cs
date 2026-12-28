using System.Collections.Generic;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>L'heure et la météo de la partie.</summary>
    public class WorldTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private static GameSession NewSession(int seed = 7, bool debug = true)
        {
            var session = new GameSession(debug, seed);
            session.AddPlayer(Alice, Money.Zero, new[] { new DeviceDefinition("lampe") });
            return session;
        }

        [Test]
        public void Une_partie_commence_un_matin_de_beau_temps()
        {
            IReadOnlyWorld world = NewSession().World;
            Assert.AreEqual(1, world.Day);
            Assert.AreEqual(8, world.Hour);
            Assert.AreEqual(Weather.Clear, world.Weather);
            Assert.IsFalse(world.IsNight);
        }

        [Test]
        public void Un_jour_entier_dure_24_minutes_et_la_nuit_passe_plus_vite()
        {
            GameSession session = NewSession();
            for (int i = 0; i < 24 * 60 * 60; i++) session.Advance(1.0 / 60);
            Assert.AreEqual(2, session.World.Day);
            Assert.AreEqual(8, session.World.Hour, 0.01);

            GameSession oneStep = NewSession();
            oneStep.Advance(24 * 60);
            Assert.AreEqual(8, oneStep.World.Hour, 0.01, "Le découpage du temps ne change pas l'heure.");

            GameSession evening = NewSession();
            evening.Execute(Alice, new DebugSkipHoursCommand(13));
            Assert.IsTrue(evening.World.IsNight);
            evening.Advance(GameWorld.NightSeconds);
            Assert.AreEqual(6, evening.World.Hour, 0.01);
            Assert.AreEqual(2, evening.World.Day);
        }

        [Test]
        public void La_meme_graine_donne_la_meme_meteo_et_tous_les_temps_arrivent()
        {
            GameSession a = NewSession(42), b = NewSession(42);
            var seen = new HashSet<Weather>();
            Weather before = Weather.Clear;
            int changes = 0;
            a.WeatherChanged += weather =>
            {
                changes++;
                if (weather == Weather.Storm) Assert.AreEqual(Weather.Rain, before, "Un orage vient toujours après la pluie.");
                before = weather;
                seen.Add(weather);
            };
            for (int i = 0; i < 24 * 60 * 40; i++)
            {
                a.Advance(1);
                b.Advance(1);
                Assert.AreEqual(a.World.Weather, b.World.Weather);
            }
            Assert.AreEqual(6, seen.Count, "Quarante jours suffisent pour tout voir.");
            Assert.Less(changes, 40 * 10, "Le temps ne change pas sans arrêt.");
        }

        [Test]
        public void Lheure_et_la_meteo_sont_enregistrees()
        {
            GameSession played = NewSession(3);
            played.Advance(24 * 60 * 2.4);
            PlayerSave save = played.CreateSave(Alice);

            GameSession resumed = NewSession(99);
            resumed.RestoreWorld(save);
            Assert.AreEqual(played.World.Day, resumed.World.Day);
            for (int i = 0; i < 3000; i++)
            {
                played.Advance(1);
                resumed.Advance(1);
                Assert.AreEqual(played.World.Hour, resumed.World.Hour, 1e-6);
                Assert.AreEqual(played.World.Weather, resumed.World.Weather, "La suite des temps reprend au même endroit.");
            }
        }

        [Test]
        public void Une_partie_davant_la_0_8_commence_au_matin()
        {
            GameSession session = NewSession();
            session.RestoreWorld(new PlayerSave());
            session.RestoreWorld(null);
            Assert.AreEqual(1, session.World.Day);
            Assert.AreEqual(8, session.World.Hour);
            session.RestoreWorld(new PlayerSave { world = new WorldSave { day = 3, hour = 99, weather = 77 } });
            Assert.AreEqual(8, session.World.Hour, "Une heure abîmée ne bloque pas la partie.");
            Assert.AreEqual(Weather.Clear, session.World.Weather);
        }

        [Test]
        public void Les_outils_de_test_sont_refuses_dans_la_version_finale()
        {
            GameSession session = NewSession(7, false);
            Assert.IsFalse(session.Execute(Alice, new DebugSkipHoursCommand(3)).IsAccepted);
            Assert.IsFalse(session.Execute(Alice, new DebugWeatherCommand(Weather.Rain)).IsAccepted);
            Assert.IsFalse(NewSession().Execute(Alice, new DebugSkipHoursCommand(double.NaN)).IsAccepted);
            Assert.AreEqual(8, session.World.Hour);
        }

        [Test]
        public void Il_fait_plus_chaud_lapres_midi_que_la_nuit()
        {
            GameSession session = NewSession();
            session.Execute(Alice, new DebugSkipHoursCommand(7));
            double afternoon = session.World.Temperature;
            session.Execute(Alice, new DebugSkipHoursCommand(12));
            Assert.Greater(afternoon, session.World.Temperature + 5);
        }

        [TestCase(-1e300)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [Timeout(5000)]
        public void Une_meteo_abimee_ne_fige_pas_la_partie(double hoursLeft)
        {
            var session = new GameSession(false);
            session.RestoreWorld(new PlayerSave { world = new WorldSave { day = 2, hour = 10, weatherHoursLeft = hoursLeft, random = 5 } });
            session.Advance(3600);
            Assert.Greater(session.World.Day, 2);
        }
    }
}
