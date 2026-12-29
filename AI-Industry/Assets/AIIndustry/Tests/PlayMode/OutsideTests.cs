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
    /// <summary>La porte, le parking, la rue, la camionnette et les sons.</summary>
    public class OutsideTests : GameSceneTest
    {
        private static readonly Vector3 NearDoor = new Vector3(-0.9f, 0.02f, -0.75f);

        private SoundId? LastSound => Game.Sounds.LastPlayed;

        private IEnumerator WalkFor(int frames)
        {
            Press(Keys.wKey);
            yield return Frames(frames);
            Release(Keys.wKey);
            yield return Frames(15);
        }

        [UnityTest]
        public IEnumerator On_ouvre_la_porte_et_on_sort_a_pied_jusqua_la_route()
        {
            yield return StandAndLookAt(NearDoor, new Vector3(-0.9f, 1.4f, -1.9f));
            Assert.AreEqual("Ouvrir", Text("invite-action"));
            yield return WalkFor(60);
            Assert.Greater(Player.position.z, -1.9f, "Fermée, la porte arrête le joueur.");

            yield return StandAndLookAt(NearDoor, new Vector3(-0.9f, 1.4f, -1.9f));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(SoundId.PorteOuvre, LastSound);
            yield return Frames(40);
            yield return StandAndLookAt(NearDoor, new Vector3(-0.9f, 1.62f, -12f));
            yield return WalkFor(110);
            Assert.Less(Player.position.z, -3f, "Ouverte, elle laisse passer.");
            Assert.AreEqual(SoundId.PasDur, LastSound);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("Dehors", Text("lieu"));

            yield return WalkFor(260);
            Assert.Less(Player.position.z, -10.4f, "On atteint la route sans être bloqué.");
            Assert.Greater(Player.position.y, -0.3f);
        }

        [UnityTest]
        public IEnumerator On_rentre_et_on_referme_derriere_soi()
        {
            Device("porte").Interact(Game.Gateway);
            yield return Frames(40);
            yield return StandAndLookAt(new Vector3(-0.9f, 0f, -4f), new Vector3(-0.9f, 1.55f, 0f));
            yield return WalkFor(100);
            Assert.IsTrue(Game.Space.Contains(Player.position));
            Assert.AreEqual(SoundId.PasBois, LastSound);
            yield return StandAndLookAt(NearDoor, Device("porte").GetComponent<Collider>().bounds.center);
            Assert.AreEqual("Fermer", Text("invite-action"));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(SoundId.PorteFerme, LastSound);
            Assert.IsFalse(Device("porte").State.IsOn);
        }

        [UnityTest]
        public IEnumerator Impossible_de_quitter_le_quartier_autrement_que_par_la_rue()
        {
            Press(Keys.leftShiftKey);
            var starts = new[] { new Vector3(-54f, 0.1f, 4f), new Vector3(54f, 0.1f, 4f), new Vector3(30f, 0.1f, 111f), new Vector3(3f, 0.1f, -84f), new Vector3(0f, 0.1f, 118f), new Vector3(46f, 0.1f, 80f) };
            var directions = new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.forward, Vector3.right };
            for (int i = 0; i < starts.Length; i++)
            {
                yield return StandAndLookAt(starts[i], starts[i] + Vector3.up * 1.64f + directions[i] * 20f);
                Press(Keys.wKey);
                for (int frame = 0; frame < 150; frame++)
                {
                    if (frame % 45 == 0) Press(Keys.spaceKey);
                    if (frame % 45 == 5) Release(Keys.spaceKey);
                    yield return null;
                }
                Release(Keys.wKey);
                Vector3 p = Player.position;
                Assert.IsTrue(Mathf.Abs(p.x) < 58.6f && p.z < 127.5f && p.z > -88.6f && p.y > -0.3f && p.y < 1.5f, $"Sorti du quartier : {p}");
            }
        }

        [UnityTest]
        public IEnumerator La_camionnette_vient_livrer_puis_repart()
        {
            var van = Object.FindFirstObjectByType<DeliveryVan>();
            Assert.IsFalse(van.IsVisible);
            Game.Gateway.Send(new OrderCommand("stockage-256"));
            Assert.AreEqual(SoundId.Achat, LastSound);
            Game.Gateway.TryGetProfile(Game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile);
            for (int i = 0; i < 600 && profile.Hardware.Items[0].Place == ItemPlace.InTransit; i++) yield return null;
            Assert.AreEqual(SoundId.Livraison, LastSound);
            Assert.IsTrue(van.IsVisible);
            Assert.Less(Mathf.Abs(van.transform.position.x - 1.2f), 0.6f, "Elle est arrêtée devant le parking quand le colis arrive.");
            CollectionAssert.Contains(Notifications, "Un livreur a déposé vos colis sur le parking.");
            yield return Frames(560);
            Assert.IsFalse(van.IsVisible, "Elle repart ensuite.");
            string first = van.Current.company;
            Game.Gateway.Send(new OrderCommand("stockage-256"));
            for (int i = 0; i < 600 && !van.IsVisible; i++) yield return null;
            Assert.IsTrue(van.IsVisible);
            Assert.AreNotEqual(first, van.Current.company, "Chaque livreur a son véhicule.");
        }

        [UnityTest]
        public IEnumerator Le_souffle_de_lordinateur_suit_son_etat()
        {
            AudioSource fan = GameObject.Find("Bureau/Ordinateur/Souffle").GetComponent<AudioSource>();
            Assert.IsFalse(fan.isPlaying);
            Device("ordinateur").Interact(Game.Gateway);
            yield return Frames(170);
            Assert.IsTrue(fan.isPlaying);
            Device("multiprise").Interact(Game.Gateway);
            yield return Frames(170);
            Assert.IsFalse(fan.isPlaying);
        }

        [UnityTest]
        public IEnumerator Le_volume_se_regle_dans_le_menu()
        {
            float saved = Game.Preferences.Volume;
            try
            {
                Root.Q<Slider>("volume").value = 0.25f;
                Assert.AreEqual("25 %", Text("volume-valeur"));
                Assert.AreEqual(0.25f, AudioListener.volume, 0.001f);
            }
            finally
            {
                Game.Preferences.Volume = saved;
            }
            yield break;
        }

        [Test]
        public void Chaque_son_a_au_moins_un_enregistrement()
        {
            var library = Resources.FindObjectsOfTypeAll<SoundLibrary>().First();
            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
                Assert.IsTrue(library.Find(id).clips.Length > 0 && library.Find(id).clips.All(clip => clip != null), id.ToString());
        }
    }
}
