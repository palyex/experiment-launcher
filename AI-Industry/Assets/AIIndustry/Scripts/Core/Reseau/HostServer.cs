using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Où l'hôte garde la progression de ses invités. La clé vient de l'invité : ne jamais s'en servir comme nom de fichier.</summary>
    public interface IGuestStore
    {
        string Load(string key);
        void Save(string key, PlayerSave save);
    }

    /// <summary>
    /// L'autorité d'une partie à plusieurs. Les invités n'envoient que des demandes ; il les vérifie avec les règles du jeu,
    /// puis publie dans le journal celles qu'il accepte.
    /// </summary>
    public sealed class HostServer : IDisposable
    {
        public static readonly PlayerId HostId = new PlayerId(0);
        private const double CommandsPerSecond = 40, CommandBurst = 120, ChatsPerSecond = 0.7, ChatBurst = 4, PosesPerSecond = 40, HelloSeconds = 10;
        private const int CheckEveryTicks = 5 * SharedGame.TicksPerSecond, MaxTicksPerFrame = SharedGame.TicksPerSecond;

        private sealed class Guest
        {
            public PlayerId Id;
            public string Key;
            public bool IsIn;
            public double Waited, Commands = CommandBurst, Chats = ChatBurst, Poses = PosesPerSecond;
        }

        private readonly ITransport _transport;
        private readonly IGuestStore _store;
        private readonly string _version;
        private readonly Dictionary<int, Guest> _guests = new Dictionary<int, Guest>();
        private readonly HashSet<string> _banned = new HashSet<string>();
        private readonly MemoryStream _journal = new MemoryStream();
        private readonly MemoryStream _news = new MemoryStream();
        private readonly Queue<(PlayerId Sender, IGameCommand Command)> _waiting = new Queue<(PlayerId, IGameCommand)>();
        private int _journalTicks;
        private double _time;
        private ulong _nextId = 1;
        private bool _isApplying;

        private const double MaxCodeTries = 10; // puis un essai par seconde : 28 millions de codes à deviner
        private double _codeTries = MaxCodeTries;

        /// <param name="save">Progression de l'hôte.</param>
        public HostServer(ITransport transport, SharedGame game, string version, string code, string hostName, string save, IGuestStore store)
        {
            _transport = transport;
            _store = store;
            _version = version;
            Game = game;
            Code = code;
            Publish(SharedGame.JoinEntry(HostId, NameFor(hostName), save));
            transport.Connected += peer => _guests[peer] = new Guest();
            transport.Disconnected += Remove;
            transport.Received += OnReceived;
        }

        public SharedGame Game { get; }

        /// <summary>Code que les amis doivent taper.</summary>
        public string Code { get; }

        /// <summary>Demande de l'hôte lui-même refusée.</summary>
        public event Action<RejectionReason> Rejected;
        public event Action<PlayerId, PlayerPose> PoseReceived;
        public event Action<PlayerId, string> ChatReceived;

        /// <summary>Demande de l'hôte : il passe par les mêmes vérifications que ses invités.</summary>
        public void Submit(IGameCommand command) => Submit(HostId, command);

        public void Advance(double seconds)
        {
            _transport.Poll();
            _codeTries = Math.Min(MaxCodeTries, _codeTries + seconds);
            foreach (KeyValuePair<int, Guest> entry in _guests.ToArray())
            {
                Guest guest = entry.Value;
                guest.Commands = Math.Min(CommandBurst, guest.Commands + seconds * CommandsPerSecond);
                guest.Chats = Math.Min(ChatBurst, guest.Chats + seconds * ChatsPerSecond);
                guest.Poses = Math.Min(PosesPerSecond, guest.Poses + seconds * PosesPerSecond);
                guest.Waited += seconds;
                if (!guest.IsIn && guest.Waited > HelloSeconds) _transport.Disconnect(entry.Key);
            }

            _time += seconds;
            int due = Math.Min(MaxTicksPerFrame, (int)(_time * SharedGame.TicksPerSecond));
            _time = due == MaxTicksPerFrame ? 0 : _time - due / (double)SharedGame.TicksPerSecond;
            for (int i = 0; i < due; i++)
            {
                _isApplying = true;
                Game.Tick();
                _isApplying = false;
                AddTick();
                RunWaiting();
                if (Game.Ticks % CheckEveryTicks == 0)
                {
                    Flush();
                    Broadcast(Protocol.Message((byte)Protocol.FromHost.Check, writer => writer.Write(Game.Fingerprint())));
                }
            }
            Flush();
        }

        public void SendPose(PlayerPose pose) => Broadcast(PoseMessage(HostId, pose));

        public void SendChat(string text)
        {
            text = Protocol.Clean(text, Protocol.MaxChat);
            if (text.Length > 0) Relay(HostId, text);
        }

        /// <summary>Exclut un joueur jusqu'à la fermeture de la partie.</summary>
        public void Kick(PlayerId id)
        {
            foreach (KeyValuePair<int, Guest> entry in _guests.Where(entry => entry.Value.IsIn && entry.Value.Id == id).ToArray())
            {
                _banned.Add(entry.Value.Key);
                SayFarewell(entry.Key, FarewellReason.Kicked);
            }
        }

        /// <summary>Enregistre la progression des invités présents.</summary>
        public void SaveGuests()
        {
            foreach (Guest guest in _guests.Values) Save(guest);
        }

        public void Dispose()
        {
            SaveGuests();
            foreach (int peer in _guests.Keys.ToArray()) SayFarewell(peer, FarewellReason.Closed);
            _transport.Dispose();
        }

        // ---------- Messages reçus ----------

        private void OnReceived(int peer, byte[] message)
        {
            if (!_guests.TryGetValue(peer, out Guest guest)) return;
            try
            {
                if (message.Length > Protocol.MaxGuestMessage) throw new InvalidDataException("Message trop long.");
                using var reader = new BinaryReader(new MemoryStream(message));
                var kind = (Protocol.FromGuest)reader.ReadByte();
                if (!guest.IsIn)
                {
                    if (kind != Protocol.FromGuest.Hello) throw new InvalidDataException("Un invité doit d'abord se présenter.");
                    Welcome(peer, guest, reader);
                    return;
                }
                switch (kind)
                {
                    case Protocol.FromGuest.Command:
                        IGameCommand command = CommandCodec.Read(reader.ReadBytes(message.Length));
                        if (guest.Commands < 1) return; // trop de demandes à la suite : ignorées
                        guest.Commands--;
                        Submit(guest.Id, command);
                        break;
                    case Protocol.FromGuest.Pose:
                        PlayerPose pose = PlayerPose.Read(reader);
                        if (guest.Poses < 1) return;
                        guest.Poses--;
                        PoseReceived?.Invoke(guest.Id, pose);
                        Broadcast(PoseMessage(guest.Id, pose), peer);
                        break;
                    case Protocol.FromGuest.Chat:
                        string text = Protocol.Clean(Protocol.ReadText(reader, Protocol.MaxChat * 2), Protocol.MaxChat);
                        if (text.Length == 0 || guest.Chats < 1) return;
                        guest.Chats--;
                        Relay(guest.Id, text);
                        break;
                    default: throw new InvalidDataException("Message inconnu.");
                }
            }
            catch (Exception error) when (error is IOException || error is FormatException || error is ArgumentException || error is InvalidDataException)
            {
                _transport.Disconnect(peer);
                Remove(peer);
            }
        }

        private void Welcome(int peer, Guest guest, BinaryReader reader)
        {
            string version = Protocol.ReadText(reader, 32), code = Protocol.ReadText(reader, 16), key = Protocol.ReadText(reader, Protocol.MaxKey);
            string name = NameFor(Protocol.ReadText(reader, 200));
            bool isRightCode = string.Equals(code.Trim(), Code, StringComparison.OrdinalIgnoreCase);
            if (!isRightCode) _codeTries--;
            if (_codeTries < 0) // quelqu'un essaie des codes au hasard : la porte reste fermée un moment
            {
                _codeTries = 0;
                _transport.Disconnect(peer);
                Remove(peer);
                return;
            }
            FarewellReason? refusal = version != _version ? FarewellReason.OtherVersion
                : !isRightCode ? FarewellReason.WrongCode
                : key.Length < 16 || _banned.Contains(key) || _guests.Values.Any(other => other.IsIn && other.Key == key) ? FarewellReason.Kicked
                : Game.Players.Count >= SharedGame.MaxPlayers ? FarewellReason.Full : (FarewellReason?)null;
            if (refusal.HasValue)
            {
                SayFarewell(peer, refusal.Value);
                return;
            }
            Flush(); // les autres d'abord : l'arrivant reçoit déjà tout le journal
            guest.Id = new PlayerId(_nextId++);
            guest.Key = key;
            Publish(SharedGame.JoinEntry(guest.Id, name, _store.Load(key)));
            Flush();
            guest.IsIn = true;
            WriteTicks();
            _transport.Send(peer, Protocol.Message((byte)Protocol.FromHost.Welcome, writer =>
            {
                writer.Write(guest.Id.Value);
                writer.Write(Game.Seed);
                writer.Write((int)_journal.Length);
                writer.Write(_journal.GetBuffer(), 0, (int)_journal.Length);
            }));
        }

        private string NameFor(string wanted)
        {
            string name = Protocol.Clean(wanted, Protocol.MaxName);
            if (name.Length == 0) name = "Joueur";
            string unique = name;
            for (int i = 2; Game.Players.Any(id => Game.NameOf(id) == unique); i++) unique = $"{name} {i}";
            return unique;
        }

        private void Remove(int peer)
        {
            if (!_guests.TryGetValue(peer, out Guest guest)) return;
            Save(guest);
            _guests.Remove(peer);
            if (guest.IsIn) Publish(SharedGame.LeaveEntry(guest.Id));
        }

        private void Save(Guest guest)
        {
            if (guest.IsIn && Game.Has(guest.Id)) _store.Save(guest.Key, Game.Session.CreateSave(guest.Id));
        }

        private void SayFarewell(int peer, FarewellReason reason)
        {
            _transport.Send(peer, Protocol.Message((byte)Protocol.FromHost.Farewell, writer => writer.Write((byte)reason)));
            _transport.Disconnect(peer);
            Remove(peer);
        }

        // ---------- Demandes ----------

        /// <summary>Une demande née pendant une autre attend son tour : le journal garde le vrai ordre.</summary>
        private void Submit(PlayerId sender, IGameCommand command)
        {
            _waiting.Enqueue((sender, command));
            if (!_isApplying) RunWaiting();
        }

        private void RunWaiting()
        {
            while (_waiting.Count > 0)
            {
                (PlayerId sender, IGameCommand command) = _waiting.Dequeue();
                CommandResult result;
                if (!CommandCodec.CanWrite(command)) result = CommandResult.Rejected(RejectionReason.NotAllowed);
                else
                {
                    _isApplying = true;
                    try { result = Game.Session.Execute(sender, command); }
                    finally { _isApplying = false; }
                    if (result.IsAccepted) Record(SharedGame.CommandEntry(sender, CommandCodec.Write(command)));
                }
                if (result.IsAccepted) continue;
                if (sender == HostId) Rejected?.Invoke(result.Reason);
                else
                    foreach (KeyValuePair<int, Guest> entry in _guests)
                        if (entry.Value.IsIn && entry.Value.Id == sender)
                            _transport.Send(entry.Key, Protocol.Message((byte)Protocol.FromHost.Rejected, writer => writer.Write((int)result.Reason)));
            }
        }

        // ---------- Journal ----------

        /// <summary>Applique un événement chez l'hôte et le publie.</summary>
        private void Publish(byte[] entry)
        {
            _isApplying = true;
            try { Game.Apply(entry); }
            finally { _isApplying = false; }
            Record(entry);
            RunWaiting();
        }

        private void Record(byte[] entry)
        {
            WriteTicks();
            _journal.Write(entry, 0, entry.Length);
            _news.Write(entry, 0, entry.Length);
        }

        private int _newTicks;

        private void AddTick()
        {
            _journalTicks++;
            _newTicks++;
        }

        // Les pas de temps qui se suivent ne font qu'une ligne : une heure de jeu sans action tient en 5 octets.
        private void WriteTicks()
        {
            Write(_journal, ref _journalTicks);
            Write(_news, ref _newTicks);
        }

        private static void Write(Stream stream, ref int ticks)
        {
            if (ticks == 0) return;
            byte[] entry = SharedGame.TicksEntry(ticks);
            stream.Write(entry, 0, entry.Length);
            ticks = 0;
        }

        private void Flush()
        {
            Write(_news, ref _newTicks);
            if (_news.Length == 0) return;
            byte[] news = _news.ToArray();
            _news.SetLength(0);
            Broadcast(Protocol.Message((byte)Protocol.FromHost.Entries, writer => writer.Write(news)));
        }

        private static byte[] PoseMessage(PlayerId id, PlayerPose pose) => Protocol.Message((byte)Protocol.FromHost.Pose, writer =>
        {
            writer.Write(id.Value);
            pose.Write(writer);
        });

        private void Relay(PlayerId from, string text)
        {
            ChatReceived?.Invoke(from, text);
            Broadcast(Protocol.Message((byte)Protocol.FromHost.Chat, writer =>
            {
                writer.Write(from.Value);
                writer.Write(text);
            }));
        }

        private void Broadcast(byte[] message, int except = -1)
        {
            foreach (KeyValuePair<int, Guest> entry in _guests)
                if (entry.Value.IsIn && entry.Key != except) _transport.Send(entry.Key, message);
        }
    }
}
