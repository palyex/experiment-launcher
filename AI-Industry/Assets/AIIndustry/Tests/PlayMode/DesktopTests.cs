using System.Collections;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>Le bureau de l'ordinateur et ses applications.</summary>
    public class DesktopTests : GameSceneTest
    {
        private static readonly string[] Apps = { "boutique", "atelier", "energie", "terminal", "moniteur", "banque", "guide", "reglages" };

        private void OpenDesktop()
        {
            Device("ordinateur").Interact(Game.Gateway);
            Game.Screens.Open(GameScreen.PersonalDesktop);
        }

        private static void MouseClick(VisualElement target, int count)
        {
            var system = new Event { type = EventType.MouseUp, button = 0, clickCount = count, mousePosition = target.worldBound.center };
            using ClickEvent click = ClickEvent.GetPooled();
            var pointer = PointerUpEvent.GetPooled(system);
            // Un ClickEvent fabriqué garde le nombre de clics de l'événement d'origine.
            typeof(PointerEventBase<ClickEvent>).GetProperty("clickCount")!.SetValue(click, pointer.clickCount);
            pointer.Dispose();
            click.target = target;
            target.SendEvent(click);
        }

        [UnityTest]
        public IEnumerator Un_double_clic_ouvre_chaque_application()
        {
            OpenDesktop();
            yield return null;
            Assert.IsFalse(Game.Player.Input.GameplayEnabled);
            foreach (string app in Apps)
            {
                Button icon = Root.Q<Button>($"icone-{app}");
                MouseClick(icon, 1);
                Assert.IsNull(Root.Q($"fenetre-{app}"), "Un seul clic sélectionne.");
                Assert.IsTrue(icon.ClassListContains("icone--choisie"));
                MouseClick(icon, 2);
                yield return null;
                Assert.IsNotNull(Root.Q($"fenetre-{app}"), app);
                Assert.IsTrue(Has($"fenetre-{app}", "fenetre--devant"));
                Rect window = Root.Q($"fenetre-{app}").worldBound, desk = Root.Q("bureau").worldBound;
                Assert.IsTrue(window.xMin >= -1f && window.yMin >= -1f && window.xMax <= desk.xMax + 1f && window.yMax <= desk.yMax + 1f, $"{app} sort de l'écran.");
            }
        }

        [UnityTest]
        public IEnumerator Les_fenetres_se_reduisent_sagrandissent_et_se_ferment()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-banque"));
            Click(Root.Q<Button>("icone-guide"));
            Assert.IsFalse(Has("fenetre-banque", "fenetre--devant"));
            Click(Root.Q<Button>("tache-banque"));
            Assert.IsTrue(Has("fenetre-banque", "fenetre--devant"));
            Click(Root.Q<Button>("tache-banque"));
            Assert.AreEqual(DisplayStyle.None, Root.Q("fenetre-banque").style.display.value);
            Click(Root.Q<Button>("tache-banque"));
            Click(Root.Q<Button>("agrandir-banque"));
            yield return Frames(2);
            Assert.AreEqual(Root.Q("bureau").worldBound.width, Root.Q("fenetre-banque").worldBound.width, 1f);

            yield return Tap(Keys.escapeKey);
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Assert.IsNotNull(Root.Q("fenetre-banque"), "Les fenêtres attendent le retour du joueur.");
            Click(Root.Q<Button>("fermer-banque"));
            Assert.IsNull(Root.Q("fenetre-banque"));
            Assert.IsTrue(Has("fenetre-guide", "fenetre--devant"));
        }

        [UnityTest]
        public IEnumerator La_boutique_verrouille_previent_et_cherche()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Click(Root.Q<Button>("categorie-GraphicsCard"));
            Assert.IsNotNull(Root.Q("acheter-graphique-2"));
            Assert.IsNull(Root.Q("acheter-graphique-8"), "Verrouillé par le niveau.");
            Click(Root.Q<Button>("article-graphique-8"));
            Assert.AreEqual("Niveau 3 demandé", Text("produit-verdict"));
            Click(Root.Q<Button>("produit-retour"));
            Click(Root.Q<Button>("article-graphique-pro-96"));
            Assert.AreEqual("Entrepôt demandé", Text("produit-verdict"));

            Root.Q<TextField>("boutique-recherche").value = "nivor 4";
            yield return Frames(2);
            Assert.IsNotNull(Root.Q("article-processeur-4"));
            Assert.IsNull(Root.Q("article-graphique-2"));

            Click(Root.Q<Button>("categorie-GraphicsCard"));
            for (int i = 0; i < 12; i++) Click(Root.Q<Button>("acheter-graphique-2"));
            Assert.AreEqual("441 €", Text("panier-total"), "Neuf colis au plus par livraison.");
            Click(Root.Q<Button>("panier-commander"));
            Assert.AreEqual("59 €", Text("argent"));
        }

        [UnityTest]
        public IEnumerator Un_panier_trop_cher_ne_part_pas()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Click(Root.Q<Button>("categorie-GraphicsCard"));
            for (int i = 0; i < 4; i++) Click(Root.Q<Button>("acheter-graphique-4"));
            Assert.IsFalse(Root.Q<Button>("panier-commander").enabledSelf);
            Assert.IsNotNull(Root.Q(className: "panier__manque"));
            yield break;
        }

        [UnityTest]
        public IEnumerator On_entraine_puis_on_publie_une_IA_depuis_latelier()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-atelier"));
            Click(Root.Q<Button>("domaine-Code"));
            Click(Root.Q<Button>("taille-Medium"));
            Assert.IsFalse(Root.Q<Button>("atelier-lancer").enabledSelf, "Pas assez de mémoire.");
            Assert.IsNotEmpty(Text("atelier-probleme"));
            Click(Root.Q<Button>("taille-Small"));
            Root.Q<TextField>("atelier-nom").value = "Ma première IA";
            yield return Frames(2);
            Click(Root.Q<Button>("atelier-lancer"));
            Assert.AreEqual("Ma première IA", Profile.Lab.Training.Name);
            Time.captureDeltaTime = 0.25f;
            for (int i = 0; i < 1000 && Profile.Lab.Training != null; i++) yield return null;
            Time.captureDeltaTime = 1f / 60f;
            Assert.AreEqual(1, Profile.Lab.Models.Count);
            Click(Root.Q<Button>("publier-Ma première IA"));
            Assert.IsTrue(Profile.Lab.Models[0].IsPublished);
            Assert.IsNotEmpty(Text("atelier-revenu"));
            long before = Profile.Wallet.Balance.Cents;
            yield return Frames(620);
            Assert.Greater(Profile.Wallet.Balance.Cents, before);
        }

        [UnityTest]
        public IEnumerator Le_terminal_execute_les_commandes_tapees()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-terminal"));
            yield return Frames(2);
            string[] Lines() => Root.Q("terminal-sortie").Query<Label>().ToList().Select(label => label.text).ToArray();
            void Type(string command)
            {
                TextField field = Root.Q<TextField>("terminal-saisie");
                field.value = command;
                using KeyDownEvent enter = KeyDownEvent.GetPooled('\0', KeyCode.Return, EventModifiers.None);
                enter.target = field;
                field.SendEvent(enter);
            }

            Type("entrainer Pixel image petite");
            Assert.AreEqual(AiKind.Image, Profile.Lab.Training?.Kind);
            CollectionAssert.Contains(Lines(), "Entraînement de Pixel lancé.");
            Type("bidule");
            CollectionAssert.Contains(Lines(), "Commande inconnue : bidule. Tapez « aide ».");
            Type("publier Fantome");
            Assert.IsTrue(Lines().Last().StartsWith("Cette IA n'existe pas"));
            Type("ouvrir banque");
            Assert.IsNotNull(Root.Q("fenetre-banque"));
            Type("effacer");
            Assert.AreEqual(0, Lines().Length);
        }

        [UnityTest]
        public IEnumerator Le_fond_decran_choisi_est_garde()
        {
            int saved = Game.Preferences.Wallpaper;
            try
            {
                OpenDesktop();
                Click(Root.Q<Button>("icone-reglages"));
                Click(Root.Q<Button>("fond-2"));
                Assert.AreEqual(2, Game.Preferences.Wallpaper);
                Assert.IsTrue(Has("fond-2", "fond--choisi"));
            }
            finally
            {
                Game.Preferences.Wallpaper = saved;
            }
            yield break;
        }
    }
}
