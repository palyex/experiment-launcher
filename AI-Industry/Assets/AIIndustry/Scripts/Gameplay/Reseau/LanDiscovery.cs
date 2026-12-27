using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace AIIndustry.Gameplay
{
    /// <summary>Partie trouvée sur le réseau de la maison.</summary>
    public sealed class FoundGame
    {
        public string HostName;
        public string Address;
        public int Port;
        public int Players;
        public float SeenAt;
    }

    /// <summary>
    /// Annonce une partie sur le réseau de la maison, ou écoute celles des autres. Le code d'entrée n'est jamais annoncé :
    /// il faut le demander à l'hôte.
    /// </summary>
    public sealed class LanDiscovery : IDisposable
    {
        private const int Port = 27959;
        private const float AnnounceEvery = 1.5f, ForgetAfter = 5f;
        private const string Signature = "AIINDUSTRY1";

        private readonly UdpClient _socket;
        private readonly List<FoundGame> _games = new List<FoundGame>();
        private readonly bool _isAnnouncing;
        private float _nextAnnounce;

        private LanDiscovery(UdpClient socket, bool isAnnouncing)
        {
            _socket = socket;
            _isAnnouncing = isAnnouncing;
        }

        public IReadOnlyList<FoundGame> Games => _games;

        /// <summary>Null si le réseau n'est pas disponible : on peut toujours rejoindre par adresse.</summary>
        public static LanDiscovery Announce() => Create(true);

        public static LanDiscovery Listen() => Create(false);

        private static LanDiscovery Create(bool isAnnouncing)
        {
            try
            {
                var socket = new UdpClient { EnableBroadcast = true, ExclusiveAddressUse = false };
                socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                socket.Client.Bind(new IPEndPoint(IPAddress.Any, isAnnouncing ? 0 : Port));
                socket.Client.Blocking = false;
                return new LanDiscovery(socket, isAnnouncing);
            }
            catch (SocketException)
            {
                return null;
            }
        }

        /// <summary>Côté hôte, à appeler régulièrement.</summary>
        public void Announce(string hostName, int port, int players, float time)
        {
            if (!_isAnnouncing || time < _nextAnnounce) return;
            _nextAnnounce = time + AnnounceEvery;
            byte[] message = Encoding.UTF8.GetBytes($"{Signature}|{port}|{players}|{hostName.Replace('|', ' ')}");
            foreach (IPAddress address in new[] { IPAddress.Broadcast, IPAddress.Loopback })
            {
                try { _socket.Send(message, message.Length, new IPEndPoint(address, Port)); }
                catch (SocketException) { } // pas de réseau : la partie reste joignable par adresse
            }
        }

        /// <summary>Côté invité : lit les annonces reçues.</summary>
        /// <returns>Vrai si la liste a changé.</returns>
        public bool Refresh(float time)
        {
            bool changed = _games.RemoveAll(game => time - game.SeenAt > ForgetAfter) > 0;
            try
            {
                for (int i = 0; i < 50 && _socket.Available > 0; i++)
                {
                    IPEndPoint from = null;
                    string[] parts = Encoding.UTF8.GetString(_socket.Receive(ref from)).Split('|');
                    if (parts.Length != 4 || parts[0] != Signature || !int.TryParse(parts[1], out int port) || port <= 0 || port > 65535 || !int.TryParse(parts[2], out int players)) continue;
                    string name = new string(parts[3].Where(letter => !char.IsControl(letter) && letter != '<' && letter != '>').Take(20).ToArray());
                    string address = from.Address.ToString();
                    // Notre propre ordinateur s'annonce deux fois : par la boucle locale et par le réseau.
                    FoundGame known = _games.Find(game => game.Port == port && (game.Address == address || game.HostName == name));
                    if (known == null)
                    {
                        if (_games.Count >= 8) continue;
                        _games.Add(known = new FoundGame { Address = address, Port = port });
                        changed = true;
                    }
                    changed |= known.HostName != name || known.Players != players;
                    known.HostName = name;
                    known.Players = players;
                    known.SeenAt = time;
                }
            }
            catch (SocketException) { }
            return changed;
        }

        /// <summary>Adresse de cet ordinateur sur le réseau de la maison, à donner aux amis.</summary>
        public static string LocalAddress()
        {
            try
            {
                foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces().Where(item => item.OperationalStatus == OperationalStatus.Up && item.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                             .OrderByDescending(item => item.GetIPProperties().GatewayAddresses.Count))
                foreach (UnicastIPAddressInformation address in network.GetIPProperties().UnicastAddresses)
                    if (address.Address.AddressFamily == AddressFamily.InterNetwork) return address.Address.ToString();
            }
            catch (NetworkInformationException) { }
            return "127.0.0.1";
        }

        public void Dispose() => _socket.Close();
    }
}
