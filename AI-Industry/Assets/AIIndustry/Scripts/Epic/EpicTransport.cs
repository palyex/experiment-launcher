using System;
using System.Collections.Generic;
using AIIndustry.Core;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;

namespace AIIndustry.Epic
{
    /// <summary>
    /// Liaison entre joueurs par les relais d'Epic : personne n'a de port à ouvrir, et personne ne voit l'adresse internet des autres.
    /// Epic ne transporte que de petits paquets : les messages sont découpés, puis recollés à l'arrivée.
    /// </summary>
    public sealed class EpicTransport : ITransport
    {
        private const int MaxFromGuest = 260 * 1024, MaxFromHost = 64 * 1024 * 1024;
        private const int MaxLinks = 12, MaxWaitingBytes = 80 * 1024 * 1024, PartsPerTick = 200;
        private const double ConnectSeconds = 25, RetrySeconds = 3, GoodbyeSeconds = 0.6;

        private sealed class Link
        {
            public int Id;
            public ProductUserId User;
            public bool IsUp;
            public double Age, RetryIn = RetrySeconds, GoodbyeIn = -1;
            public readonly Queue<byte[]> Outbox = new Queue<byte[]>();
            public int WaitingBytes;
            public MessageJoiner Inbox;
        }

        private readonly P2PInterface _p2p;
        private readonly ProductUserId _me, _host;
        private readonly Func<ProductUserId, bool> _isMember;
        private readonly SocketId _socket;
        private readonly Dictionary<string, Link> _byUser = new Dictionary<string, Link>();
        private readonly Dictionary<int, Link> _byId = new Dictionary<int, Link>();
        private readonly byte[] _buffer = new byte[P2PInterface.MAX_PACKET_SIZE];
        private readonly ulong _onRequest, _onUp, _onClosed;
        private int _nextId;
        private bool _isLeaving;

        /// <param name="host">Celui qui fait tourner la partie, ou null si c'est cet ordinateur.</param>
        /// <param name="isMember">Seuls les membres du salon peuvent ouvrir une liaison.</param>
        internal EpicTransport(P2PInterface p2p, ProductUserId me, ProductUserId host, string socketName, Func<ProductUserId, bool> isMember)
        {
            _p2p = p2p;
            _me = me;
            _host = host;
            _isMember = isMember;
            _socket = new SocketId { SocketName = socketName };
            var request = new AddNotifyPeerConnectionRequestOptions { LocalUserId = me, SocketId = _socket };
            _onRequest = p2p.AddNotifyPeerConnectionRequest(ref request, null, OnRequest);
            var up = new AddNotifyPeerConnectionEstablishedOptions { LocalUserId = me, SocketId = _socket };
            _onUp = p2p.AddNotifyPeerConnectionEstablished(ref up, null, OnUp);
            var closed = new AddNotifyPeerConnectionClosedOptions { LocalUserId = me, SocketId = _socket };
            _onClosed = p2p.AddNotifyPeerConnectionClosed(ref closed, null, OnClosed);
            if (host != null) Accept(host);
        }

        public event Action<int> Connected;
        public event Action<int> Disconnected;
        public event Action<int, byte[]> Received;

        /// <summary>Vrai quand les adieux sont partis et que tout est libéré.</summary>
        internal bool IsOver { get; private set; }

        internal ProductUserId UserOf(int peer) => _byId.TryGetValue(peer, out Link link) ? link.User : null;

        /// <summary>Le salon signale un départ avant que la liaison ne s'en aperçoive.</summary>
        internal void OnMemberGone(ProductUserId user)
        {
            if (_byUser.TryGetValue(user.ToString(), out Link link)) Remove(link);
        }

        public void Send(int peer, byte[] message)
        {
            if (!_byId.TryGetValue(peer, out Link link) || link.GoodbyeIn >= 0) return;
            if (link.WaitingBytes + message.Length > MaxWaitingBytes) // il ne lit plus rien
            {
                Disconnect(peer);
                return;
            }
            foreach (byte[] part in MessageParts.Split(message, P2PInterface.MAX_PACKET_SIZE))
            {
                link.Outbox.Enqueue(part);
                link.WaitingBytes += part.Length;
            }
            Flush(link);
        }

        public void Disconnect(int peer)
        {
            if (_byId.TryGetValue(peer, out Link link) && link.GoodbyeIn < 0) link.GoodbyeIn = GoodbyeSeconds;
        }

