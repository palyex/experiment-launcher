using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace AIIndustry.Tests
{
    /// <summary>
    /// La vraie scène reliée à un second joueur par une vraie connexion réseau, dans la même machine.
    /// Le second joueur n'a pas d'écran : c'est un client ou un hôte piloté par le test.
    /// </summary>
    public class MultiplayerSceneTests : GameSceneTest
    {
        private const string FriendKey = "cle-de-test-0123456789";

        private readonly List<IDisposable> _opened = new List<IDisposable>();
        private Action _pump;
        private string _name;

        private PremisesSite[] Sites => Game.Spaces.Select(space => space.CreateSite()).ToArray();
        private static GameBootstrap Bootstrap => Object.FindFirstObjectByType<GameBootstrap>();

        [SetUp]
        public void RememberName() => _name = PlayerPrefs.GetString("AIIndustry.Pseudo", "");

        [TearDown]
        public void CloseAll()
        {
            PlayerPrefs.SetString("AIIndustry.Pseudo", _name);
            foreach (IDisposable item in _opened) item.Dispose();
            _opened.Clear();
            _pump = null;
        }

        /// <summary>Laisse passer du temps des deux côtés jusqu'à ce que la condition soit vraie.</summary>
        private IEnumerator Until(Func<bool> condition, string what, float seconds = 12f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, end, "Trop long : " + what);
                _pump?.Invoke();
                yield return null;
            }
        }

        private IEnumerator WaitForScene(LocalGame before, string what)
        {
            yield return Until(() => Bootstrap != null && Bootstrap.Game != null && Bootstrap.Game != before, what);
            FindGame();
            yield return Until(() => Player.position.y < 0.2f, "se poser au sol");
            for (int i = 0; i < 20; i++)
            {
                _pump?.Invoke();
                yield return null;
            }
        }

        private SharedGame CreateGame(int seed) => new SharedGame(seed, Money.FromEuros(500), Sites, JsonUtility.FromJson<PlayerSave>);

        private IEnumerator OpenMyGame()
        {
            Game.Preferences.PlayerName = "Léa";
            LocalGame before = Game;
            yield return Tap(Keys.jKey);
            Assert.IsTrue(Has("amis", "voile--visible"));
            Click(Root.Q<Button>("amis-ouvrir"));
            yield return WaitForScene(before, "ouvrir la partie");
        }

        private static int Port => Multiplayer.Current.Address.Contains(':') ? int.Parse(Multiplayer.Current.Address.Split(':')[1]) : TcpTransport.DefaultPort;

        private IEnumerator Arrive(string name, Action<GuestClient> arrived)
        {
            var guest = new GuestClient(TcpTransport.Join("127.0.0.1", Port), Application.version, Multiplayer.Current.Code, FriendKey, name, null, CreateGame);
            _opened.Add(guest);
            _pump = guest.Poll;
            yield return Until(() => guest.Game != null, "entrer dans la partie");
            yield return Until(() => Multiplayer.Current.Game.Players.Count == 2, "être vu par l'hôte");
            arrived(guest);
        }

        [UnityTest]
        public IEnumerator On_ouvre_sa_partie_et_un_ami_y_joue_vraiment()
        {
            Game.Gateway.Send(new OrderCommand("cordon-2"));
            Money money = Profile.Wallet.Balance;
            yield return OpenMyGame();
            Assert.IsTrue(Multiplayer.Current.IsHost);
            Assert.AreEqual(money, Profile.Wallet.Balance, "La partie reprend où elle en était.");
            Assert.AreEqual(1, Profile.Hardware.Items.Count);
            Assert.AreEqual(5, Multiplayer.Current.Code.Length);
            Assert.IsFalse(Game.Gateway.AllowDebugCommands, "Pas de triche à plusieurs.");

            GuestClient guest = null;
            yield return Arrive("Sam", value => guest = value);
            yield return Frames(3);
            CollectionAssert.Contains(Notifications, "Sam arrive dans la partie.");
            FriendView friend = Game.Friends.Friends.Single();
            Assert.IsFalse(friend.IsVisible, "On ne sait pas encore où il est.");
            PlayerSpaceView his = Game.Homes.Find(guest.LocalPlayer);
            Assert.AreEqual(180f, Quaternion.Angle(Game.Space.transform.rotation, his.transform.rotation), 0.1f, "Sa base est en face.");
            Assert.AreEqual(Game.Space.transform.position.x, his.transform.position.x, 0.01f);
            Assert.AreEqual(1, Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(item => item.name == "Base 1"));
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(item => item.name == "Maison_Libre_2"), "La maison libre a laissé la place.");

            // Il entre chez Léa : on voit son personnage, à sa place, puis marcher.
            Vector3 here = Player.position + new Vector3(0f, 0f, 0.8f);
            yield return Until(() =>
            {
                guest.SendPose(new PlayerPose(here.x, here.y, here.z, 180f, 0f));
                return friend.IsVisible;
            }, "le voir arriver");
            yield return Frames(20);
            Assert.Less(Vector3.Distance(friend.transform.position, here), 0.05f);

            // Il achète : son argent baisse chez lui comme chez Léa, qui ne paie rien.
            guest.Submit(new OrderCommand("cordon-2"));
            yield return Until(() => Game.Gateway.TryGetProfile(guest.LocalPlayer, out IReadOnlyPlayerProfile profile) && profile.Hardware.Items.Count == 1, "recevoir sa commande");
            Assert.AreEqual(money, Profile.Wallet.Balance);
            yield return Until(() => guest.Game.Session.TryGetPlayer(guest.LocalPlayer, out PlayerProfile profile) && profile.Hardware.Items.Count == 1, "la voir chez lui");

            // Il ramasse son colis : on le voit porter un carton.
            Time.timeScale = 10f;
            yield return Until(() => Game.Gateway.TryGetProfile(guest.LocalPlayer, out IReadOnlyPlayerProfile profile) && profile.Hardware.Items[0].Place == ItemPlace.Parcel, "être livré");
            Time.timeScale = 1f;
            guest.Submit(new PickUpParcelsCommand());
            yield return Until(() => friend.Hands.childCount > 0, "le voir porter son carton");
            Assert.IsNotNull(friend.Hands.GetComponentInChildren<Renderer>());

            guest.SendChat("Salut <b>Léa</b>");
            yield return Until(() => Notifications.Contains("Sam : Salut bLéa/b"), "recevoir son message");

            guest.Dispose();
            yield return Until(() => Multiplayer.Current.Game.Players.Count == 1, "le voir partir");
            yield return Frames(3);
            Assert.IsEmpty(Game.Friends.Friends);
            CollectionAssert.Contains(Notifications, "Sam a quitté la partie.");
            Assert.IsNull(Game.Homes.Find(guest.LocalPlayer));
            Assert.IsTrue(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(item => item.name == "Maison_Libre_2"));
        }

        [UnityTest]
        public IEnumerator Un_ami_autorise_aide_et_monte_dans_la_voiture()
        {
            Game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(200000)));
            for (int i = 0; i < 9; i++) Game.Gateway.Send(new DebugLevelUpCommand());
            Game.Gateway.Send(new BuyVehicleCommand("voiture"));
            yield return OpenMyGame();
            GuestClient guest = null;
            yield return Arrive("Sam", value => guest = value);
            PlayerId me = Game.Gateway.LocalPlayer, sam = guest.LocalPlayer;

            // Sans autorisation, rien. Léa ouvre l'application Accès et coche.
            guest.Submit(new ActForCommand(me, new OrderCommand("cordon-2")));
            for (int i = 0; i < 30; i++)
            {
                guest.Poll();
                yield return null;
            }
            Assert.IsEmpty(Profile.Hardware.Items);
            Assert.IsTrue(Game.Space.TryGetDevice("ordinateur", out DeviceView desk));
            if (!desk.State.IsRunning) desk.Interact(Game.Gateway);
            Game.Screens.Open(GameScreen.PersonalDesktop);
            yield return Frames(3);
            Click(Root.Q<Button>("icone-acces"));
            yield return Frames(4);
            Click(Root.Q<Button>("acces-tout-" + sam.Value));
            yield return Frames(3);
            Assert.AreEqual(PlayerAccess.All, Profile.Access.Of(sam));
            yield return Tap(Keys.escapeKey);

            Money money = Profile.Wallet.Balance;
            guest.Submit(new ActForCommand(me, new OrderCommand("cordon-2")));
            yield return Until(() => Profile.Hardware.Items.Count == 1, "commander pour Léa");
            Assert.Less(Profile.Wallet.Balance.Cents, money.Cents);
            Time.timeScale = 10f;
            yield return Until(() => Profile.Hardware.Items[0].Place == ItemPlace.Parcel, "être livré");
            Time.timeScale = 1f;
            guest.Submit(new ActForCommand(me, new PickUpParcelsCommand()));
            FriendView friend = Game.Friends.Friends.Single();
            yield return Until(() =>
            {
                guest.SendPose(new PlayerPose(Player.position.x, Player.position.y, Player.position.z + 1f, 180f, 0f));
                return friend.Hands.childCount > 0;
            }, "le voir porter le carton de Léa");
            Assert.AreEqual(HandsContent.Empty, Profile.Hardware.Hands);

            // Il prend le volant de la voiture de Léa, elle monte à côté.
            guest.Submit(new BoardVehicleCommand(me, 0)); // refusé : il a les bras chargés
            guest.Submit(new LetGoCommand());
            guest.Submit(new BoardVehicleCommand(me, 0));
            yield return Until(() => Game.Gateway.Rides.SeatOf(sam).HasValue, "prendre le volant");
            Game.Gateway.Send(new BoardVehicleCommand(me, 1));
            yield return Frames(5);
            Assert.IsTrue(Game.Player.Driver.IsPassenger, "Léa est passagère dans sa propre voiture.");
            Game.Gateway.Send(new LeaveVehicleCommand());
            yield return Frames(5);
            Assert.IsFalse(Game.Player.Driver.IsDriving);
        }

        [UnityTest]
        public IEnumerator On_prend_le_tunnel_sans_quitter_la_partie()
        {
            yield return OpenMyGame();
            GuestClient guest = null;
            yield return Arrive("Sam", value => guest = value);
            Multiplayer shared = Multiplayer.Current;
            LocalGame before = Game;
            yield return StandAndLookAt(Game.Region.Tunnels[0].Exit(false), Game.Region.Tunnels[0].transform.position + Vector3.up);
            Game.Player.GetComponent<PlayerMotor>().Teleport(Game.Region.Tunnels[0].transform.TransformPoint(0f, 0.2f, 1f), 0f);
            yield return WaitForScene(before, "traverser le tunnel");
            Assert.AreEqual(Region.Mountain, Game.Region.Region);
            Assert.AreSame(shared, Multiplayer.Current, "La partie continue.");
            Assert.AreEqual(2, shared.Game.Players.Count);
            Assert.IsNull(Game.Homes.Find(guest.LocalPlayer), "La base de Sam est restée en ville.");

            // Sam est en ville : on ne le voit pas. Il prend le tunnel à son tour : le voilà.
            FriendView friend = Game.Friends.Friends.Single();
            Vector3 here = Player.position + new Vector3(0f, 0f, 0.8f);
            guest.SendPose(new PlayerPose(here.x, here.y, here.z, 180f, 0f));
            for (float end = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < end;)
            {
                guest.Poll();
                yield return null;
                Assert.IsFalse(friend.IsVisible);
            }
            yield return Until(() =>
            {
                guest.SendPose(new PlayerPose(here.x, here.y, here.z, 180f, 0f, Region.Mountain));
                return friend.IsVisible;
            }, "le voir sortir du tunnel");

            before = Game;
            Game.Player.GetComponent<PlayerMotor>().Teleport(Game.Region.Tunnels[0].transform.TransformPoint(0f, 0.2f, 1f), 0f);
            yield return WaitForScene(before, "rentrer en ville");
            Assert.AreEqual(Region.Town, Game.Region.Region);
            Assert.IsNotNull(Game.Homes.Find(guest.LocalPlayer));
            Assert.IsNotNull(Game.Homes.Find(shared.LocalPlayer));
        }

        [UnityTest]
        public IEnumerator On_traverse_la_rue_chez_un_voisin_puis_on_ferme_la_partie()
        {
            yield return OpenMyGame();
            Money money = Profile.Wallet.Balance;
            GuestClient guest = null;
            yield return Arrive("Sam", value => guest = value);
            FarewellReason? farewell = null;
            guest.Ended += reason => farewell = reason;

            // Il suffit de marcher : sa base est en face, et on peut ouvrir sa porte.
            PlayerSpaceView his = Game.Homes.Find(guest.LocalPlayer);
            Vector3 At(float x, float y, float z) => his.transform.TransformPoint(x, y, z);
            Assert.IsTrue(his.TryGetDevice("porte", out DeviceView door));
            Assert.IsTrue(his.TryGetDevice("plafonnier", out DeviceView lamp));
            yield return StandAndLookAt(At(-0.9f, 0.02f, -0.75f), At(-0.9f, 1.4f, -1.9f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("Chez Sam", Text("lieu"));
            bool wasOpen = door.State.IsOn;
            yield return Tap(Keys.eKey);
            Assert.AreEqual(!wasOpen, door.State.IsOn, "On ouvre la porte d'un voisin.");
            yield return Until(() => guest.Game.Session.TryGetPlayer(guest.LocalPlayer, out PlayerProfile profile) && profile.Space.TryGetDevice("porte", out DeviceState state) && state.IsOn == !wasOpen, "la voir s'ouvrir chez lui");

            // Le reste ne se touche pas.
            bool wasOn = lamp.State.IsOn;
            Game.Gateway.Send(new ToggleDeviceCommand(guest.LocalPlayer, "plafonnier"));
            yield return Frames(5);
            Assert.AreEqual(wasOn, lamp.State.IsOn);

            LocalGame before;
            before = Game;
            yield return Tap(Keys.jKey);
            Click(Root.Q<Button>("amis-quitter"));
            yield return WaitForScene(before, "revenir en solo");
            Assert.IsNull(Multiplayer.Current);
            Assert.AreEqual(money, Profile.Wallet.Balance, "La partie solo garde tout.");
            yield return Until(() => farewell.HasValue, "prévenir Sam");
            Assert.AreEqual(FarewellReason.Closed, farewell);
            Assert.IsFalse(Directory.Exists(Path.Combine(Path.GetDirectoryName(SavePath)!, "amis")), "Sam garde sa progression chez lui.");
        }

        [UnityTest]
        public IEnumerator On_continue_sa_propre_partie_chez_un_ami()
        {
            Game.Preferences.PlayerName = "Léa";
            Game.Gateway.Send(new OrderCommand("cordon-2"));
            Money solo = Profile.Wallet.Balance;
            TcpTransport transport = TcpTransport.Host();
            var host = new HostServer(transport, CreateGame(7), Application.version, "ABCDE", "Sam", null);
            _opened.Add(host);
            _pump = () =>
            {
                transport.Poll();
                host.Advance(Time.deltaTime);
            };

            yield return Tap(Keys.jKey);
            Root.Q<TextField>("amis-adresse").value = "127.0.0.1:" + transport.Port;
            Root.Q<TextField>("amis-code").value = "zzzzz";
            Click(Root.Q<Button>("amis-rejoindre"));
            yield return Until(() => Text("amis-probleme").StartsWith("Ce code"), "refuser un mauvais code");
            Assert.IsNull(Multiplayer.Current);

            LocalGame before = Game;
            Root.Q<TextField>("amis-code").value = "abcde";
            Click(Root.Q<Button>("amis-rejoindre"));
            yield return WaitForScene(before, "entrer chez Sam");
            Assert.IsFalse(Multiplayer.Current.IsHost);
            Assert.AreEqual(solo, Profile.Wallet.Balance, "La même progression qu'en solo.");
            Assert.AreEqual(1, Profile.Hardware.Items.Count);

            // La demande part chez l'hôte, et revient acceptée.
            Game.Gateway.Send(new OrderCommand("cordon-2"));
            Assert.AreEqual(1, Profile.Hardware.Items.Count, "Rien ne change avant sa réponse.");
            yield return Until(() => Profile.Hardware.Items.Count == 2, "recevoir la réponse de l'hôte");
            Game.Gateway.Send(new OrderCommand(Enumerable.Repeat("graphique-pro-192", 3).ToArray()));
            yield return Until(() => Notifications.Any(text => text.Contains("niveau") || text.Contains("argent") || text.Contains("local")), "être refusé par l'hôte");
            Assert.AreEqual(2, Profile.Hardware.Items.Count);
            Money earned = Profile.Wallet.Balance;
            yield return Until(() => host.Game.Fingerprint() == Multiplayer.Current.Game.Fingerprint(), "avoir la même partie des deux côtés");

            before = Game;
            host.Kick(Multiplayer.Current.LocalPlayer);
            yield return WaitForScene(before, "revenir en solo");
            Assert.IsNull(Multiplayer.Current);
            Assert.AreEqual(earned, Profile.Wallet.Balance, "Ce qu'on a fait chez son ami nous suit en solo.");
            Assert.AreEqual(2, Profile.Hardware.Items.Count);
            CollectionAssert.Contains(Notifications, "Vous avez été exclu de cette partie. Vous gardez tout ce que vous avez gagné.");
        }

        [UnityTest]
        public IEnumerator Le_panneau_guide_les_erreurs()
        {
            Game.Preferences.PlayerName = "";
            yield return Tap(Keys.escapeKey);
            Click(Root.Q<Button>("pause-amis"));
            yield return Frames(3);
            Click(Root.Q<Button>("amis-ouvrir"));
            Assert.AreEqual("Choisissez d'abord votre nom.", Text("amis-probleme"));
            Root.Q<TextField>("amis-nom").value = "Léa";
            yield return null;
            Click(Root.Q<Button>("amis-rejoindre"));
            StringAssert.StartsWith("Entrez l'adresse", Text("amis-probleme"));
            Root.Q<TextField>("amis-adresse").value = "127.0.0.1:1";
            Click(Root.Q<Button>("amis-rejoindre"));
            StringAssert.StartsWith("Le code", Text("amis-probleme"));
            Root.Q<TextField>("amis-code").value = "ABCDE";
            Click(Root.Q<Button>("amis-rejoindre"));
            yield return Until(() => Text("amis-probleme").StartsWith("Personne ne répond"), "dire que personne ne répond");
            Assert.IsNull(Multiplayer.Current);
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("amis", "voile--visible"));
        }
    }
}
