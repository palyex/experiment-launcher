using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Liaison directe entre ordinateurs, sur le réseau de la maison ou par adresse internet.
    /// Chaque message est précédé de sa longueur. Les fils d'exécution secondaires ne font que lire et écrire :
    /// tout le reste arrive par Poll.
    /// </summary>
    public sealed class TcpTransport : ITransport
    {
        public const int DefaultPort = 27960, PortTries = 6;
        private const int MaxFromGuest = 260 * 1024, MaxFromHost = 64 * 1024 * 1024, MaxLinks = 12, MaxWaitingMessages = 4000, ConnectSeconds = 6;

        private sealed class Link
        {
            public int Id;
            public TcpClient Client;
            public readonly BlockingCollection<byte[]> Outbox = new BlockingCollection<byte[]>();
            public int IsClosed;
        }

        private readonly ConcurrentQueue<Action> _events = new ConcurrentQueue<Action>();
        private readonly ConcurrentDictionary<int, Link> _links = new ConcurrentDictionary<int, Link>();
        private readonly TcpListener _listener;
        private readonly int _maxMessage;
        private int _nextId;
        private volatile bool _isDisposed;

        private TcpTransport(TcpListener listener)
        {
            _listener = listener;
            _maxMessage = listener != null ? MaxFromGuest : MaxFromHost;
        }

        public event Action<int> Connected;
        public event Action<int> Disconnected;
        public event Action<int, byte[]> Received;

        /// <summary>Port ouvert par l'hôte.</summary>
        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        /// <summary>Ouvre une partie. Essaie quelques ports si le premier est déjà pris.</summary>
        /// <exception cref="SocketException">Aucun port libre.</exception>
        public static TcpTransport Host(int port = DefaultPort)
        {
            for (int i = 0; ; i++)
            {
                var listener = new TcpListener(IPAddress.Any, port + i);
                try
                {
                    listener.Start();
                }
                catch (SocketException) when (i < PortTries - 1)
                {
                    continue;
                }
                var transport = new TcpTransport(listener);
                Run("Accueil", transport.Accept);
                return transport;
            }
        }

        /// <summary>Rejoint un hôte. « Disconnected » arrive si personne ne répond.</summary>
        public static TcpTransport Join(string address, int port)
        {
            var transport = new TcpTransport(null);
            Run("Connexion", () =>
            {
                var client = new TcpClient();
                try
                {
                    if (!client.ConnectAsync(address, port).Wait(TimeSpan.FromSeconds(ConnectSeconds))) throw new IOException("Pas de réponse.");
                    transport.Open(client);
                }
                catch (Exception)
                {
                    client.Close();
                    transport._events.Enqueue(() => transport.Disconnected?.Invoke(0));
                }
            });
            return transport;
        }

        /// <summary>Sépare « 192.168.1.20:27961 » en adresse et port.</summary>
        public static bool TryParse(string text, out string address, out int port)
        {
            string[] parts = (text ?? "").Trim().Split(':');
            address = parts[0].Trim();
            port = DefaultPort;
            return address.Length > 0 && parts.Length <= 2 && Uri.CheckHostName(address) != UriHostNameType.Unknown
                && (parts.Length == 1 || int.TryParse(parts[1], out port) && port > 0 && port < 65536);
        }

        public void Send(int peer, byte[] message)
        {
            if (!_links.TryGetValue(peer, out Link link)) return;
            // Un invité qui ne lit plus rien ferait gonfler la mémoire de l'hôte.
            if (link.Outbox.Count > MaxWaitingMessages) Close(link);
            else TryAdd(link, message);
        }

        /// <summary>Coupe la liaison après l'envoi des derniers messages.</summary>
        public void Disconnect(int peer)
        {
            if (_links.TryGetValue(peer, out Link link)) link.Outbox.CompleteAdding();
        }

        public void Poll()
        {
            while (!_isDisposed && _events.TryDequeue(out Action happened)) happened();
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            _listener?.Stop();
            foreach (Link link in _links.Values) link.Outbox.CompleteAdding(); // les adieux partent encore
        }

        private void Accept()
        {
            while (!_isDisposed)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    if (_links.Count >= MaxLinks) client.Close();
                    else Open(client);
                }
                catch (Exception error) when (error is SocketException || error is ObjectDisposedException || error is InvalidOperationException)
                {
                    if (_isDisposed) return;
                    Thread.Sleep(50);
                }
            }
        }

        private void Open(TcpClient client)
        {
            client.NoDelay = true; // sinon Windows garde les petits messages quelques instants
            client.SendTimeout = 10000;
            var link = new Link { Id = Interlocked.Increment(ref _nextId), Client = client };
            _links[link.Id] = link;
            _events.Enqueue(() => Connected?.Invoke(link.Id));
            Run("Envoi", () => Write(link));
            Run("Lecture", () => Read(link));
        }

        private void Read(Link link)
        {
            try
            {
                using var reader = new BinaryReader(new BufferedStream(link.Client.GetStream()));
                while (true)
                {
                    int length = reader.ReadInt32();
                    if (length < 0 || length > _maxMessage) break;
                    byte[] message = reader.ReadBytes(length);
                    if (message.Length < length) break;
                    if (_events.Count > MaxWaitingMessages * MaxLinks) break;
                    _events.Enqueue(() => Received?.Invoke(link.Id, message));
                }
            }
            catch (Exception error) when (error is IOException || error is ObjectDisposedException || error is InvalidOperationException) { }
            Close(link);
        }

        private void Write(Link link)
        {
            try
            {
                NetworkStream stream = link.Client.GetStream();
                foreach (byte[] message in link.Outbox.GetConsumingEnumerable())
                {
                    var packet = new byte[message.Length + 4];
                    BitConverter.GetBytes(message.Length).CopyTo(packet, 0);
                    message.CopyTo(packet, 4);
                    stream.Write(packet, 0, packet.Length);
                }
                link.Client.Client.Shutdown(SocketShutdown.Send);
                Thread.Sleep(300); // laisse le temps à l'autre de lire l'adieu
            }
            catch (Exception error) when (error is IOException || error is SocketException || error is ObjectDisposedException || error is InvalidOperationException) { }
            Close(link);
        }

        private void Close(Link link)
        {
            if (Interlocked.Exchange(ref link.IsClosed, 1) == 1) return;
            _links.TryRemove(link.Id, out _);
            link.Outbox.CompleteAdding();
            link.Client.Close();
            _events.Enqueue(() => Disconnected?.Invoke(link.Id));
        }

        private static void TryAdd(Link link, byte[] message)
        {
            try { link.Outbox.Add(message); }
            catch (InvalidOperationException) { } // liaison en train de se fermer
        }

        private static void Run(string name, ThreadStart work) => new Thread(work) { IsBackground = true, Name = "Reseau " + name }.Start();
    }
}