        public void Poll()
        {
            var next = new ReceivePacketOptions { LocalUserId = _me, MaxDataSizeBytes = P2PInterface.MAX_PACKET_SIZE };
            while (!_isLeaving)
            {
                ProductUserId from = null;
                SocketId socket = default;
                if (_p2p.ReceivePacket(ref next, ref from, ref socket, out _, new ArraySegment<byte>(_buffer), out uint size) != Result.Success) return;
                if (socket.SocketName != _socket.SocketName || size < 1 || !_byUser.TryGetValue(from.ToString(), out Link link)) continue;
                if (!link.IsUp) SetUp(link); // le premier paquet peut devancer l'annonce de la liaison
                if (!link.Inbox.Add(_buffer, (int)size, out byte[] message)) Remove(link);
                else if (message != null) Received?.Invoke(link.Id, message);
            }
        }

        /// <summary>Envoie ce qui attend. Appelé par le service, même après Dispose, pour que les adieux partent.</summary>
        internal void Advance(double seconds)
        {
            if (IsOver) return;
            foreach (Link link in new List<Link>(_byId.Values))
            {
                link.Age += seconds;
                Flush(link);
                // Celui qui prend le relais n'écoute peut-être pas encore : on frappe de nouveau à la porte.
                if (!link.IsUp && (link.RetryIn -= seconds) <= 0) Knock(link);
                if (!link.IsUp && link.Age > ConnectSeconds) Remove(link);
                else if (link.GoodbyeIn >= 0 && link.Outbox.Count == 0 && (link.GoodbyeIn -= seconds) <= 0) Remove(link);
                else if (link.GoodbyeIn >= 0 && link.Age > 60 * 60) Remove(link);
            }
            if (_isLeaving && ((_leavingFor += seconds) > 3 || _byId.Count == 0)) Release();
        }

        private double _leavingFor;

        public void Dispose()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            foreach (Link link in _byId.Values)
                if (link.GoodbyeIn < 0) link.GoodbyeIn = GoodbyeSeconds;
        }

        /// <summary>Coupe tout, tout de suite.</summary>
        internal void Release()
        {
            if (IsOver) return;
            IsOver = _isLeaving = true;
            foreach (Link link in new List<Link>(_byId.Values)) Remove(link);
            _p2p.RemoveNotifyPeerConnectionRequest(_onRequest);
            _p2p.RemoveNotifyPeerConnectionEstablished(_onUp);
            _p2p.RemoveNotifyPeerConnectionClosed(_onClosed);
        }

        private void OnRequest(ref OnIncomingConnectionRequestInfo info)
        {
            if (_host != null || _isLeaving || _byId.Count >= MaxLinks || !_isMember(info.RemoteUserId)) return;
            if (!_byUser.ContainsKey(info.RemoteUserId.ToString())) Accept(info.RemoteUserId);
        }

        private void Accept(ProductUserId user)
        {
            var link = new Link { Id = ++_nextId, User = user, Inbox = new MessageJoiner(_host == null ? MaxFromGuest : MaxFromHost) };
            _byUser[user.ToString()] = _byId[link.Id] = link;
            Knock(link);
        }

        private void Knock(Link link)
        {
            link.RetryIn = RetrySeconds;
            var accept = new AcceptConnectionOptions { LocalUserId = _me, RemoteUserId = link.User, SocketId = _socket };
            _p2p.AcceptConnection(ref accept);
        }

        private void OnUp(ref OnPeerConnectionEstablishedInfo info)
        {
            if (_byUser.TryGetValue(info.RemoteUserId.ToString(), out Link link) && !link.IsUp) SetUp(link);
        }

        private void SetUp(Link link)
        {
            link.IsUp = true;
            if (!_isLeaving) Connected?.Invoke(link.Id);
        }

        private void OnClosed(ref OnRemoteConnectionClosedInfo info)
        {
            if (_byUser.TryGetValue(info.RemoteUserId.ToString(), out Link link)) Remove(link);
        }

        private void Remove(Link link)
        {
            if (!_byId.Remove(link.Id)) return;
            _byUser.Remove(link.User.ToString());
            var close = new CloseConnectionOptions { LocalUserId = _me, RemoteUserId = link.User, SocketId = _socket };
            _p2p.CloseConnection(ref close);
            if (!_isLeaving) Disconnected?.Invoke(link.Id);
        }

        private void Flush(Link link)
        {
            if (!link.IsUp) return;
            for (int i = 0; i < PartsPerTick && link.Outbox.Count > 0; i++)
            {
                byte[] part = link.Outbox.Peek();
                var send = new SendPacketOptions
                {
                    LocalUserId = _me, RemoteUserId = link.User, SocketId = _socket, Channel = 0, Data = new ArraySegment<byte>(part),
                    AllowDelayedDelivery = true, Reliability = PacketReliability.ReliableOrdered
                };
                if (_p2p.SendPacket(ref send) != Result.Success) return; // file d'attente d'Epic pleine : on réessaie à l'image suivante
                link.Outbox.Dequeue();
                link.WaitingBytes -= part.Length;
            }
        }
    }
}
