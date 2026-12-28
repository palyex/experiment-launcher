using System;
using System.Collections.Generic;
using System.IO;

namespace AIIndustry.Core
{
    /// <summary>
    /// Partie jouée à plusieurs. L'hôte écrit un journal : le temps qui passe, les arrivées, les départs et les demandes
    /// acceptées. Chaque ordinateur le rejoue dans sa propre session et obtient exactement la même partie.
    /// </summary>
    public sealed class SharedGame
    {
        public const int MaxPlayers = 6, TicksPerSecond = 20;
        private const long MaxMoneyCents = 1000000000000000; // au-delà, une addition pourrait déborder
        private const double TickSeconds = 1.0 / TicksPerSecond;

        private enum EntryKind : byte { Ticks, Command, Join, Leave }

        private readonly Money _startingMoney;
        private readonly IReadOnlyList<PremisesSite> _sites;
        private readonly Func<string, PlayerSave> _readSave;
        private readonly List<PlayerId> _players = new List<PlayerId>();
        private readonly Dictionary<PlayerId, string> _names = new Dictionary<PlayerId, string>();
        private readonly Dictionary<PlayerId, int> _plots = new Dictionary<PlayerId, int>();

        /// <param name="seed">Graine de la météo, choisie par l'hôte.</param>
        /// <param name="readSave">Relit une progression enregistrée.</param>
        public SharedGame(int seed, Money startingMoney, IReadOnlyList<PremisesSite> sites, Func<string, PlayerSave> readSave)
        {
            Seed = seed;
            _startingMoney = startingMoney;
            _sites = sites;
            _readSave = readSave;
            Session = new GameSession(false, seed);
        }

        /// <summary>Quelqu'un arrive ou part.</summary>
        public event Action PlayersChanged;

        public int Seed { get; }
        public GameSession Session { get; }
        public long Ticks { get; private set; }

        /// <summary>Joueurs présents, l'hôte en premier.</summary>
        public IReadOnlyList<PlayerId> Players => _players;

        public string NameOf(PlayerId id) => _names.TryGetValue(id, out string name) ? name : "";
        public bool Has(PlayerId id) => _names.ContainsKey(id);

        /// <summary>Terrain du joueur dans la rue, de 0 à MaxPlayers - 1. Le même sur tous les ordinateurs, tant qu'il est là.</summary>
        public int PlotOf(PlayerId id) => _plots.TryGetValue(id, out int plot) ? plot : 0;

        public static byte[] TicksEntry(int count) => Entry(EntryKind.Ticks, writer => writer.Write(count));
        public static byte[] LeaveEntry(PlayerId id) => Entry(EntryKind.Leave, writer => writer.Write(id.Value));

        public static byte[] CommandEntry(PlayerId sender, byte[] command) => Entry(EntryKind.Command, writer =>
        {
            writer.Write(sender.Value);
            writer.Write((ushort)command.Length);
            writer.Write(command);
        });

        /// <param name="save">Progression à reprendre, ou null pour commencer de zéro.</param>
        public static byte[] JoinEntry(PlayerId id, string name, string save) => Entry(EntryKind.Join, writer =>
        {
            writer.Write(id.Value);
            writer.Write(name);
            writer.Write(save ?? "");
        });

        /// <summary>
        /// Essaie une progression reçue d'un autre ordinateur dans une partie à part. Ce qu'elle contient d'absurde est ignoré
        /// à la lecture ; si elle fait échouer le jeu, elle est refusée au lieu d'atteindre la vraie partie.
        /// </summary>
        public bool CanRead(string save)
        {
            if (save.Length == 0) return true;
            try
            {
                if (!(Read(save) is PlayerSave progress) || progress.version < 1 || progress.version > PlayerSave.CurrentVersion || progress.moneyCents > MaxMoneyCents) return false;
                var trial = new SharedGame(Seed, _startingMoney, _sites, _readSave);
                trial.Join(new PlayerId(0), "", save);
                trial.Tick();
                return true;
            }
            catch (Exception)
            {
                return false; // peu importe comment elle échoue : elle vient d'un inconnu
            }
        }

        /// <summary>Fait avancer la partie d'un ou plusieurs éléments du journal.</summary>
        /// <returns>Faux si une demande acceptée par l'hôte est refusée ici : les deux parties ont divergé.</returns>
        public bool Apply(byte[] entries)
        {
            bool agrees = true;
            using var reader = new BinaryReader(new MemoryStream(entries));
            while (reader.BaseStream.Position < entries.Length)
            {
                switch ((EntryKind)reader.ReadByte())
                {
                    case EntryKind.Ticks:
                        for (int left = reader.ReadInt32(); left > 0; left--) Tick();
                        break;
                    case EntryKind.Command:
                        var sender = new PlayerId(reader.ReadUInt64());
                        agrees &= Session.Execute(sender, CommandCodec.Read(reader.ReadBytes(reader.ReadUInt16()))).IsAccepted;
                        break;
                    case EntryKind.Join: Join(new PlayerId(reader.ReadUInt64()), Protocol.ReadText(reader), Protocol.ReadText(reader)); break;
                    case EntryKind.Leave: Leave(new PlayerId(reader.ReadUInt64())); break;
                    default: throw new InvalidDataException("Journal illisible.");
                }
            }
            return agrees;
        }

        public void Tick()
        {
            Ticks++;
            Session.Advance(TickSeconds);
        }

        /// <summary>Empreinte de la partie, pour vérifier que deux ordinateurs ont la même.</summary>
        public long Fingerprint()
        {
            long hash = Ticks;
            void Mix(long value) => hash = unchecked((hash ^ value) * 1099511628211L);
            foreach (PlayerProfile player in Session.Players)
            {
                Mix((long)player.Id.Value);
                Mix(player.Wallet.Balance.Cents);
                Mix(player.Progress.Experience);
                Mix(player.Hardware.Items.Count);
                Mix(player.Clients.Delivered);
                Mix(BitConverter.DoubleToInt64Bits(player.Bonus.SecondsToCrate));
                Mix(BitConverter.DoubleToInt64Bits(player.Energy.RoomTemperature));
                Mix(BitConverter.DoubleToInt64Bits(player.Lab.TrainingProgress));
            }
            return hash;
        }

        private PlayerSave Read(string save) => SafeJson.IsSafe(save) ? _readSave(save) : throw new InvalidDataException("Partie illisible.");

        private void Join(PlayerId id, string name, string save)
        {
            PlayerSave progress = save.Length > 0 ? Read(save) : null;
            if (_players.Count == 0) Session.RestoreWorld(progress); // l'heure et la météo sont celles de l'hôte
            Session.AddPlayer(id, _startingMoney, _sites, progress);
            _players.Add(id);
            _names[id] = name;
            int plot = 0;
            while (_plots.ContainsValue(plot)) plot++;
            _plots[id] = plot;
            PlayersChanged?.Invoke();
        }

        private void Leave(PlayerId id)
        {
            Session.RemovePlayer(id);
            _players.Remove(id);
            _names.Remove(id);
            _plots.Remove(id);
            PlayersChanged?.Invoke();
        }

        private static byte[] Entry(EntryKind kind, Action<BinaryWriter> write)
        {
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)kind);
                write(writer);
            }
            return stream.ToArray();
        }
    }
}
