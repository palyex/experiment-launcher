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
    /// <summary>Tableau électrique, coupures, équipements et application Énergie dans la vraie scène.</summary>
    public class PowerSceneTests : GameSceneTest
    {
        private static readonly Vector3 NearPanel = new Vector3(0.42f, 0f, -0.95f), NearFan = new Vector3(-0.25f, 0f, 0.75f);

        private void Send(IGameCommand command) => Game.Gateway.Send(command);
        private void Toggle(string device) => Send(new ToggleDeviceCommand(Game.Gateway.LocalPlayer, device));
        private static PowerPanelView Panel => Object.FindFirstObjectByType<PowerPanelView>();

        /// <summary>Les mesures affichées sont relues cinq fois par seconde, en temps réel.</summary>
        private static IEnumerator ReadGauges()
        {
            float end = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Le_tableau_coupe_et_remet_tout_le_courant()
        {
            Toggle("plafonnier");
            Toggle("ordinateur");
            yield return ReadGauges();
            Assert.AreEqual("190 W sur 600 W", Text("courant-valeur"));
            Assert.Greater(Panel.LitCount, 0);
            Assert.AreEqual(190, Panel.ShownWatts, "Le compteur écrit les watts consommés.");

            yield return Use(EnergyCatalog.BreakerId, NearPanel);
            yield return ReadGauges();
            Assert.AreEqual("Courant coupé", Text("courant-valeur"));
            Assert.IsTrue(Has("courant", "mesure--alerte"));
            Assert.AreEqual(0, Panel.LitCount);
            Assert.IsFalse(Device("plafonnier").State.IsRunning);
            Assert.AreEqual("Remettre", Text("invite-action"));

            yield return Use(EnergyCatalog.BreakerId, NearPanel);
            Assert.IsTrue(Device("plafonnier").State.IsRunning);
            Assert.IsFalse(Device("ordinateur").State.IsRunning, "Un ordinateur ne se rallume pas seul.");
        }

        [UnityTest]
        public IEnumerator Une_surcharge_previent_puis_coupe_et_ferme_lordinateur()
        {
            Send(new DebugAdjustMoneyCommand(Money.FromEuros(1000)));
            Send(new BuyEquipmentCommand(Equipment.AirConditioner));
            Send(new BuyEquipmentCommand(Equipment.Fan));
            Toggle("ordinateur");
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Toggle("climatiseur");
            Toggle("ventilateur"); // 625 W pour 600 W disponibles
            yield return Frames(10);
            Assert.IsTrue(Has("bureau-energie", "taches__energie--alerte"));
            CollectionAssert.Contains(Notifications, "Trop d'appareils en marche. Éteignez-en un, sinon le courant va sauter.");
            Assert.IsTrue(Has("bureau", "bureau--visible"));
            yield return Frames((int)(EnergyCatalog.OverloadSeconds * 60) + 10);
            CollectionAssert.Contains(Notifications, "Le courant a sauté. Remettez-le au tableau électrique, près de la porte.");
            Assert.IsFalse(Has("bureau", "bureau--visible"));
            Assert.IsTrue(Game.Player.Input.GameplayEnabled);
        }

        [UnityTest]
        public IEnumerator Le_ventilateur_apparait_une_fois_achete_et_sallume()
        {
            Transform fan = Object.FindObjectsByType<EquipmentView>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(view => view.name == "Ventilateur" && view.transform.IsChildOf(Game.Space.transform)).transform;
            Assert.IsFalse(fan.gameObject.activeSelf);
            Toggle("ordinateur");
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>("icone-energie"));
            yield return null;
            Assert.IsNull(Root.Q("energie-ventilateur"));
            Click(Root.Q<Button>("energie-acheter-ventilateur"));
            yield return null;
            Assert.IsNull(Root.Q("energie-acheter-ventilateur"));
            Assert.IsNotNull(Root.Q("energie-ventilateur"));
            Assert.IsTrue(fan.gameObject.activeSelf);
            Click(Root.Q<Button>("bureau-quitter"));
            yield return Frames(10); // la souris est ignorée juste après la fermeture d'un écran

            yield return Use("ventilateur", NearFan);
            Assert.IsTrue(Device("ventilateur").State.IsRunning);
            Transform rotor = fan.GetComponentsInChildren<Transform>().First(item => item.name.StartsWith("Rotor_"));
            yield return Frames(40);
            Quaternion before = rotor.localRotation;
            yield return Frames(2);
            Assert.Greater(Quaternion.Angle(before, rotor.localRotation), 1f, "L'hélice tourne.");

            // Il se déplace en marche, avec la touche du PC.
            Assert.AreEqual("Déplacer", Text("invite-troisieme-action"));
            Vector3 before2 = fan.position;
            yield return Tap(Keys.rKey);
            Assert.AreEqual(HandsContent.Device, Profile.Hardware.Hands);
            yield return StandAndLookAt(new Vector3(0.3f, 0f, 0.7f), new Vector3(-0.4f, 0f, -0.2f));
            Assert.AreEqual(PlacementState.Valid, Game.Player.Placement.State);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            Vector3 after = fan.position;
            Assert.Greater(Vector3.Distance(before2, after), 0.5f);
            Assert.IsTrue(Device("ventilateur").State.IsRunning);

            yield return ReopenGame();
            Assert.IsTrue(Device("ventilateur").State.IsRunning, "Il est toujours là après avoir rouvert le jeu.");
            Assert.Less(Vector3.Distance(after, Device("ventilateur").transform.position), 0.02f, "Au même endroit.");
        }

        [UnityTest]
        public IEnumerator Lapplication_montre_la_consommation_et_eteint_les_appareils()
        {
            Toggle("ordinateur");
            Toggle("plafonnier");
            Game.Screens.Open(GameScreen.PersonalDesktop);
            Click(Root.Q<Button>("bureau-energie"));
            yield return null;
            Assert.AreEqual("190 W", Text("energie-watts"));
            Assert.AreEqual("sur 600 W", Text("energie-capacite"));
            Click(Root.Q<Button>("energie-plafonnier"));
            yield return Frames(2);
            Assert.IsFalse(Device("plafonnier").State.IsOn);
            Assert.AreEqual("130 W", Text("energie-watts"));
            Click(Root.Q<Button>("energie-acheter-puissance"));
            yield return Frames(2);
            Assert.AreEqual("sur 600 W", Text("energie-capacite"), "L'électricien doit d'abord venir.");
            Assert.IsNotNull(Root.Q("energie-electricien"));
            // Tout se passe sans jamais couper le courant.
            Time.captureDeltaTime = 0.1f;
            ElectricianView samir = Game.Space.GetComponentInChildren<ElectricianView>(true);
            PowerPanelView panel = Game.Space.GetComponentInChildren<PowerPanelView>(true);
            bool wasSeen = false, wasOpen = false;
            for (int i = 0; i < (int)(EnergyCatalog.ElectricianSeconds * 10) + 5; i++)
            {
                wasSeen |= samir.IsWorking;
                wasOpen |= panel.IsOpen;
                Assert.IsTrue(Profile.Energy.HasPower);
                yield return null;
            }
            Assert.IsTrue(wasSeen && wasOpen, "On le voit travailler au tableau.");
            for (int i = 0; i < 45; i++) yield return null;
            Assert.AreEqual(1200, panel.ShownWatts, "Le compteur affiche la nouvelle puissance.");
            for (int i = 0; i < 60; i++) yield return null;
            Assert.IsFalse(samir.IsVisible, "Il est reparti.");
            Time.captureDeltaTime = 1f / 60f;
            Assert.AreEqual("sur 1 200 W", Text("energie-capacite"));
            Assert.IsNull(Root.Q("energie-electricien"));
        }
    }
}
