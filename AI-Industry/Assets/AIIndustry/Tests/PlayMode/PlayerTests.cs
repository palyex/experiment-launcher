using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AIIndustry.Tests
{
    public class PlayerTests : GameSceneTest
    {
        [UnityTest]
        public IEnumerator Avancer_deplace_le_joueur_dans_la_direction_du_regard()
        {
            Vector3 start = Player.position, forward = Player.forward;
            Press(Keys.wKey);
            yield return Frames(20);
            Release(Keys.wKey);
            Vector3 move = Player.position - start;
            Assert.Greater(Vector3.Dot(move, forward), 0.5f);
            Assert.Less(Vector3.Cross(move, forward).magnitude, 0.05f);

            yield return Frames(20);
            Vector3 stopped = Player.position;
            yield return Frames(10);
            Assert.Less(Vector3.Distance(stopped, Player.position), 0.001f, "Le joueur doit s'arrêter net.");
        }

        [UnityTest]
        public IEnumerator Courir_est_plus_rapide_que_marcher()
        {
            yield return StandAndLookAt(new Vector3(-0.9f, 0f, -1.4f), new Vector3(-0.9f, 1.64f, 1f));
            Press(Keys.wKey);
            yield return Frames(24);
            float walked = Player.position.z + 1.4f;
            Release(Keys.wKey);
            yield return StandAndLookAt(new Vector3(-0.9f, 0f, -1.4f), new Vector3(-0.9f, 1.64f, 1f));
            Press(Keys.leftShiftKey);
            Press(Keys.wKey);
            yield return Frames(24);
            Assert.Greater(Player.position.z + 1.4f, walked * 1.4f);
        }

        [UnityTest]
        public IEnumerator Impossible_de_sortir_de_la_chambre_meme_en_courant_et_en_sautant()
        {
            Press(Keys.leftShiftKey);
            Press(Keys.wKey);
            for (int angle = 0; angle < 360; angle += 30)
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                yield return StandAndLookAt(new Vector3(0f, 0.02f, -0.5f), new Vector3(0f, 1.66f, -0.5f) + direction * 5f);
                for (int i = 0; i < 90; i++)
                {
                    if (i % 45 == 0) Press(Keys.spaceKey);
                    if (i % 45 == 5) Release(Keys.spaceKey);
                    yield return null;
                    Vector3 p = Player.position;
                    Assert.IsTrue(Mathf.Abs(p.x) < 2.2f && Mathf.Abs(p.z) < 1.9f && p.y > -0.05f && p.y < 1.4f, $"Sorti vers {angle}° : {p}");
                }
            }
        }

        [UnityTest]
        public IEnumerator Le_saut_monte_a_la_bonne_hauteur_puis_retombe()
        {
            float ground = Player.position.y, highest = ground;
            yield return Tap(Keys.spaceKey);
            for (int i = 0; i < 60; i++)
            {
                highest = Mathf.Max(highest, Player.position.y);
                yield return null;
            }
            Assert.AreEqual(0.55f, highest - ground, 0.06f);
            Assert.AreEqual(ground, Player.position.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Le_regard_est_bloque_a_la_verticale()
        {
            MoveMouse(new Vector2(0f, 100000f));
            yield return Frames(2);
            Assert.AreEqual(-86f, Mathf.DeltaAngle(0f, Head.localEulerAngles.x), 0.1f);
            MoveMouse(new Vector2(0f, -100000f));
            yield return Frames(2);
            Assert.AreEqual(86f, Mathf.DeltaAngle(0f, Head.localEulerAngles.x), 0.1f);
        }
    }
}
