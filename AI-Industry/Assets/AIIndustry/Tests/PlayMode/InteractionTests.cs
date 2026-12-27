using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AIIndustry.Tests
{
    public class InteractionTests : GameSceneTest
    {
        private static readonly Vector3 NearSwitch = new Vector3(-0.3f, 0f, -0.9f);
        private static readonly Vector3 NearDesk = new Vector3(0.95f, 0f, -0.45f);
        private static readonly Vector3 NearLamp = new Vector3(0.95f, 0f, 0.95f);

        private static Light LightOf(string group) =>
            Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(light => light.name == "Lumiere" && light.transform.IsChildOf(GameObject.Find(group).transform));

        private static string MaterialOf(string path) => GameObject.Find(path).GetComponent<Renderer>().sharedMaterials[0].name;

        [UnityTest]
        public IEnumerator Linterrupteur_allume_le_plafonnier_et_linvite_suit()
        {
            Light ceiling = LightOf("Plafonnier");
            Assert.IsFalse(ceiling.enabled);

            yield return StandAndLookAt(NearSwitch, Device("plafonnier").GetComponent<Collider>().bounds.center);
            Assert.IsTrue(Has("invite", "invite--visible"));
            Assert.AreEqual("Allumer", Text("invite-action"));
            Assert.AreEqual("Plafonnier", Text("invite-objet"));

            yield return Tap(Keys.eKey);
            Assert.IsTrue(ceiling.enabled);
            Assert.AreEqual("Éteindre", Text("invite-action"));

            yield return Tap(Keys.eKey);
            Assert.IsFalse(ceiling.enabled);
        }

        [UnityTest]
        public IEnumerator Lordinateur_sallume_et_la_multiprise_le_coupe()
        {
            const string screen = "Bureau/Ecran/Dalle";
            Assert.AreEqual("Ecran_Eteint", MaterialOf(screen));
            yield return Use("ordinateur", NearDesk);
            Assert.AreEqual("Ecran_Allume", MaterialOf(screen));

            yield return Use("multiprise", NearDesk);
            Assert.AreEqual("Ecran_Eteint", MaterialOf(screen));

            // Sans courant : refus expliqué au joueur
            yield return Use("ordinateur", NearDesk);
            Assert.AreEqual("Ecran_Eteint", MaterialOf(screen));
            CollectionAssert.Contains(Notifications, "Pas de courant. Allumez d'abord la multiprise.");

            // Le courant revient : l'ordinateur attend qu'on le rallume
            yield return Use("multiprise", NearDesk);
            Assert.AreEqual("Ecran_Eteint", MaterialOf(screen));
            yield return Use("ordinateur", NearDesk);
            Assert.AreEqual("Ecran_Allume", MaterialOf(screen));
        }

        [UnityTest]
        public IEnumerator La_lampe_de_bureau_se_rallume_avec_la_multiprise()
        {
            Light lamp = LightOf("Lampe_Bureau");
            yield return Use("lampe-bureau", NearLamp);
            Assert.IsTrue(lamp.enabled);
            yield return Use("multiprise", NearDesk);
            Assert.IsFalse(lamp.enabled);
            yield return Use("multiprise", NearDesk);
            Assert.IsTrue(lamp.enabled);
        }

        [UnityTest]
        public IEnumerator La_lampe_de_chevet_fonctionne()
        {
            yield return Use("lampe-chevet", new Vector3(-0.6f, 0f, 0.7f));
            Assert.IsTrue(LightOf("Lampe_Chevet").enabled);
        }

        [UnityTest]
        public IEnumerator La_porte_explique_pourquoi_elle_reste_fermee()
        {
            yield return StandAndLookAt(new Vector3(-0.9f, 0f, -0.9f), new Vector3(-0.9f, 1.2f, -1.9f));
            Assert.AreEqual("Porte", Text("invite-objet"));
            yield return Tap(Keys.eKey);
            CollectionAssert.Contains(Notifications, "Votre chambre est votre seul local pour l'instant.");
        }

        [UnityTest]
        public IEnumerator Un_objet_trop_loin_ou_cache_nest_pas_utilisable()
        {
            Vector3 wallSwitch = Device("plafonnier").GetComponent<Collider>().bounds.center;
            yield return StandAndLookAt(new Vector3(-0.3f, 0f, 1.1f), wallSwitch);
            Assert.IsNull(Game.Player.Interactor.Target, "Trop loin.");

            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.transform.position = new Vector3(-0.3f, 1.3f, -1.45f);
            obstacle.transform.localScale = new Vector3(1f, 1f, 0.05f);
            yield return StandAndLookAt(NearSwitch, wallSwitch);
            Assert.IsNull(Game.Player.Interactor.Target, "Caché derrière un obstacle.");
        }

        [UnityTest]
        public IEnumerator La_surbrillance_disparait_quand_on_regarde_ailleurs()
        {
            Renderer[] renderers = Device("plafonnier").HighlightRenderers;
            yield return StandAndLookAt(NearSwitch, Device("plafonnier").GetComponent<Collider>().bounds.center);
            Assert.IsTrue(renderers.All(item => item.sharedMaterials.Length == 2));
            yield return Tap(Keys.eKey);
            yield return StandAndLookAt(NearSwitch, new Vector3(-0.3f, 2.5f, 1f));
            Assert.IsTrue(renderers.All(item => item.sharedMaterials.Length == 1));
        }
    }
}
