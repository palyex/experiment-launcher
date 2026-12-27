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
    /// <summary>Personnaliser son local et travailler pour des clients.</summary>
    public class StyleAndClientTests : GameSceneTest
    {
        private void OpenApp(string id)
        {
            if (!Device("ordinateur").State.IsRunning) Device("ordinateur").Interact(Game.Gateway);
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>($"icone-{id}"));
        }

        private Material[] Materials(StyleTarget target) =>
            Game.Space.Style.Surfaces.Where(surface => surface.target == target).Select(surface => surface.renderer.sharedMaterials[surface.slot]).ToArray();

        [UnityTest]
        public IEnumerator Un_style_sessaie_sachete_et_senleve()
        {
            Material[] original = Materials(StyleTarget.Walls);
            OpenApp("style");
            Click(Root.Q<Button>("perso-Walls"));
            yield return Frames(3);
            Camera view = Game.Space.Preview.GetComponent<Camera>();
            Assert.IsTrue(view.enabled, "L'aperçu filme la pièce.");

            Click(Root.Q<Button>("style-mur-ciel"));
            Assert.IsTrue(Materials(StyleTarget.Walls).All(material => material.name == "Style_mur-ciel"));
            Assert.IsNull(Profile.Style.Current(StyleTarget.Walls), "Un essai n'est pas un achat.");
            Click(Root.Q<Button>("perso-Floor"));
            CollectionAssert.AreEqual(original, Materials(StyleTarget.Walls), "Changer de rayon termine l'essai.");

            Click(Root.Q<Button>("perso-Walls"));
            Click(Root.Q<Button>("style-mur-sauge"));
            Click(Root.Q<Button>("style-acheter"));
            Assert.AreEqual("mur-sauge", Profile.Style.Current(StyleTarget.Walls).Id);
            Click(Root.Q<Button>("style-mur-ciel"));
            Click(Root.Q<Button>("bureau-quitter"));
            yield return null;
            Assert.IsFalse(view.enabled, "La caméra s'éteint quand on quitte l'ordinateur.");
            Assert.IsTrue(Materials(StyleTarget.Walls).All(material => material.name == "Style_mur-sauge"));

            Game.Gateway.Send(new ApplyStyleCommand(StyleTarget.Walls, null));
            CollectionAssert.AreEqual(original, Materials(StyleTarget.Walls));
        }

        [UnityTest]
        public IEnumerator Chaque_style_a_une_apparence_dans_chaque_local()
        {
            foreach (PlayerSpaceView space in Game.Spaces)
            {
                StyleView style = space.GetComponent<StyleView>();
                foreach (StyleTarget target in System.Enum.GetValues(typeof(StyleTarget)))
                    Assert.IsTrue(style.Surfaces.Any(surface => surface.target == target) || style.Lamps.Any(lamp => lamp.target == target), $"{space.name} {target}");
            }
            foreach (StyleDefinition definition in StyleCatalog.All)
            {
                Game.Space.Style.Try(definition.Target, definition);
                foreach (Material material in Materials(definition.Target)) Assert.IsTrue(material != null && material.name.StartsWith("Style_" + definition.Id), definition.Id);
            }
            Game.Space.Style.StopTrying();
            yield break;
        }

        [UnityTest]
        public IEnumerator La_lumiere_du_bureau_depend_du_courant()
        {
            StyleView.Lamp lamp = Game.Space.Style.Lamps.First(item => item.target == StyleTarget.DeskLight);
            Assert.IsFalse(lamp.root.activeSelf);
            Game.Gateway.Send(new BuyStyleCommand("led-bleu"));
            Assert.IsTrue(lamp.root.activeSelf && lamp.light.enabled);
            Device("multiprise").Interact(Game.Gateway);
            Assert.IsFalse(lamp.light.enabled, "Sans courant, le ruban s'éteint.");
            Device("multiprise").Interact(Game.Gateway);
            Assert.IsTrue(lamp.light.enabled);
            yield break;
        }

        [UnityTest]
        public IEnumerator On_signe_et_on_livre_un_contrat_depuis_lapplication()
        {
            OpenApp("clients");
            Assert.IsNotNull(Root.Q(className: "clients__vide"), "Sans IA, l'écran dit quoi faire.");
            Game.Gateway.Send(new CreateModelCommand("Pixel", AiKind.Voice));
            Game.Gateway.Send(new TrainVersionCommand(AiData.Public));
            Time.timeScale = 20f;
            yield return new WaitUntil(() => Profile.Lab.IsReadyToTest);
            Game.Gateway.Send(new TestVersionCommand());
            yield return new WaitUntil(() => Profile.Clients.Offers.Count > 0);
            Time.timeScale = 1f;
            yield return null;
            string client = Profile.Clients.Offers[0].Client.Id;
            Click(Root.Q<Button>($"accepter-{client}"));
            Assert.AreEqual(client, Profile.Clients.Current.Client.Id);
            Assert.IsNotNull(Root.Q("contrat-nom"));
            Assert.IsNull(Root.Q($"demande-{client}"));
            Time.timeScale = 20f;
            yield return new WaitUntil(() => Profile.Clients.Delivered == 1);
            Time.timeScale = 1f;
            Assert.IsNull(Root.Q("contrat-nom"));
            Assert.AreEqual($"{ClientCatalog.DeliveredTrust} sur 100", Text("clients-confiance"));
        }
    }
}
