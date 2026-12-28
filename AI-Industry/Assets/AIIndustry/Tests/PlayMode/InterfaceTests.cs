using System.Collections;
using System.Linq;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    public class InterfaceTests : GameSceneTest
    {
        [UnityTest]
        public IEnumerator La_partie_demarre_avec_500_euros_dans_la_chambre()
        {
            Assert.AreEqual("500 €", Text("argent"));
            Assert.AreEqual("Chambre", Text("lieu"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
            yield break;
        }

        [UnityTest]
        public IEnumerator Loutil_de_test_modifie_largent_et_refuse_une_depense_impossible()
        {
            yield return Tap(Keys.f1Key);
            Assert.IsTrue(Has("test", "admin--visible"));

            Click(Root.Q<Button>("test-gagner"));
            Assert.AreEqual("600 €", Text("argent"));
            Assert.AreEqual("+100 €", Text("variation"));

            for (int i = 0; i < 4; i++) Click(Root.Q<Button>("test-depenser"));
            Assert.AreEqual("0 €", Text("argent"));
            Assert.AreEqual("-150 €", Text("variation"));

            Click(Root.Q<Button>("test-depenser"));
            Assert.AreEqual("0 €", Text("argent"));
            CollectionAssert.Contains(Notifications, "Vous n'avez pas assez d'argent.");

            yield return Tap(Keys.f1Key);
            Assert.IsFalse(Has("test", "admin--visible"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
        }

        [UnityTest]
        public IEnumerator Le_menu_pause_bloque_le_joueur_puis_le_libere()
        {
            yield return Tap(Keys.escapeKey);
            Assert.IsTrue(Has("pause", "voile--visible"));
            Assert.AreEqual(1f, Time.timeScale, "Le temps ne doit pas s'arrêter : les autres joueurs continuent.");

            Vector3 position = Player.position;
            Quaternion look = Head.rotation;
            Press(Keys.wKey);
            MoveMouse(new Vector2(200f, 50f));
            yield return Frames(20);
            Assert.Less(Vector3.Distance(position, Player.position), 0.01f);
            Assert.Less(Quaternion.Angle(look, Head.rotation), 0.01f);
            Release(Keys.wKey);
            MoveMouse(Vector2.zero);

            Click(Root.Q<Button>("pause-reprendre"));
            Assert.IsFalse(Has("pause", "voile--visible"));
            Press(Keys.wKey);
            yield return Frames(20);
            Assert.Greater(Vector3.Distance(position, Player.position), 0.3f);
        }

        [UnityTest]
        public IEnumerator Echap_ferme_loutil_de_test_sans_ouvrir_la_pause()
        {
            yield return Tap(Keys.f1Key);
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("test", "admin--visible"));
            Assert.IsFalse(Has("pause", "voile--visible"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
        }

        [UnityTest]
        public IEnumerator La_sensibilite_change_vraiment_la_vitesse_du_regard()
        {
            float saved = Game.Preferences.MouseSensitivity;
            try
            {
                Root.Q<Slider>("sensibilite").value = 2f;
                Assert.AreEqual("2,0", Text("sensibilite-valeur"));
                float before = Player.eulerAngles.y;
                MoveMouse(new Vector2(100f, 0f));
                yield return null;
                MoveMouse(Vector2.zero);
                yield return null;
                Assert.AreEqual(18f, Mathf.DeltaAngle(before, Player.eulerAngles.y), 0.1f);
            }
            finally
            {
                Game.Preferences.MouseSensitivity = saved;
            }
        }

        [UnityTest]
        public IEnumerator Les_reglages_du_menu_pause_agissent_tout_de_suite()
        {
            LocalPreferences preferences = Game.Preferences;
            (float effects, float field, bool inverted, bool goal) = (preferences.Effects, preferences.FieldOfView, preferences.IsMouseInverted, preferences.ShowsObjective);
            try
            {
                yield return Tap(Keys.escapeKey);
                Click(Root.Q<Button>("pause-parametres"));
                Root.Q<Slider>("effets").value = 0.4f;
                Assert.AreEqual("40 %", Text("effets-valeur"));
                Root.Q<Slider>("champ").value = 90f;
                Click(Root.Q<Button>("inverser"));
                Assert.AreNotEqual(inverted, preferences.IsMouseInverted);
                if (!goal) Click(Root.Q<Button>("voir-objectif"));
                Click(Root.Q<Button>("voir-objectif"));
                Assert.AreEqual(DisplayStyle.None, Root.Q("objectif").resolvedStyle.display);
                Click(Root.Q<Button>("pause-reprendre"));
                yield return Frames(60);
                Assert.AreEqual(90f, Game.Player.ViewCamera.fieldOfView, 0.5f);
            }
            finally
            {
                (preferences.Effects, preferences.FieldOfView, preferences.IsMouseInverted, preferences.ShowsObjective) = (effects, field, inverted, goal);
            }
        }

        [UnityTest]
        public IEnumerator Un_message_disparait_tout_seul_et_ne_se_repete_pas()
        {
            Game.Notifications.Post("Essai");
            Game.Notifications.Post("Essai");
            Assert.AreEqual(1, Notifications.Count(text => text == "Essai"));
            float limit = Time.realtimeSinceStartup + 6f;
            while (Notifications.Contains("Essai") && Time.realtimeSinceStartup < limit) yield return null;
            CollectionAssert.DoesNotContain(Notifications, "Essai");
        }
    }
}
