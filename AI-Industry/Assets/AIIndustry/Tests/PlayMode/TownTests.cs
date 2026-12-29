using System.Collections;
using System.Linq;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AIIndustry.Tests
{
    /// <summary>Voitures des habitants et passants, dans la vraie rue.</summary>
    public class TownTests : GameSceneTest
    {
        protected override bool HasTraffic => true;

        private TownLife Town => Object.FindFirstObjectByType<TownLife>();

        // Une minute et demie de circulation, image par image : c'est long sans carte graphique.
        [UnityTest, Timeout(420000)]
        public IEnumerator Les_voitures_circulent_sans_se_rentrer_dedans_et_les_passants_se_promenent()
        {
            Vector3[] people = Town.People.Select(person => person.transform.position).ToArray();
            float[] driven = new float[Town.Cars.Count];
            Vector3[] last = Town.Cars.Select(car => car.transform.position).ToArray();
            bool hasOpened = false;
            Time.captureDeltaTime = 1f / 15f;
            for (int frame = 0; frame < 15 * 90; frame++)
            {
                yield return null;
                for (int i = 0; i < driven.Length; i++)
                {
                    Vector3 at = Town.Cars[i].transform.position;
                    if ((at - last[i]).magnitude < 5f) driven[i] += (at - last[i]).magnitude;
                    last[i] = at;
                    for (int k = 0; k < i; k++)
                    {
                        Transform a = Town.Cars[i].transform, b = Town.Cars[k].transform;
                        Vector3 gap = a.InverseTransformPoint(b.position);
                        Assert.IsFalse(Mathf.Abs(gap.x) < 1.5f && Mathf.Abs(gap.z) < 3.4f && Mathf.Abs(at.x) < 105f, $"Voitures {i} et {k} l'une dans l'autre en {at} après {frame / 15} s.");
                    }
                    foreach (Passerby person in Town.People.Where(person => person.IsOnRoad))
                    {
                        Vector3 gap = Town.Cars[i].transform.InverseTransformPoint(person.transform.position);
                        Assert.IsFalse(Mathf.Abs(gap.x) < 0.95f && Mathf.Abs(gap.z) < 2.1f, $"{person.DisplayName} renversé en {person.transform.position}.");
                    }
                }
                hasOpened |= Town.Gates.Any(gate => gate.IsOpen);
            }
            Assert.IsTrue(driven.All(length => length > 80f), "Chaque voiture roule : " + string.Join(", ", driven.Select(length => length.ToString("0"))));
            Assert.IsTrue(hasOpened, "Les barrières s'ouvrent.");
            Assert.Greater(Town.People.Where((person, i) => (person.transform.position - people[i]).magnitude > 4f).Count(), 7, "Les passants avancent.");
        }

        [UnityTest]
        public IEnumerator Une_voiture_s_arrete_devant_le_joueur_puis_klaxonne()
        {
            TrafficCar car = Town.Cars.First(item => item.Route == TownPlan.Routes[0]);
            car.Begin(TownPlan.Routes[0], 95f);
            foreach (TrafficCar other in Town.Cars.Where(item => item != car)) other.Begin(TownPlan.Routes[1], 200f);
            Vector2 at = car.Route.At(120f);
            Game.Player.GetComponent<PlayerMotor>().Teleport(new Vector3(at.x, 0f, at.y), 0f);
            for (int i = 0; i < 60 * 9; i++) yield return null;
            Assert.Less(car.Speed, 0.2f);
            Assert.Greater(Player.position.x - car.transform.position.x, car.HalfLength, "Elle s'arrête avant lui.");
            Assert.IsTrue(car.IsAnnoyed);
            Game.Player.GetComponent<PlayerMotor>().Teleport(new Vector3(at.x, 0f, -8f), 0f);
            // Un passant peut traverser à ce moment-là : elle le laisse d'abord passer.
            for (int i = 0; i < 60 * 15 && car.Speed <= 3f; i++) yield return null;
            Assert.Greater(car.Speed, 3f, "La voie est libre, elle repart.");
        }

        [UnityTest]
        public IEnumerator Un_passant_repond_quand_on_lui_parle()
        {
            Passerby person = Town.People.First(item => item.Crossing < 0);
            string said = null;
            Game.Notifications.Posted += text => said = text;
            person.Interact(Game.Gateway);
            StringAssert.StartsWith(person.DisplayName, said);
            Vector3 before = person.transform.position;
            for (int i = 0; i < 60; i++) yield return null;
            Assert.Less((person.transform.position - before).magnitude, 0.05f, "Il s'arrête pour parler.");
        }
    }
}
