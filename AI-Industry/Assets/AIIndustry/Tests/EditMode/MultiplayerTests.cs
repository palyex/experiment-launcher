using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Partie à plusieurs, sans réseau : les messages passent par la mémoire.</summary>
    public class MultiplayerTests
    {
        /// <summary>Relie un hôte et ses invités dans le même programme.</summary>
        internal sealed class MemoryNetwork
        {
            public readonly End Host = new End();
            private int _next = 1;

            public End Connect()
            {
                int peer = _next++;
                var guest = new End();
                guest.Links[0] = (Host, peer);
                Host.Links[peer] = (guest, 0);
                guest.Queue.Enqueue(() => guest.RaiseConnected(0));
                Host.Queue.Enqueue(() => Host.RaiseConnected(peer));
                return guest;
            }

            public sealed class End : ITransport
            {
                public readonly Dictionary<int, (End End, int Peer)> Links = new Dictionary<int, (End, int)>();
                public readonly Queue<Action> Queue = new Queue<Action>();
                public event Action<int> Connected;
                public event Action<int> Disconnected;
                public event Action<int, byte[]> Received;

                public void RaiseConnected(int peer) => Connected?.Invoke(peer);

                public void Send(int peer, byte[] message)
                {
                    if (Links.TryGetValue(peer, out (End End, int Peer) link)) link.End.Queue.Enqueue(() => link.End.Received?.Invoke(link.Peer, message));
                }

                public void Disconnect(int peer)
                {
                    if (!Links.TryGetValue(peer, out (End End, int Peer) link)) return;
                    Links.Remove(peer);
                    link.End.Links.Remove(link.Peer);
                    link.End.Queue.Enqueue(() => link.End.Disconnected?.Invoke(link.Peer));
                }

                public void Poll()
                {
                    while (Queue.Count > 0) Queue.Dequeue()();
                }

                public void Dispose()
                {
                    foreach (int peer in Links.Keys.ToArray()) Disconnect(peer);
                }
            }
        }

        private const string Version = "1", Code = "ABCDE", AliceKey = "cle-secrete-de-alice", BobKey = "cle-secrete-de-bob";

        private MemoryNetwork _network;
        private HostServer _host;

        private static SharedGame NewGame(int seed) => new SharedGame(seed, Money.FromEuros(500), new[]
        {
            new PremisesSite(Premises.Bedroom, new[] { new DeviceDefinition(PlayerProfile.PersonalComputerId, null, true, false, 60) }, SpaceLayout.Default)
        }, JsonUtility.FromJson<PlayerSave>);

        [SetUp]
        public void Open()
        {
            _network = new MemoryNetwork();
            _host = new HostServer(_network.Host, NewGame(7), Version, Code, "Hôte", null);
        }

        private GuestClient Join(string key, string name, string code = Code, string version = Version, string save = null)
        {
            var guest = new GuestClient(_network.Connect(), version, code, key, name, save, NewGame);
            Exchange(guest);
            return guest;
        }

        private static string Progress(Action<PlayerSave> change)
        {
            var save = new PlayerSave { moneyCents = 50000 };
            change(save);
            return JsonUtility.ToJson(save);
        }

        private void Exchange(params GuestClient[] guests) => Run(0, guests);

        private void Run(double seconds, params GuestClient[] guests)
        {
            for (int i = 0; i < Math.Max(3, seconds * 30); i++)
            {
                foreach (GuestClient guest in guests) guest.Poll();
                _host.Advance(seconds > 0 ? 1.0 / 30 : 0);
            }
            foreach (GuestClient guest in guests) guest.Poll();
        }

        private static PlayerProfile Of(SharedGame game, PlayerId id) => game.Session.TryGetPlayer(id, out PlayerProfile profile) ? profile : null;

        [Test]
        public void Tout_le_monde_voit_exactement_la_meme_partie()
        {
            _host.Submit(new CreateModelCommand("Pixel", AiKind.Text));
            Run(3);
            GuestClient alice = Join(AliceKey, "Alice");
            Assert.AreEqual(2, alice.Game.Players.Count);
            Assert.AreEqual("Pixel", Of(alice.Game, HostServer.HostId).Lab.Model.Name, "L'arrivante reçoit ce qui s'est passé avant elle.");

            alice.Submit(new OrderCommand(ProductCatalog.All.First(product => product.RequiredLevel <= 1).Id));
            alice.Submit(new CreateModelCommand("Nova", AiKind.Image));
            alice.Submit(new TrainVersionCommand(AiData.Public));
            _host.Submit(new TrainVersionCommand(AiData.Public));
            Run(4, alice);
            GuestClient bob = Join(BobKey, "Bob");
            Run(70, alice, bob);

            Assert.IsFalse(alice.HasEnded, "Aucun désaccord pendant une minute.");
            Assert.IsFalse(bob.HasEnded);
            Assert.AreEqual(_host.Game.Fingerprint(), alice.Game.Fingerprint());
            Assert.AreEqual(_host.Game.Fingerprint(), bob.Game.Fingerprint());
            Assert.AreEqual("Nova", Of(bob.Game, alice.LocalPlayer).Lab.Model.Name);
            Assert.AreEqual(1, Of(_host.Game, alice.LocalPlayer).Hardware.Items.Count);
        }

        [Test]
        public void Un_invite_nagit_que_sur_ses_affaires()
        {
            GuestClient alice = Join(AliceKey, "Alice");
            var reasons = new List<RejectionReason>();
            alice.Rejected += reasons.Add;
            alice.Submit(new ToggleDeviceCommand(HostServer.HostId, PlayerProfile.PersonalComputerId));
            Exchange(alice);
            CollectionAssert.AreEqual(new[] { RejectionReason.NotAllowed }, reasons);
            Assert.IsTrue(Of(_host.Game, HostServer.HostId).Space.TryGetDevice(PlayerProfile.PersonalComputerId, out DeviceState state) && state.IsOn);

            alice.Submit(new DebugAdjustMoneyCommand(Money.FromEuros(1000000)));
            Exchange(alice);
            Assert.AreEqual(2, reasons.Count, "Les outils de test n'existent pas à plusieurs.");
            Assert.AreEqual(Money.FromEuros(500), Of(_host.Game, alice.LocalPlayer).Wallet.Balance);
        }

        [Test]
        public void Un_message_trafique_exclut_son_auteur()
        {
            foreach (byte[] message in new[] { new byte[] { 1, 250 }, new byte[] { 1, 2, 0, 0 }, new byte[] { 99 }, new byte[9000], new byte[0] })
            {
                GuestClient alice = Join(AliceKey, "Alice");
                Assert.AreEqual(2, _host.Game.Players.Count);
                _network.Host.Queue.Enqueue(() => { });
                int peer = _network.Host.Links.Keys.Single();
                _network.Host.Links[peer].End.Send(0, message);
                Exchange(alice);
                Assert.IsTrue(alice.HasEnded);
                Assert.AreEqual(1, _host.Game.Players.Count);
            }
        }

        [Test]
        public void Des_messages_au_hasard_ne_font_jamais_planter_lhote()
        {
            var dice = new System.Random(3);
            for (int i = 0; i < 3000; i++)
            {
                var message = new byte[dice.Next(1, 40)];
                dice.NextBytes(message);
                message[0] = (byte)(i % 40);
                try { CommandCodec.Read(message); }
                catch (InvalidDataException) { }
            }
        }

        [Test]
        public void Un_texte_qui_annonce_des_gigaoctets_est_refuse_sans_les_reserver()
        {
            // Renommer l'IA, avec un nom de 2 milliards de lettres dont aucune n'est envoyée.
            byte[] honest = CommandCodec.Write(new RenameModelCommand("a"));
            var message = new byte[] { honest[0], 0xFF, 0xFF, 0xFF, 0xFF, 0x07 };
            long before = GC.GetTotalMemory(true);
            for (int i = 0; i < 20; i++) Assert.Throws<InvalidDataException>(() => CommandCodec.Read(message));
            Assert.Less(GC.GetTotalMemory(false) - before, 50000000);
        }

        [Test]
        public void Chaque_demande_du_jeu_sait_voyager()
        {
            foreach (Type type in typeof(IGameCommand).Assembly.GetTypes().Where(type => typeof(IGameCommand).IsAssignableFrom(type) && !type.IsAbstract && !type.Name.StartsWith("Debug")))
            {
                object[] arguments = type.GetConstructors().Single().GetParameters().Select(parameter => Sample(parameter.ParameterType)).ToArray();
                var command = (IGameCommand)Activator.CreateInstance(type, arguments);
                IGameCommand copy = CommandCodec.Read(CommandCodec.Write(command));
                Assert.AreEqual(type, copy.GetType());
                CollectionAssert.AreEqual(CommandCodec.Write(command), CommandCodec.Write(copy), type.Name);
            }
        }

        private static object Sample(Type type) =>
            type == typeof(string) ? "abc" : type == typeof(string[]) ? new[] { "a", "b" } : type == typeof(int) ? 12 : type == typeof(double) ? 0.5 : type == typeof(bool) ? true : type == typeof(Placement) ? new Placement(1, 0, -1, 90)
            : type == typeof(IGameCommand) ? new PickUpParcelsCommand() : type == typeof(AiLook) ? new AiLook(AiShape.Drop, AiEyes.Star, AiTint.Red, AiAura.Orbit, AiMood.Joker)
            : type == typeof(PlayerId) ? new PlayerId(3) : type == typeof(Money) ? Money.FromEuros(5) : type.IsEnum ? Enum.GetValues(type).GetValue(1)
            : Nullable.GetUnderlyingType(type) != null ? Enum.GetValues(Nullable.GetUnderlyingType(type)).GetValue(1) : throw new NotSupportedException(type.Name);

        [Test]
        public void On_ne_peut_pas_deviner_le_code_en_essayant_tout()
        {
            FarewellReason? Try(string code)
            {
                FarewellReason? reason = null;
                var guest = new GuestClient(_network.Connect(), Version, code, AliceKey, "Alice", null, NewGame);
                guest.Ended += value => reason = value;
                Exchange(guest);
                return guest.Game != null ? (FarewellReason?)null : reason;
            }
            for (int i = 0; i < 10; i++) Assert.AreEqual(FarewellReason.WrongCode, Try("ZZZZZ"));
            Assert.AreEqual(FarewellReason.Unreachable, Try("ZZZZZ"), "La porte se ferme.");
            Run(3);
            Assert.IsNull(Try(Code), "Avec le bon code, on entre toujours.");
        }

        [Test]
        public void Le_code_la_version_et_le_nombre_de_places_sont_verifies()
        {
            FarewellReason? Refusal(GuestClient guest)
            {
                FarewellReason? reason = null;
                guest.Ended += value => reason = value;
                Exchange(guest);
                return reason;
            }
            Assert.AreEqual(FarewellReason.WrongCode, Refusal(new GuestClient(_network.Connect(), Version, "ZZZZZ", AliceKey, "Alice", null, NewGame)));
            Assert.AreEqual(FarewellReason.OtherVersion, Refusal(new GuestClient(_network.Connect(), "2", Code, AliceKey, "Alice", null, NewGame)));
            for (int i = 0; i < SharedGame.MaxPlayers - 1; i++) Assert.IsNotNull(Join("cle-secrete-numero-" + i, "Ami", "abcde").Game);
            Assert.AreEqual(FarewellReason.Full, Refusal(new GuestClient(_network.Connect(), Version, Code, AliceKey, "Alice", null, NewGame)));
            CollectionAssert.AreEqual(new[] { "Hôte", "Ami", "Ami 2", "Ami 3", "Ami 4", "Ami 5" }, _host.Game.Players.Select(_host.Game.NameOf));
        }

        [Test]
        public void Chacun_arrive_avec_sa_partie_et_repart_avec()
        {
            GuestClient alice = Join(AliceKey, "Alice", save: Progress(save => save.moneyCents = 123400));
            Assert.AreEqual(Money.FromEuros(1234), Of(_host.Game, alice.LocalPlayer).Wallet.Balance, "Elle continue sa partie solo.");
            Assert.AreEqual(Money.FromEuros(500), Of(alice.Game, HostServer.HostId).Wallet.Balance, "Celle de l'hôte ne bouge pas.");
            alice.Submit(new CreateModelCommand("Nova", AiKind.Image));
            Exchange(alice);
            PlayerSave kept = alice.Game.Session.CreateSave(alice.LocalPlayer);
            alice.Dispose();
            Exchange();
            Assert.AreEqual("Nova", Of(Join(AliceKey, "Alice", save: JsonUtility.ToJson(kept)).Game, new PlayerId(2)).Lab.Model.Name);
        }

        [Test]
        public void Une_partie_illisible_ou_trafiquee_nentre_pas()
        {
            foreach (string save in new[] { "{", "pas du json", "[]", "{}x", "null", "{\"premises\":1e300}", "{\"devices\":[{\"id\":1e300}]}", "{\"a\":" + new string('[', 100000), Progress(value => value.version = 99), Progress(value => value.version = 0), Progress(value => value.moneyCents = long.MaxValue) })
            {
                FarewellReason? reason = null;
                var guest = new GuestClient(_network.Connect(), Version, Code, AliceKey, "Alice", save, NewGame);
                guest.Ended += value => reason = value;
                Exchange(guest);
                Assert.AreEqual(FarewellReason.BadSave, reason, save);
                Assert.AreEqual(1, _host.Game.Players.Count);
                Run(3);
            }
        }

        [Test]
        public void Des_parties_abimees_au_hasard_ne_font_jamais_planter_lhote()
        {
            // Une vraie partie bien remplie, dont on remplace des morceaux par n'importe quoi.
            GuestClient alice = Join(AliceKey, "Alice");
            alice.Submit(new CreateModelCommand("Nova", AiKind.Image));
            foreach (ProductDefinition product in ProductCatalog.All.Where(product => product.RequiredLevel <= 1).Take(3)) alice.Submit(new OrderCommand(product.Id));
            Exchange(alice);
            string good = JsonUtility.ToJson(alice.Game.Session.CreateSave(alice.LocalPlayer));
            Assert.IsTrue(_host.Game.CanRead(good));
            string[] junk = { "-1", "999999999", "1e300", "1e17", "-1e17", "0.5", "\"x\"", "null", "[]", "{}", "true", "0" };
            var dice = new System.Random(5);
            for (int i = 0; i < 400; i++)
            {
                MatchCollection values = Regex.Matches(good, "(?<=:)(-?[0-9.]+|true|false|\"[^\"]*\")");
                Match value = values[dice.Next(values.Count)];
                string bad = good.Remove(value.Index, value.Length).Insert(value.Index, junk[dice.Next(junk.Length)]);
                if (!_host.Game.CanRead(bad)) continue;
                SharedGame game = NewGame(3);
                Assert.DoesNotThrow(() =>
                {
                    game.Apply(SharedGame.JoinEntry(new PlayerId(5), "Alice", bad));
                    game.Apply(SharedGame.TicksEntry(100));
                }, bad);
            }
        }

        [Test]
        public void Un_joueur_exclu_ne_revient_pas()
        {
            GuestClient alice = Join(AliceKey, "Alice");
            _host.Kick(alice.LocalPlayer);
            Exchange(alice);
            Assert.IsTrue(alice.HasEnded);
            Assert.IsNull(Join(AliceKey, "Alice").Game);
        }

        [Test]
        public void On_peut_donner_de_largent_a_un_ami_mais_pas_en_creer()
        {
            GuestClient alice = Join(AliceKey, "Alice");
            var reasons = new List<RejectionReason>();
            alice.Rejected += reasons.Add;
            alice.Submit(new GiveMoneyCommand(HostServer.HostId, Money.FromEuros(100)));
            Exchange(alice);
            CollectionAssert.AreEqual(new[] { RejectionReason.LevelTooLow }, reasons);

            PlayerProfile profile = Of(_host.Game, alice.LocalPlayer);
            PlayerSave save = _host.Game.Session.CreateSave(alice.LocalPlayer);
            save.experience = 100000;
            _host.Kick(alice.LocalPlayer);
            GuestClient bob = Join(BobKey, "Bob", save: JsonUtility.ToJson(save));
            bob.Rejected += reasons.Add;
            bob.Submit(new GiveMoneyCommand(HostServer.HostId, Money.FromEuros(100)));
            bob.Submit(new GiveMoneyCommand(HostServer.HostId, Money.FromEuros(-100)));
            bob.Submit(new GiveMoneyCommand(HostServer.HostId, Money.FromEuros(9999)));
            bob.Submit(new GiveMoneyCommand(bob.LocalPlayer, Money.FromEuros(1)));
            Exchange(bob);
            Assert.AreEqual(4, reasons.Count);
            Assert.AreEqual(Money.FromEuros(600), Of(bob.Game, HostServer.HostId).Wallet.Balance);
            Assert.AreEqual(Money.FromEuros(400), Of(bob.Game, bob.LocalPlayer).Wallet.Balance);
        }

        [Test]
        public void On_se_parle_et_on_se_voit()
        {
            GuestClient alice = Join(AliceKey, "Alice"), bob = Join(BobKey, "Bob");
            var heard = new List<string>();
            _host.ChatReceived += (from, text) => heard.Add(_host.Game.NameOf(from) + ":" + text);
            bob.ChatReceived += (from, text) => heard.Add(bob.Game.NameOf(from) + ":" + text);
            PlayerPose seen = default;
            bob.PoseReceived += (from, pose) => { if (from == alice.LocalPlayer) seen = pose; };
            alice.SendChat("  <b>salut</b>\n ");
            alice.SendPose(new PlayerPose(1f, 2f, 3f, 90f, 5f, Region.Mountain, new VehiclePose(4f, 5f, 6f, 7f, 8f, true)));
            Exchange(alice, bob);
            CollectionAssert.AreEqual(new[] { "Alice:bsalut/b", "Alice:bsalut/b" }, heard);
            Assert.AreEqual(3f, seen.Z);
            Assert.AreEqual(Region.Mountain, seen.Region, "Les autres savent sur quelle carte elle est.");
            Assert.AreEqual(8f, seen.Vehicle.Value.Steering);
            for (int i = 0; i < 30; i++) alice.SendChat("spam");
            Exchange(alice, bob);
            Assert.Less(heard.Count, 14, "Une rafale de messages est coupée.");
        }

        [Test]
        public void Les_calculs_exacts_donnent_les_memes_valeurs_que_ceux_du_systeme()
        {
            for (double x = 0.01; x < 400; x *= 1.17)
            {
                Assert.AreEqual(Math.Log(x), ExactMath.Log(x), 1e-12);
                Assert.AreEqual(Math.Pow(x, 1.6), ExactMath.Pow(x, 1.6), 1e-8);
                Assert.AreEqual(Math.Exp(-x), ExactMath.Exp(-x), 1e-14);
            }
            Assert.AreEqual(8, ExactMath.Pow(4, 1.5));
        }
    }
}
