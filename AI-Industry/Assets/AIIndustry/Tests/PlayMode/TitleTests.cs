using System.Collections;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>Le menu d'accueil : on y arrive au lancement, on y revient depuis la pause, et le temps y est arrêté.</summary>
    public class TitleTests : GameSceneTest
    {
        private static Camera TitleCamera => Object.FindFirstObjectByType<TitleCamera>().GetComponent<Camera>();
        private bool IsShown(string name) => Root.Q(name).resolvedStyle.display == DisplayStyle.Flex;

        private IEnumerator OpenAtTitle()
        {
            GameBootstrap.StartsAtTitle = true;
            yield return ReopenGame();
            yield return Frames(30);
        }

        [UnityTest]
        public IEnumerator On_passe_par_le_menu_puis_on_entre_dans_sa_partie()
        {
            Game.Gateway.Send(new OrderCommand("cordon-2"));
            Money money = Profile.Wallet.Balance;
            yield return new WaitForSeconds(2.5f); // la partie s'enregistre
            yield return OpenAtTitle();

            Assert.IsTrue(Game.IsAtTitle);
            Assert.IsTrue(IsShown("accueil"));
            Assert.IsTrue(TitleCamera.enabled);
            Assert.IsFalse(Game.Player.ViewCamera.enabled);
            Assert.IsNotNull(Root.Q("accueil-solo").Query<Label>().Where(label => label.text == "Continuer en solo").First());
            double left = Profile.Hardware.Items[0].SecondsLeft, hour = Game.Gateway.World.Hour;
            Vector3 feet = Player.position;
            Press(Keys.wKey);
            yield return Frames(60);
            Release(Keys.wKey);
            Assert.AreEqual(left, Profile.Hardware.Items[0].SecondsLeft, "Le temps est arrêté.");
            Assert.AreEqual(hour, Game.Gateway.World.Hour);
            Assert.Less(Vector3.Distance(feet, Player.position), 0.02f);

            // Réglages, puis retour au menu, à la souris comme au clavier.
            Click(Root.Q<Button>("accueil-reglages"));
            yield return Frames(3);
            Assert.AreEqual("Réglages", Text("pause-titre"));
            Assert.IsTrue(IsShown("qualite"));
            Assert.IsFalse(IsShown("pause-partie"));
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("pause", "voile--visible"));
            Assert.IsTrue(IsShown("accueil"));
            yield return Tap(Keys.bKey);
            Assert.IsFalse(IsShown("bureau"));

            Click(Root.Q<Button>("accueil-solo"));
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Frames(3);
            Assert.IsFalse(Game.IsAtTitle);
            Assert.IsFalse(IsShown("accueil"));
            Assert.IsTrue(Game.Player.ViewCamera.enabled);
            Assert.IsFalse(TitleCamera.enabled);
            Assert.AreEqual(money, Profile.Wallet.Balance);
            yield return Frames(60);
            Assert.Less(Profile.Hardware.Items[0].SecondsLeft, left, "Le temps repart.");
        }

        [UnityTest]
        public IEnumerator Une_nouvelle_partie_propose_de_commencer_et_on_revient_au_menu_par_la_pause()
        {
            yield return OpenAtTitle();
            Assert.IsNotNull(Root.Q("accueil-solo").Query<Label>().Where(label => label.text == "Commencer").First());
            Click(Root.Q<Button>("accueil-solo"));
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Tap(Keys.escapeKey);
            Assert.AreEqual("Pause", Text("pause-titre"));
            LocalGame before = Game;
            Click(Root.Q<Button>("pause-menu"));
            float end = Time.realtimeSinceStartup + 12f;
            while (Object.FindFirstObjectByType<GameBootstrap>() is not { Game: { } } next || next.Game == before)
            {
                Assert.Less(Time.realtimeSinceStartup, end);
                yield return null;
            }
            FindGame();
            yield return Frames(5);
            Assert.IsTrue(Game.IsAtTitle);
            Assert.IsNotNull(Root.Q("accueil-solo").Query<Label>().Where(label => label.text == "Continuer en solo").First());
        }

        [UnityTest]
        public IEnumerator On_ouvre_sa_partie_a_plusieurs_depuis_le_menu()
        {
            string name = PlayerPrefs.GetString("AIIndustry.Pseudo", "");
            yield return OpenAtTitle();
            Click(Root.Q<Button>("accueil-amis"));
            yield return Frames(3);
            Assert.IsTrue(Has("amis", "voile--visible"));
            Root.Q<TextField>("amis-nom").value = "Léa";
            LocalGame before = Game;
            Click(Root.Q<Button>("amis-ouvrir"));
            float end = Time.realtimeSinceStartup + 12f;
            while (Multiplayer.Current == null || Object.FindFirstObjectByType<GameBootstrap>()?.Game is not { } game || game == before)
            {
                Assert.Less(Time.realtimeSinceStartup, end);
                yield return null;
            }
            FindGame();
            yield return Frames(5);
            Assert.IsFalse(Game.IsAtTitle, "À plusieurs, on entre directement.");
            Assert.IsTrue(Game.Player.ViewCamera.enabled);
            PlayerPrefs.SetString("AIIndustry.Pseudo", name);
        }
    }
}
