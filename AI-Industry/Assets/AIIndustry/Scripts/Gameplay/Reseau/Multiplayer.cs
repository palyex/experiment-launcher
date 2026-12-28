using System;
using System.Collections.Generic;
using System.Net.Sockets;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Partie à plusieurs en cours, sur l'ordinateur qui la fait tourner comme sur les autres. Elle survit aux changements de scène :
    /// déménager recharge le décor, pas la partie.
    /// </summary>
    public sealed class Multiplayer : MonoBehaviour
    {
        private const float PoseInterval = 1f / 15f;
        private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; // sans I, L, O, 0 et 1, qu'on confond

        private readonly Dictionary<PlayerId, PlayerPose> _poses = new Dictionary<PlayerId, PlayerPose>();
        private readonly List<string> _chat = new List<string>();
        private HostServer _host;
        private GuestClient _guest;
        private int _port;
        private LanDiscovery _discovery;
        private SharedGateway _gateway;
        private float _nextPose;

        /// <summary>Partie à plusieurs en cours, ou null en solo.</summary>
        public static Multiplayer Current { get; private set; }

        /// <summary>Pourquoi la dernière partie à plusieurs s'est arrêtée. À lire une fois.</summary>
        public static FarewellReason? LastFarewell { get; set; }

        public bool IsHost => _host != null;
        public SharedGame Game => _host != null ? _host.Game : _guest.Game;
        public PlayerId LocalPlayer => _host != null ? HostServer.HostId : _guest.LocalPlayer;

        /// <summary>Code à donner aux amis. En ligne, tous les joueurs l'ont.</summary>
        public string Code => Room != null ? Room.Code : _host != null ? _host.Code : "";

        /// <summary>Adresse sur le réseau de la maison. Vide en ligne, et chez un invité.</summary>
        public string Address { get; private set; } = "";

        /// <summary>Salon en ligne, ou null sur le réseau de la maison.</summary>
        public IOnlineRoom Room { get; private set; }

        /// <summary>Numéro de relais du salon quand cette liaison a commencé.</summary>
        public int StartedRelay { get; private set; }

        /// <summary>Derniers messages écrits, prêts à afficher.</summary>
        public IReadOnlyList<string> Chat => _chat;

        public event Action PlayersChanged;
        public event Action<PlayerId, string> ChatReceived;

        /// <summary>La partie s'arrête sans que le joueur l'ait demandé. Donne la raison, et le salon en ligne s'il y en avait un.</summary>
        public event Action<FarewellReason, IOnlineRoom> Ended;

        /// <summary>Ouvre une partie sur le réseau de la maison.</summary>
        /// <exception cref="SocketException">Le réseau n'est pas disponible.</exception>
        public static Multiplayer StartHost(string version, string name, string save, Money startingMoney, IReadOnlyList<PremisesSite> sites)
        {
            TcpTransport transport = TcpTransport.Host();
            Multiplayer hub = StartHost(transport, NewCode(), version, name, save, startingMoney, sites);
            hub._discovery = LanDiscovery.Announce();
            hub._port = transport.Port;
            hub.Address = LanDiscovery.LocalAddress() + (transport.Port != TcpTransport.DefaultPort ? ":" + transport.Port : "");
            return hub;
        }

        /// <summary>Fait tourner la partie d'un salon en ligne.</summary>
        public static Multiplayer StartHost(IOnlineRoom room, string version, string name, string save, Money startingMoney, IReadOnlyList<PremisesSite> sites)
        {
            Multiplayer hub = StartHost(room.CreateTransport(), room.Code, version, name, save, startingMoney, sites);
            hub.Room = room;
            hub.StartedRelay = room.Relay;
            hub._host.Expelled += room.Expel;
            return hub;
        }

        private static Multiplayer StartHost(ITransport transport, string code, string version, string name, string save, Money startingMoney, IReadOnlyList<PremisesSite> sites)
        {
            Multiplayer hub = Create();
            var game = new SharedGame(Environment.TickCount, startingMoney, sites, JsonUtility.FromJson<PlayerSave>);
            hub._host = new HostServer(transport, game, version, code, name, save);
            hub._host.Rejected += hub.OnRejected;
            hub._host.PoseReceived += hub.OnPose;
            hub._host.ChatReceived += hub.OnChat;
            hub.Open();
            return hub;
        }

        /// <summary>Demande à entrer dans une partie du réseau de la maison. « joined » ou « refused » est appelé une seule fois.</summary>
        public static Multiplayer StartJoin(string address, int port, string version, string code, string key, string name, string save, Money startingMoney, IReadOnlyList<PremisesSite> sites,
            Action joined, Action<FarewellReason> refused) => StartJoin(TcpTransport.Join(address, port), null, version, code, key, name, save, startingMoney, sites, joined, refused);

        /// <summary>Entre dans la partie d'un salon en ligne.</summary>
        public static Multiplayer StartJoin(IOnlineRoom room, string version, string key, string name, string save, Money startingMoney, IReadOnlyList<PremisesSite> sites,
            Action joined, Action<FarewellReason> refused) => StartJoin(room.CreateTransport(), room, version, room.Code, key, name, save, startingMoney, sites, joined, refused);

        private static Multiplayer StartJoin(ITransport transport, IOnlineRoom room, string version, string code, string key, string name, string save, Money startingMoney,
            IReadOnlyList<PremisesSite> sites, Action joined, Action<FarewellReason> refused)
        {
            Multiplayer hub = Create();
            hub.Room = room;
            hub.StartedRelay = room?.Relay ?? 0;
            GuestClient guest = hub._guest = new GuestClient(transport, version, code, key, name, save, seed => new SharedGame(seed, startingMoney, sites, JsonUtility.FromJson<PlayerSave>));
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
                if (Current == hub)
                {
                    hub.Interrupt(reason);
                    return;
                }
                hub.Room = null;
                hub.Close();
                refused(reason);
            };
            return hub;
        }

        /// <summary>Arrête cette liaison. Le salon en ligne, lui, peut continuer avec quelqu'un d'autre.</summary>
        private void Interrupt(FarewellReason reason)
        {
            IOnlineRoom room = Room;
            Room = null;
            Close();
            Ended?.Invoke(reason, room);
        }

        private static Multiplayer Create()
        {
            var hub = new GameObject("Multijoueur").AddComponent<Multiplayer>();
            DontDestroyOnLoad(hub.gameObject);
            return hub;
        }

        private void Open()
        {
            Current = this;
            Game.PlayersChanged += OnPlayersChanged;
        }

        /// <summary>Passerelle de la scène qui vient de se charger. La précédente ne relaie plus rien.</summary>
        public SharedGateway CreateGateway()
        {
            _gateway?.Dispose();
            return _gateway = new SharedGateway(Game.Session, LocalPlayer, Submit);
        }

        public bool TryGetPose(PlayerId id, out PlayerPose pose) => _poses.TryGetValue(id, out pose);

        public void Say(string text)
        {
            if (_host != null) _host.SendChat(text);
            else _guest.SendChat(text);
        }

        public void Kick(PlayerId id) => _host?.Kick(id);

        /// <summary>À appeler à chaque image : la position n'est envoyée qu'une quinzaine de fois par seconde.</summary>
        public void ReportPose(Vector3 position, float yaw, float pitch, Region region, VehiclePose? vehicle, VehiclePose? borrowed = null)
        {
            if (Time.unscaledTime < _nextPose) return;
            _nextPose = Time.unscaledTime + PoseInterval;
            var pose = new PlayerPose(position.x, position.y, position.z, yaw, pitch, region, vehicle, borrowed);
            if (_host != null) _host.SendPose(pose);
            else _guest.SendPose(pose);
        }

        /// <summary>Quitte la partie, ou la ferme pour tout le monde si l'on est l'hôte.</summary>
        public void Close()
        {
            if (Current == this) Current = null;
            if (Game != null) Game.PlayersChanged -= OnPlayersChanged; // les départs qui suivent ne nous ramènent plus chez nous
            _gateway?.Dispose();
            _host?.Dispose();
            _guest?.Dispose();
            Room?.Dispose();
            Room = null;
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
            // Le salon a fermé, ou il a désigné un autre ordinateur.
            if (Current == this && Room != null && (!Room.IsOpen || Room.Relay != StartedRelay)) Interrupt(FarewellReason.Closed);
            if (_host == null || Current != this) return;
            _host.Advance(Time.deltaTime);
            _discovery?.Announce(Game.NameOf(HostServer.HostId), _port, Game.Players.Count, Time.unscaledTime);
        }

        private void OnApplicationQuit() => Close();

        private void OnPlayersChanged()
        {
            foreach (PlayerId id in new List<PlayerId>(_poses.Keys))
                if (!Game.Has(id)) _poses.Remove(id);
            PlayersChanged?.Invoke();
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
