using System;
using System.IO;

namespace AIIndustry.Core
{
    /// <summary>Un invité : il envoie ses demandes à l'hôte et rejoue le journal qu'il en reçoit.</summary>
    public sealed class GuestClient : IDisposable
    {
        private readonly ITransport _transport;
        private readonly Func<int, SharedGame> _createGame;
        private int _host = -1;

        /// <param name="createGame">Prépare une partie vide à partir de la graine de l'hôte.</param>
        /// <param name="key">Identité secrète de l'invité : un joueur exclu ne revient pas sous un autre nom.</param>
        /// <param name="save">Sa partie solo, qu'il continue chez l'hôte, ou null pour commencer de zéro.</param>
        public GuestClient(ITransport transport, string version, string code, string key, string name, string save, Func<int, SharedGame> createGame)
        {
            _transport = transport;
            _createGame = createGame;
            transport.Connected += peer =>
            {
                _host = peer;
                Send(Protocol.FromGuest.Hello, writer =>
                {
                    writer.Write(version);
                    writer.Write(code);
                    writer.Write(key);
                    writer.Write(name);
                    writer.Write(save ?? "");
                });
            };
            transport.Disconnected += _ => End(Game == null ? FarewellReason.Unreachable : FarewellReason.Closed);
            transport.Received += (_, message) => OnReceived(message);
        }

        /// <summary>Null tant que l'hôte n'a pas ouvert la porte.</summary>
        public SharedGame Game { get; private set; }
        public PlayerId LocalPlayer { get; private set; }

        /// <summary>Le jeu tourne-t-il encore ? Faux après la fin, quelle qu'en soit la raison.</summary>
        public bool HasEnded { get; private set; }

        public event Action Joined;
        public event Action<FarewellReason> Ended;
        public event Action<RejectionReason> Rejected;
        public event Action<PlayerId, PlayerPose> PoseReceived;
        public event Action<PlayerId, string> ChatReceived;

        public void Poll() => _transport.Poll();

        public void Submit(IGameCommand command)
        {
            if (!CommandCodec.CanWrite(command)) Rejected?.Invoke(RejectionReason.NotAllowed);
            else if (!HasEnded && Game != null)
            {
                byte[] data = CommandCodec.Write(command);
                Send(Protocol.FromGuest.Command, writer => writer.Write(data));
            }
        }

        public void SendPose(PlayerPose pose) => Send(Protocol.FromGuest.Pose, pose.Write);

        public void SendChat(string text)
        {
            text = Protocol.Clean(text, Protocol.MaxChat);
            if (text.Length > 0) Send(Protocol.FromGuest.Chat, writer => writer.Write(text));
        }

        public void Dispose()
        {
            HasEnded = true;
            _transport.Dispose();
        }

        private void Send(Protocol.FromGuest kind, Action<BinaryWriter> write)
        {
            if (_host >= 0 && !HasEnded) _transport.Send(_host, Protocol.Message((byte)kind, write));
        }

        private void OnReceived(byte[] message)
        {
            if (HasEnded) return;
            using var reader = new BinaryReader(new MemoryStream(message));
            var kind = (Protocol.FromHost)reader.ReadByte();
            if (Game == null && kind != Protocol.FromHost.Welcome && kind != Protocol.FromHost.Farewell) return;
            switch (kind)
            {
                case Protocol.FromHost.Welcome:
                    LocalPlayer = new PlayerId(reader.ReadUInt64());
                    SharedGame game = _createGame(reader.ReadInt32());
                    if (!game.Apply(reader.ReadBytes(Math.Max(0, Math.Min(reader.ReadInt32(), message.Length)))))
                    {
                        End(FarewellReason.OutOfStep);
                        break;
                    }
                    Game = game;
                    Joined?.Invoke();
                    break;
                case Protocol.FromHost.Farewell: End((FarewellReason)reader.ReadByte()); break;
                case Protocol.FromHost.Entries:
                    if (!Game.Apply(reader.ReadBytes(message.Length))) End(FarewellReason.OutOfStep);
                    break;
                case Protocol.FromHost.Check:
                    if (Game.Fingerprint() != reader.ReadInt64()) End(FarewellReason.OutOfStep);
                    break;
                case Protocol.FromHost.Rejected: Rejected?.Invoke((RejectionReason)reader.ReadInt32()); break;
                case Protocol.FromHost.Pose:
                    var id = new PlayerId(reader.ReadUInt64());
                    PoseReceived?.Invoke(id, PlayerPose.Read(reader));
                    break;
                case Protocol.FromHost.Chat: ChatReceived?.Invoke(new PlayerId(reader.ReadUInt64()), Protocol.Clean(Protocol.ReadText(reader), Protocol.MaxChat)); break;
            }
        }

        private void End(FarewellReason reason)
        {
            if (HasEnded) return;
            HasEnded = true;
            Ended?.Invoke(reason);
        }
    }
}
