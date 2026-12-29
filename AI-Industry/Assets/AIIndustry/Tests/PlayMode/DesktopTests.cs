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
        private static readonly string[] Apps = { "boutique", "atelier", "clients", "energie", "immobilier", "style", "terminal", "moniteur", "banque", "guide", "reglages", "carte", "region", "menuisier", "equipe" };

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
            for (int i = 0; i < 15; i++) Click(Root.Q<Button>("acheter-graphique-2"));
            Assert.AreEqual("588 €", Text("panier-total"), "Douze colis au plus par livraison.");
            Assert.IsFalse(Root.Q<Button>("panier-commander").enabledSelf);
            Game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(100)));
            Assert.IsTrue(Root.Q<Button>("panier-commander").enabledSelf, "Le bouton suit le solde sans rouvrir la page.");
            Click(Root.Q<Button>("panier-commander"));
            Assert.AreEqual("12 €", Text("argent"));
        }

        [UnityTest]
        public IEnumerator Les_modeles_tournent_en_3D_dans_la_boutique()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            yield return Frames(4);
            ShopStudio studio = Game.ShopStudio;
            StringAssert.StartsWith("kit-", studio.StageId, "Un PC monté tourne dans la vitrine.");
            Assert.IsNotNull(Root.Q("boutique-scene").resolvedStyle.backgroundImage.renderTexture);

            Click(Root.Q<Button>("categorie-GraphicsCard"));
            yield return Frames(4);
            Assert.IsNull(studio.StageId, "Un rayon n'a pas de scène.");
            Button card = Root.Q<Button>("article-graphique-4");
            using (PointerEnterEvent enter = PointerEnterEvent.GetPooled())
            {
                enter.target = card;
                card.SendEvent(enter);
            }
            // L'interface compte en temps réel, pas en temps de jeu.
            for (float end = Time.realtimeSinceStartup + 3f; studio.ShelfId == null && Time.realtimeSinceStartup < end;) yield return null;
            Assert.AreEqual("graphique-4", studio.ShelfId, "La carte survolée tourne.");
            using (PointerLeaveEvent leave = PointerLeaveEvent.GetPooled())
            {
                leave.target = card;
                card.SendEvent(leave);
            }
            yield return Frames(2);
            Assert.IsNull(studio.ShelfId);

            Click(card);
            yield return Frames(4);
            Assert.AreEqual("graphique-4", studio.StageId);
            Click(Root.Q<Button>("scene-pres"));
            Click(Root.Q<Button>("scene-pres"));
            Assert.Less(studio.Zoom, 0.6f, "On s'approche.");
            Click(Root.Q<Button>("scene-centre"));
            Assert.AreEqual(1f, studio.Zoom, 0.001f);
            Click(Root.Q<Button>("fermer-boutique"));
            yield return Frames(2);
            Assert.IsFalse(studio.gameObject.activeSelf, "Rien ne tourne quand la boutique est fermée.");
        }

        [UnityTest]
        public IEnumerator La_boutique_propose_ce_quil_manque_au_PC()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Assert.IsNull(Root.Q("boutique-manque"), "Pas encore de PC en chantier.");
            Game.Gateway.Send(new OrderCommand(new[] { "boitier-recup" }));
            yield return new WaitForSeconds((float)PlayerHardware.DeliverySeconds + 1f);
            Game.Gateway.Send(new PickUpParcelsCommand());
            Game.Gateway.Send(new PlaceHeldCommand(new Placement(0.6, 0, 0.4, 0)));
            Game.Gateway.Send(new OpenBoxCommand(Profile.Hardware.Items[0].Id));
            Game.Gateway.Send(new PlaceHeldCommand(new Placement(0.6, 0, 0.4, 0)));
            Assert.AreEqual(1, Profile.Hardware.Computers.Count);
            yield return Frames(4);
            Assert.IsNotNull(Root.Q("boutique-manque"));
            Assert.IsNotNull(Root.Q("article-carte-mere-a3"), "La carte mère qui va dans ce boîtier.");
            Assert.IsTrue(Root.Q("categorie-Case").ClassListContains("rayon--complet"));
            Assert.IsTrue(Root.Q("categorie-Processor").ClassListContains("rayon--manque"));
        }

        [UnityTest]
        public IEnumerator On_revient_a_sa_recherche_apres_une_fiche()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            TextField search = Root.Q<TextField>("boutique-recherche");
            search.value = "oréa 4";
            yield return Frames(2);
            Click(Root.Q<Button>("article-graphique-4"));
            yield return Frames(2);
            Assert.IsNotNull(Root.Q("produit-ajouter"));
            Click(Root.Q<Button>("produit-retour"));
            yield return Frames(2);
            Assert.AreEqual("oréa 4", search.value, "La recherche est toujours là.");
            Assert.IsNotNull(Root.Q("article-graphique-4"));
            Click(Root.Q<Button>("categorie-Case"));
            Assert.AreEqual("", search.value, "Choisir un rayon termine la recherche.");
        }

        [UnityTest]
        public IEnumerator Un_panier_trop_cher_ne_part_pas()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Click(Root.Q<Button>("categorie-GraphicsCard"));
            for (int i = 0; i < 4; i++) Click(Root.Q<Button>("acheter-graphique-4"));
            Assert.IsFalse(Root.Q<Button>("panier-commander").enabledSelf);
            StringAssert.StartsWith("Il manque", Root.Q<Label>(className: "caisse__manque--alerte").text);
            yield break;
        }

        [UnityTest]
        public IEnumerator La_boutique_rappelle_les_cables_oublies()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-boutique"));
            Click(Root.Q<Button>("kit-recup"));
            Assert.IsNotNull(Root.Q("panier-cables"));
            Click(Root.Q<Button>("panier-ajouter-cables"));
            Assert.IsNull(Root.Q("panier-cables"));
            Click(Root.Q<Button>("panier-commander"));
            Assert.IsTrue(Profile.Hardware.Items.Any(item => item.Product.Category == ComponentCategory.PowerCord));
            Assert.IsTrue(Profile.Hardware.Items.Any(item => item.Product.Category == ComponentCategory.NetworkCable));
            yield break;
        }

        [UnityTest]
        public IEnumerator La_tablette_souvre_partout_sans_ordinateur()
        {
            yield return Tap(Keys.bKey);
            Assert.IsTrue(Has("bureau", "bureau--visible"));
            Assert.IsTrue(Has("bureau", "bureau--tablette"));
            foreach (string app in new[] { "carte", "clients", "energie", "banque", "vehicules", "guide", "reglages" })
                Assert.AreEqual(DisplayStyle.Flex, Root.Q<Button>("icone-" + app).resolvedStyle.display, app);
            foreach (string app in new[] { "boutique", "atelier", "occasion", "immobilier", "region", "style", "bonus", "moniteur", "terminal" })
            {
                Assert.AreEqual(DisplayStyle.None, Root.Q<Button>("icone-" + app).resolvedStyle.display, app);
                Assert.AreEqual(DisplayStyle.None, Root.Q<Button>("tache-" + app).resolvedStyle.display, app);
            }
            Click(Root.Q<Button>("icone-carte"));
            yield return Frames(30);
            Assert.IsNotNull(Root.Q("fenetre-carte"), "Elle ne dépend d'aucun ordinateur allumé.");
            Click(Root.Q<Button>("resume-ia"));
            yield return Frames(3);
            Assert.IsNull(Root.Q("fenetre-atelier"), "L'Atelier IA demande l'ordinateur.");
            Assert.IsTrue(Has("bureau-avis", "bureau__avis--visible"));
            yield return Tap(Keys.escapeKey);
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);

            OpenDesktop();
            yield return Frames(3);
            Assert.AreEqual(DisplayStyle.Flex, Root.Q<Button>("icone-boutique").resolvedStyle.display, "L'ordinateur garde tout.");
        }

        [UnityTest]
        public IEnumerator Lunique_IA_est_creee_entrainee_testee_puis_amelioree()
        {
            OpenDesktop();
            Click(Root.Q<Button>("icone-atelier"));
            Click(Root.Q<Button>("domaine-Code"));
            Root.Q<TextField>("atelier-nom").value = "Ma première IA";
            yield return Frames(2);
            Click(Root.Q<Button>("atelier-creer"));
            Assert.AreEqual("Ma première IA", Text("atelier-ia"));
            Assert.AreEqual(AiKind.Code, Profile.Lab.Model.Kind);
            Click(Root.Q<Button>("atelier-lancer"));
            Assert.IsTrue(Profile.Lab.IsTraining);

            long before = Profile.Wallet.Balance.Cents;
            yield return Frames(130);
            Assert.Greater(Profile.Wallet.Balance.Cents, before, "L'entraînement rapporte chaque seconde.");
            Assert.AreEqual(Profile.Wallet.Balance.ToString().Replace('\u00A0', ' '), Text("argent"));
            Assert.IsNotEmpty(Text("revenu"));

            Time.captureDeltaTime = 0.25f;
            for (int i = 0; i < 2000 && !Profile.Lab.IsReadyToTest; i++) yield return null;
            Time.captureDeltaTime = 1f / 60f;
            yield return Frames(2);
            Assert.AreEqual(0, Profile.Lab.Model.Version, "Sans test, la version n'est pas en service.");
            Click(Root.Q<Button>("atelier-tester"));
            float limit = Time.realtimeSinceStartup + 10f;
            while (Profile.Lab.Model.Version == 0 && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(1, Profile.Lab.Model.Version);
            Assert.AreEqual("Ma première IA passe en version 1", Text("atelier-resultat"));
            Click(Root.Q<Button>("atelier-continuer"));
            Assert.AreEqual("Prochaine étape, la version 2", Text("atelier-suivante"));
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

            Type("entrainer");
            Assert.AreEqual("Créez d'abord votre IA.", Lines().Last());
            Type("creer Pixel image");
            Assert.AreEqual(AiKind.Image, Profile.Lab.Model?.Kind);
            Type("entrainer publiques");
            Assert.IsTrue(Profile.Lab.IsTraining);
            CollectionAssert.Contains(Lines(), "Entraînement de la version 1 lancé.");
            Type("bidule");
            CollectionAssert.Contains(Lines(), "Commande inconnue : bidule. Tapez « aide ».");
            Type("tester");
            Assert.AreEqual("Aucune version n'attend son test.", Lines().Last());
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
                Click(Root.Q<Button>("reglages-fond"));
                Click(Root.Q<Button>("perso-Wallpaper"));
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
