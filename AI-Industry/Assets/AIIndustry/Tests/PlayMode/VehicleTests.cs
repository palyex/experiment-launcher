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
    /// <summary>Véhicules, conduite et magasin de vêtements dans la vraie scène, avec un clavier simulé.</summary>
    public class VehicleTests : GameSceneTest
    {
        private VehicleView Mine => Game.Vehicles.Mine;

        private void GetRich()
        {
            Game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(200000)));
            for (int i = 0; i < 9; i++) Game.Gateway.Send(new DebugLevelUpCommand());
        }

        /// <summary>Marche jusqu'à la portière et monte.</summary>
        private IEnumerator Climb()
        {
            yield return Frames(10); // la souris est ignorée juste après la fermeture d'un menu
            yield return StandAndLookAt(Mine.transform.TransformPoint(-1.9f, 0.05f, 0f), Mine.Box.bounds.center);
            Assert.AreSame(Mine, Game.Player.Interactor.Target, $"{Player.position} regarde {Head.forward} vers {Mine.Box.bounds}, jeu {Game.Player.Input.GameplayEnabled}");
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Game.Player.Driver.IsDriving);
        }

        [UnityTest]
        public IEnumerator On_charge_un_carton_dans_le_coffre_et_on_le_reprend()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            Game.Gateway.Send(new OrderCommand("boitier-compact"));
            for (int i = 0; i < 1800 && Profile.Hardware.Items.All(item => item.Place != ItemPlace.Parcel); i++) yield return null;
            Game.Gateway.Send(new PickUpParcelsCommand());
            Assert.AreEqual(HandsContent.Parcels, Profile.Hardware.Hands);
            int carried = Profile.Hardware.CarriedCount;

            yield return StandAndLookAt(Mine.transform.TransformPoint(-1.9f, 0.05f, 0f), Mine.Box.bounds.center);
            Assert.AreEqual("Ranger", Game.Player.Interactor.Target.ActionText);
            yield return Tap(Keys.eKey);
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);
            Assert.AreEqual(carried, Profile.Hardware.LoadedSpace);
            Assert.IsFalse(Game.Player.Driver.IsDriving);

            yield return Tap(Keys.rKey);
            Assert.IsTrue(Has("coffre", "voile--visible"));
            Assert.AreEqual($"{carried} places prises sur 8", Text("coffre-nombre"));
            int box = Profile.Hardware.Items.First(item => item.Place == ItemPlace.LoadedBox).Id;
            Click(Root.Q<Button>($"coffre-{box}"));
            yield return Frames(2);
            Assert.AreEqual(HandsContent.Parcels, Profile.Hardware.Hands);
            Assert.AreEqual(carried - 1, Profile.Hardware.LoadedSpace);
            Click(Root.Q<Button>("coffre-fermer"));
            Assert.IsFalse(Has("coffre", "voile--visible"));
        }

        [UnityTest]
        public IEnumerator On_achete_une_voiture_sur_l_ordinateur_et_on_la_conduit()
        {
            GetRich();
            yield return OpenApp("vehicules");
            Click(Root.Q<Button>("vehicule-voiture"));
            yield return Frames(2);
            Click(Root.Q<Button>("vehicule-acheter"));
            yield return Frames(3);
            Assert.AreEqual("voiture", Profile.Garage.Out.Definition.Id);
            Assert.IsNotNull(Mine, "Elle attend dehors.");
            Vector3 spot = Game.Space.ParkingSpot.position;
            Assert.Less(Vector3.Distance(Mine.transform.position, spot), 0.1f);

            // Une couleur s'essaie avant de s'acheter.
            Money before = Profile.Wallet.Balance;
            Click(Root.Q<Button>("option-peinture-rouge"));
            yield return Frames(2);
            Assert.AreEqual(before, Profile.Wallet.Balance);
            Click(Root.Q<Button>("vehicule-poser"));
            yield return Frames(2);
            Assert.AreEqual("peinture-rouge", Profile.Garage.Out.Current(VehicleSlot.Paint).Id);
            Click(Root.Q<Button>("garage-Upgrades"));
            yield return Frames(2);
            Click(Root.Q<Button>("ameliorer-Engine"));
            yield return Frames(2);
            Assert.AreEqual(1, Profile.Garage.Out.Level(VehiclePart.Engine));
            yield return Tap(Keys.escapeKey);

            yield return Climb();
            Assert.IsTrue(Has("hud", "hud--conduite"));
            Vector3 start = Mine.transform.position;
            Press(Keys.wKey);
            yield return Frames(70);
            Release(Keys.wKey);
            Assert.Greater(Vector3.Distance(Mine.transform.position, start), 1.5f, "Elle avance.");
            Assert.Greater(Mine.Speed, 1.5f);
            Assert.Less(Mine.transform.position.y, 0.05f, "Elle reste au sol.");
            Assert.Greater(int.Parse(Text("conduite-vitesse")), 3, "Le compteur suit.");
            Press(Keys.spaceKey);
            yield return Frames(90);
            Release(Keys.spaceKey);
            Assert.AreEqual(0f, Mine.Speed, 0.01f, "Le frein à main l'arrête.");

            yield return Tap(Keys.eKey);
            Assert.IsFalse(Game.Player.Driver.IsDriving);
            yield return Frames(30);
            Assert.Less(Vector3.Distance(Player.position, Mine.transform.position), 3f);
            Assert.Less(Player.position.y, 0.2f);
            Assert.AreEqual(1.64f, Head.localPosition.y, 0.01f, "La vue revient dans les yeux.");
            start = Player.position;
            Press(Keys.sKey);
            yield return Frames(20);
            Release(Keys.sKey);
            Assert.Greater(Vector3.Distance(Player.position, start), 0.2f, "On remarche.");

            // La rappeler la ramène devant chez soi.
            Game.Gateway.Send(new CallVehicleCommand("voiture"));
            yield return Frames(2);
            Assert.Less(Vector3.Distance(Mine.transform.position, spot), 0.1f);
        }

        [UnityTest]
        public IEnumerator On_ne_traverse_ni_les_murs_ni_les_limites()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("camion"));
            yield return Frames(2);
            yield return Climb();
            // Droit sur la façade, à pleine vitesse.
            foreach ((Vector3 from, float yaw, string what) in new[] { (new Vector3(-1f, -0.06f, -8.5f), 0f, "sa maison"), (new Vector3(-13.5f, -0.06f, 30f), 180f, "une maison de derrière"), (new Vector3(40f, -0.17f, -13.4f), 90f, "la barrière du bout de la rue"), (new Vector3(20f, -0.06f, 58f), 0f, "la clôture du nord") })
            {
                Mine.PlaceAt(from, yaw);
                Press(Keys.wKey);
                yield return Frames(200);
                Release(Keys.wKey);
                Vector3 place = Mine.transform.position;
                Assert.Less(Mathf.Abs(Mine.Speed), 1.5f, "Arrêté par " + what);
                Assert.Less(Vector3.Dot(place - from, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward), 19f, "Traverse " + what);
                Assert.Less(place.y, 0.4f, what);
            }
            Game.Gateway.Send(new StoreVehicleCommand());
            yield return Frames(3);
            Assert.IsNull(Mine);
            Assert.IsFalse(Game.Player.Driver.IsDriving, "On descend avant de le ranger.");
        }

        [UnityTest]
        public IEnumerator La_route_mene_au_magasin()
        {
            GetRich();
            Game.Gateway.Send(new BuyVehicleCommand("quad"));
            yield return Frames(2);
            yield return Climb();
            Assert.IsNotNull(Mine.Seat.GetComponentInChildren<AvatarView>(), "On se voit sur le quad.");
            // De bout en bout du trajet, rien ne barre la route.
            Vector3[] way = { new Vector3(4f, 0f, -11.9f), new Vector3(51.5f, 0f, -11.9f), new Vector3(51.5f, 0f, 41f), new Vector3(10f, 0f, 42.5f), new Vector3(11f, 0f, 48.5f) };
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector3 along = way[i + 1] - way[i];
                Quaternion turn = Quaternion.LookRotation(along);
                for (float d = 0f; d < along.magnitude; d += 1f)
                {
                    Vector3 place = way[i] + along.normalized * d;
                    Mine.PlaceAt(place, turn.eulerAngles.y);
                    Physics.SyncTransforms();
                    Collider[] hits = Physics.OverlapBox(Mine.Box.bounds.center, Mine.Box.size / 2f, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(item => item != Mine.Box).ToArray();
                    Assert.IsEmpty(hits.Select(item => item.name), $"Rien au milieu de la route en {place}");
                    Assert.Less(Mathf.Abs(Mine.transform.position.y), 0.3f, $"Un sol plat en {place}");
                }
            }
            yield return Tap(Keys.eKey);
            yield return Frames(10);

            // Le magasin : on entre, on essaie, on achète.
            Vector3 front = Game.Shop.transform.position;
            yield return StandAndLookAt(front + new Vector3(0f, 0.1f, 1.5f), front + new Vector3(0f, 1.5f, 5f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("Fil Rouge", Text("lieu"));
            ScreenInteractable podium = Game.Shop.GetComponentsInChildren<ScreenInteractable>().Single(item => item.DisplayName == "Votre tenue");
            Vector3 target = podium.GetComponent<Collider>().bounds.center;
            yield return StandAndLookAt(new Vector3(target.x, front.y + 0.1f, target.z - 1.7f), target);
            Assert.AreSame(podium, Game.Player.Interactor.Target);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("essayage", "voile--visible"));

            Money before = Profile.Wallet.Balance;
            Click(Root.Q<Button>("tenue-haut-sweat"));
            yield return Frames(2);
            Assert.AreEqual("haut-aucun", Profile.Avatar.Current(AvatarSlot.Top).Id, "Essayer n'achète rien.");
            Assert.AreEqual(3, Game.Shop.Mannequin.ClothesCount, "Le miroir montre le sweat et ses deux manches.");
            Click(Root.Q<Button>("rayon-Hat"));
            yield return Frames(2);
            Click(Root.Q<Button>("tenue-tete-casquette"));
            yield return Frames(2);
            Click(Root.Q<Button>("essayage-acheter"));
            yield return Frames(3);
            Assert.AreEqual("haut-sweat", Profile.Avatar.Current(AvatarSlot.Top).Id);
            Assert.AreEqual("tete-casquette", Profile.Avatar.Current(AvatarSlot.Hat).Id);
            Assert.AreEqual(before - Money.FromEuros(175), Profile.Wallet.Balance);

            // Un essai abandonné ne reste pas sur le mannequin.
            Click(Root.Q<Button>("tenue-tete-aucun"));
            yield return Frames(2);
            Click(Root.Q<Button>("tenue-tete-couronne"));
            yield return Frames(2);
            Assert.AreEqual(4, Game.Shop.Mannequin.ClothesCount);
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("essayage", "voile--visible"));
            Assert.AreEqual(3, Game.Shop.Mannequin.ClothesCount);
        }

        private IEnumerator OpenApp(string id)
        {
            Game.Screens.Open(GameScreen.Tablet);
            yield return Frames(3);
            Click(Root.Q<Button>("icone-" + id) );
            yield return Frames(3);
            Assert.IsNotNull(Root.Q("fenetre-" + id), "L'application s'ouvre.");
        }
    }
}
