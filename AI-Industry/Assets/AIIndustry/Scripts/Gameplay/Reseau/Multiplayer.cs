using System;
using System.Collections.Generic;
using System.Net.Sockets;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Partie à plusieurs en cours, chez l'hôte ou chez un invité. Elle survit aux changements de scène :
    /// déménager ou rendre visite recharge le décor, pas la partie.
    /// </summary>
    public sealed class Multiplayer : MonoBehaviour
    {
        private const float PoseInterval = 1f / 15f, SaveInterval = 15f;
        private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; // sans I, L, O, 0 et 1, qu'on confond

        private readonly Dictionary<PlayerId, PlayerPose> _poses = new Dictionary<PlayerId, PlayerPose>();
        private readonly List<string> _chat = new List<string>();
        private HostServer _host;
        private GuestClient _guest;
        private TcpTransport _transport;
        private LanDiscovery _discovery;
        private SharedGateway _gateway;
        private float _nextPose, _nextSave;

        /// <summary>Partie à plusieurs en cours, ou null en solo.</summary>
        public static Multiplayer Current { get; private set; }

        /// <summary>Pourquoi la dernière partie à plusieurs s'est arrêtée. À lire une fois.</summary>
        public static FarewellReason? LastFarewell { get; set; }

        public bool IsHost => _host != null;
        public SharedGame Game => _host != null ? _host.Game : _guest.Game;
        public PlayerId LocalPlayer => _host != null ? HostServer.HostId : _guest.LocalPlayer;

        /// <summary>Joueur dont on voit la rue : soi-même, ou l'ami à qui l'on rend visite.</summary>
        public PlayerId Street { get; private set; }

        /// <summary>Code et adresse à donner aux amis. Vides chez un invité.</summary>
        public string Code => _host != null ? _host.Code : "";
        public string Address { get; private set; } = "";

        /// <summary>Derniers messages écrits, prêts à afficher.</summary>
        public IReadOnlyList<string> Chat => _chat;

        public event Action PlayersChanged;
        public event Action<PlayerId, string> ChatReceived;

        /// <summary>La partie s'arrête sans que le joueur l'ait demandé.</summary>
        public event Action Ended;

        /// <summary>Il faut montrer une autre rue.</summary>
        public event Action StreetChanged;

        /// <summary>Ouvre une partie aux amis.</summary>
        /// <exception cref="SocketException">Le réseau n'est pas disponible.</exception>
        public static Multiplayer StartHost(string version, string name, string save, Money startingMoney, IReadOnlyList<PremisesSite> sites, string saveDirectory)
        {
            TcpTransport transport = TcpTransport.Host();
            Multiplayer hub = Create(transport);
            var game = new SharedGame(Environment.TickCount, startingMoney, sites, JsonUtility.FromJson<PlayerSave>);
            hub._host = new HostServer(transport, game, version, NewCode(), name, save, new GuestStore(saveDirectory));
            hub._host.Rejected += hub.OnRejected;
            hub._host.PoseReceived += hub.OnPose;
            hub._host.ChatReceived += hub.OnChat;
            hub._discovery = LanDiscovery.Announce();
            hub.Address = LanDiscovery.LocalAddress() + (transport.Port != TcpTransport.DefaultPort ? ":" + transport.Port : "");
            hub.Open();
            return hub;
        }

        /// <summary>Demande à entrer dans une partie. « joined » ou « refused » est appelé une seule fois.</summary>
        public static Multiplayer StartJoin(string address, int port, string version, string code, string key, string name, Money startingMoney, IReadOnlyList<PremisesSite> sites,
            Action joined, Action<FarewellReason> refused)
        {
            TcpTransport transport = TcpTransport.Join(address, port);
            Multiplayer hub = Create(transport);
            GuestClient guest = hub._guest = new GuestClient(transport, version, code, key, name, seed => new SharedGame(seed, startingMoney, sites, JsonUtility.FromJson<PlayerSave>));
            guest.Rejected += hub.OnRejected;
            guest.PoseReceived += hub.OnPose;
            guest.ChatReceived += hub.OnChat;
            guest.Joined += () =>
            {
                hub.Open();
                joined();
            };
            guest.Ended += reason =>
            {
                bool wasOpen = Current == hub;
                hub.Close();
                if (!wasOpen)
                {
                    refused(reason);
                    return;
                }
                LastFarewell = reason;
                hub.Ended?.Invoke();
            };
            return hub;
        }

        private static Multiplayer Create(TcpTransport transport)
        {
            var hub = new GameObject("Multijoueur").AddComponent<Multiplayer>();
            DontDestroyOnLoad(hub.gameObject);
            hub._transport = transport;
            return hub;
        }

        private void Open()
        {
            Current = this;
            Street = LocalPlayer;
            Game.PlayersChanged += OnPlayersChanged;
        }

        /// <summary>Passerelle de la scène qui vient de se charger. La précédente ne relaie plus rien.</summary>
        public SharedGateway CreateGateway()
        {
            _gateway?.Dispose();
            return _gateway = new SharedGateway(Game.Session, LocalPlayer, Submit);
        }

        /// <summary>Va chez un ami, ou rentre chez soi.</summary>
        public void Visit(PlayerId friend)
        {
            if (Street == friend || !Game.Has(friend)) return;
            Street = friend;
            StreetChanged?.Invoke();
        }

        public bool TryGetPose(PlayerId id, out PlayerPose pose) => _poses.TryGetValue(id, out pose);

        public void Say(string text)
        {
            if (_host != null) _host.SendChat(text);
            else _guest.SendChat(text);
        }

        public void Kick(PlayerId id) => _host?.Kick(id);

        /// <summary>À appeler à chaque image : la position n'est envoyée qu'une quinzaine de fois par seconde.</summary>
        public void ReportPose(Vector3 position, float yaw, float pitch)
        {
            if (Time.unscaledTime < _nextPose) return;
            _nextPose = Time.unscaledTime + PoseInterval;
            var pose = new PlayerPose(Street, position.x, position.y, position.z, yaw, pitch);
            if (_host != null) _host.SendPose(pose);
            else _guest.SendPose(pose);
        }

        /// <summary>Quitte la partie, ou la ferme pour tout le monde si l'on est l'hôte.</summary>
        public void Close()
        {
            if (Current == this) Current = null;
            _gateway?.Dispose();
            _host?.Dispose();
            _guest?.Dispose();
            _discovery?.Dispose();
            enabled = false;
            Destroy(gameObject);
        }

        private void Submit(IGameCommand command)
        {
            if (_host != null) _host.Submit(command);
            else _guest.Submit(command);
        }

        private void Update()
        {
            _guest?.Poll();
            if (_host == null) return;
            _host.Advance(Time.deltaTime);
            _discovery?.Announce(Game.NameOf(HostServer.HostId), _transport.Port, Game.Players.Count, Time.unscaledTime);
            if (Time.unscaledTime < _nextSave) return;
            _nextSave = Time.unscaledTime + SaveInterval;
            _host.SaveGuests();
        }

        private void OnApplicationQuit() => Close();

        private void OnPlayersChanged()
        {
            foreach (PlayerId id in new List<PlayerId>(_poses.Keys))
                if (!Game.Has(id)) _poses.Remove(id);
            PlayersChanged?.Invoke();
            if (!Game.Has(Street)) Visit(LocalPlayer); // l'ami visité est parti
        }

        private void OnRejected(RejectionReason reason) => _gateway?.Reject(reason);
        private void OnPose(PlayerId id, PlayerPose pose) => _poses[id] = pose;

        private void OnChat(PlayerId id, string text)
        {
            _chat.Add($"{Game.NameOf(id)} : {text}");
            if (_chat.Count > 60) _chat.RemoveAt(0);
            ChatReceived?.Invoke(id, text);
        }

        private static string NewCode()
        {
            var random = new byte[5];
            using (var source = System.Security.Cryptography.RandomNumberGenerator.Create()) source.GetBytes(random);
            return new string(Array.ConvertAll(random, value => CodeLetters[value % CodeLetters.Length]));
        }
    }
}
