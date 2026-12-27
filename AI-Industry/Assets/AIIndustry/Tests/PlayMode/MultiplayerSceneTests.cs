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

        private sealed class MemoryStore : IGuestStore
        {
            public readonly Dictionary<string, PlayerSave> Saves = new Dictionary<string, PlayerSave>();
            public string Load(string key) => Saves.TryGetValue(key, out PlayerSave save) ? JsonUtility.ToJson(save) : null;
            public void Save(string key, PlayerSave save) => Saves[key] = save;
        }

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
            var guest = new GuestClient(TcpTransport.Join("127.0.0.1", Port), Application.version, Multiplayer.Current.Code, FriendKey, name, CreateGame);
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
            Assert.IsFalse(friend.IsVisible, "Il est dans sa propre rue.");

            // Il entre chez Léa : on voit son personnage, à sa place, puis marcher.
            Vector3 here = Player.position + new Vector3(0f, 0f, 0.8f);
            yield return Until(() =>
            {
                guest.SendPose(new PlayerPose(HostServer.HostId, here.x, here.y, here.z, 180f, 0f));
                return friend.IsVisible;
            }, "le voir arriver");
            yield return Frames(20);
            Assert.Less(Vector3.Distance(friend.transform.position, here), 0.05f);

            // Il achète : son argent baisse chez lui comme chez Léa, qui ne paie rien.
            guest.Submit(new OrderCommand("cordon-2"));
            yield return Until(() => Game.Gateway.TryGetProfile(guest.LocalPlayer, out IReadOnlyPlayerProfile his) && his.Hardware.Items.Count == 1, "recevoir sa commande");
            Assert.AreEqual(money, Profile.Wallet.Balance);
            yield return Until(() => guest.Game.Session.TryGetPlayer(guest.LocalPlayer, out PlayerProfile his) && his.Hardware.Items.Count == 1, "la voir chez lui");

            // Il ramasse son colis : on le voit porter un carton.
            Time.timeScale = 10f;
            yield return Until(() => Game.Gateway.TryGetProfile(guest.LocalPlayer, out IReadOnlyPlayerProfile his) && his.Hardware.Items[0].Place == ItemPlace.Parcel, "être livré");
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
        }

        [UnityTest]
        public IEnumerator On_rend_visite_puis_on_rentre_et_on_ferme_la_partie()
        {
            yield return OpenMyGame();
            Money money = Profile.Wallet.Balance;
            GuestClient guest = null;
            yield return Arrive("Sam", value => guest = value);
            FarewellReason? farewell = null;
            guest.Ended += reason => farewell = reason;

            LocalGame before = Game;
            yield return Tap(Keys.jKey);
            Click(Root.Q<Button>("visiter-1"));
            yield return Frames(3);
            Assert.AreEqual("Chez Sam", Root.Q("demenagement").Query<Label>().First().text);
            yield return WaitForScene(before, "aller chez Sam");
            Assert.IsTrue(Game.IsVisiting);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual("Chez Sam", Text("lieu"));
            Assert.AreEqual("En visite chez Sam", Text("objectif-titre"));

            // Chez les autres, on ne touche à rien.
            DeviceView lamp = Device("porte");
            bool wasOn = lamp.State.IsOn;
            yield return StandAndLookAt(new Vector3(-0.9f, 0.02f, -0.75f), new Vector3(-0.9f, 1.4f, -1.9f));
            yield return Tap(Keys.eKey);
            Assert.AreEqual(wasOn, lamp.State.IsOn);
            yield return Tap(Keys.bKey);
            Assert.AreNotEqual(DisplayStyle.Flex, Root.Q("bureau").resolvedStyle.display);
            CollectionAssert.Contains(Notifications, "Votre tablette est restée chez vous.");

            before = Game;
            yield return Tap(Keys.jKey);
            Click(Root.Q<Button>("amis-rentrer"));
            yield return WaitForScene(before, "rentrer");
            Assert.IsFalse(Game.IsVisiting);
            Assert.AreEqual(money, Profile.Wallet.Balance);

            before = Game;
            yield return Tap(Keys.jKey);
            Click(Root.Q<Button>("amis-quitter"));
            yield return WaitForScene(before, "revenir en solo");
            Assert.IsNull(Multiplayer.Current);
            Assert.AreEqual(money, Profile.Wallet.Balance, "La partie solo garde tout.");
            yield return Until(() => farewell.HasValue, "prévenir Sam");
            Assert.AreEqual(FarewellReason.Closed, farewell);
            Assert.AreEqual(1, Directory.GetFiles(Path.Combine(Path.GetDirectoryName(SavePath)!, "amis"), "*.json").Length, "La progression de Sam est gardée.");
        }

        [UnityTest]
        public IEnumerator On_entre_chez_un_ami_sans_toucher_a_sa_partie_solo()
        {
            Game.Preferences.PlayerName = "Léa";
            Game.Gateway.Send(new OrderCommand("cordon-2"));
            Money solo = Profile.Wallet.Balance;
            var store = new MemoryStore();
            TcpTransport transport = TcpTransport.Host();
            var host = new HostServer(transport, CreateGame(7), Application.version, "ABCDE", "Sam", null, store);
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
            Assert.AreEqual(Money.FromEuros(500), Profile.Wallet.Balance, "On y commence de zéro.");
            Assert.IsEmpty(Profile.Hardware.Items);
            Assert.IsNull(Object.FindFirstObjectByType<AutoSave>(), "La sauvegarde solo n'est pas touchée.");

            // La demande part chez l'hôte, et revient acceptée.
            Game.Gateway.Send(new OrderCommand("cordon-2"));
            Assert.IsEmpty(Profile.Hardware.Items, "Rien ne change avant sa réponse.");
            yield return Until(() => Profile.Hardware.Items.Count == 1, "recevoir la réponse de l'hôte");
            Game.Gateway.Send(new OrderCommand(Enumerable.Repeat("graphique-pro-192", 3).ToArray()));
            yield return Until(() => Notifications.Any(text => text.Contains("niveau") || text.Contains("argent") || text.Contains("local")), "être refusé par l'hôte");
            Assert.AreEqual(1, Profile.Hardware.Items.Count);
            yield return Until(() => host.Game.Fingerprint() == Multiplayer.Current.Game.Fingerprint(), "avoir la même partie des deux côtés");

            before = Game;
            host.Kick(Multiplayer.Current.LocalPlayer);
            yield return WaitForScene(before, "revenir en solo");
            Assert.IsNull(Multiplayer.Current);
            Assert.AreEqual(solo, Profile.Wallet.Balance);
            Assert.AreEqual(1, Profile.Hardware.Items.Count);
            CollectionAssert.Contains(Notifications, "Votre ami vous a retiré de sa partie.");
            Assert.AreEqual(1, store.Saves.Count, "Sa progression chez Sam est gardée.");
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
