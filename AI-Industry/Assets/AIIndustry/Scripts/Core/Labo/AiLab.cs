using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum LabChange
    {
        Started = 0,
        Cancelled,
        Completed,
        Published,
        Withdrawn,
        Paid
    }

    public interface IReadOnlyAiLab
    {
        /// <summary>IA terminées, de la plus récente à la plus ancienne.</summary>
        IReadOnlyList<IReadOnlyAiModel> Models { get; }

        /// <summary>IA en cours d'entraînement, ou null.</summary>
        IReadOnlyAiModel Training { get; }

        /// <summary>De 0 à 1.</summary>
        double TrainingProgress { get; }
        double TrainingSecondsLeft { get; }
        Money IncomePerMinute { get; }

        CommandResult CanTrain(string name, AiKind kind, AiSize size, AiData data);
    }

    /// <summary>
    /// Atelier d'IA d'un joueur. Un entraînement à la fois ; il avance selon la puissance des machines allumées
    /// et attend si elles s'arrêtent. Une seule IA par domaine peut être en ligne : la suivante la remplace.
    /// </summary>
    public sealed class AiLab : IReadOnlyAiLab
    {
        public const int MaxNameLength = 24, MaxModels = 24;
        public const double PaySeconds = 10;

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly Func<double> _compute;
        private readonly Func<int> _memory;
        private readonly List<AiModel> _models = new List<AiModel>();
        private AiModel _training;
        private double _workDone;
        private double _sincePay;

        public AiLab(Wallet wallet, PlayerProgress progress, Func<double> compute, Func<int> memory)
        {
            _wallet = wallet;
            _progress = progress;
            _compute = compute;
            _memory = memory;
        }

        public event Action<LabChange, IReadOnlyAiModel> Changed;

        public IReadOnlyList<IReadOnlyAiModel> Models => _models;
        public IReadOnlyAiModel Training => _training;
        public double TrainingProgress => _training == null ? 0 : Math.Min(1, _workDone / AiCatalog.Work(_training.Size));
        public double TrainingSecondsLeft => _training == null ? 0 : _compute() <= 0 ? double.PositiveInfinity : (AiCatalog.Work(_training.Size) - _workDone) / _compute();
        public Money IncomePerMinute => Money.FromCents(_models.Where(model => model.IsPublished).Sum(model => model.IncomePerMinute.Cents));

        public CommandResult CanTrain(string name, AiKind kind, AiSize size, AiData data)
        {
            if (!Enum.IsDefined(typeof(AiKind), kind) || !Enum.IsDefined(typeof(AiSize), size) || !Enum.IsDefined(typeof(AiData), data)) return Rejected(RejectionReason.UnknownModel);
            if (_training != null) return Rejected(RejectionReason.TrainingInProgress);
            if (!IsValidName(name) || Find(name) != null) return Rejected(RejectionReason.InvalidName);
            if (_compute() <= 0) return Rejected(RejectionReason.NoComputerRunning);
            if (_memory() < AiCatalog.Memory(size)) return Rejected(RejectionReason.NotEnoughAiMemory);
            return AiCatalog.DataPrice(size, data) > _wallet.Balance ? Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        public CommandResult Train(string name, AiKind kind, AiSize size, AiData data)
        {
            CommandResult result = CanTrain(name, kind, size, data);
            if (!result.IsAccepted) return result;
            Money price = AiCatalog.DataPrice(size, data);
            if (price.IsPositive) result = _wallet.Debit(price, TransactionReason.TrainingData);
            if (!result.IsAccepted) return result;
            _training = new AiModel(name.Trim(), kind, size, data);
            _workDone = 0;
            return Done(LabChange.Started, _training);
        }

        /// <summary>Abandonne l'entraînement. Les données achetées sont perdues.</summary>
        public CommandResult Cancel()
        {
            if (_training == null) return Rejected(RejectionReason.NothingToCancel);
            AiModel model = _training;
            _training = null;
            return Done(LabChange.Cancelled, model);
        }

        /// <summary>Met une IA en ligne ou la retire. Son ancienneté est conservée : la republier ne la rajeunit pas.</summary>
        public CommandResult SetPublished(string name, bool published)
        {
            AiModel model = Find(name);
            if (model == null || model.IsPublished == published) return Rejected(RejectionReason.UnknownModel);
            if (published) foreach (AiModel other in _models) if (other.Kind == model.Kind) other.IsPublished = false;
            model.IsPublished = published;
            return Done(published ? LabChange.Published : LabChange.Withdrawn, model);
        }

        internal void Advance(double seconds)
        {
            if (_training != null)
            {
                _workDone += _compute() * seconds;
                if (_workDone >= AiCatalog.Work(_training.Size)) Complete();
            }

            _sincePay += seconds;
            double due = 0;
            while (_sincePay >= PaySeconds)
            {
                _sincePay -= PaySeconds;
                due += PaySeconds;
            }
            if (due > 0) Pay(due);
        }

        private void Complete()
        {
            AiModel model = _training;
            _training = null;
            _models.Insert(0, model);
            for (int i = _models.Count - 1; i >= 0 && _models.Count > MaxModels; i--) if (!_models[i].IsPublished) _models.RemoveAt(i);
            Done(LabChange.Completed, model);
            _progress.Add(AiCatalog.Experience(model.Size));
        }

        private void Pay(double seconds)
        {
            Money total = Money.Zero;
            foreach (AiModel model in _models)
            {
                if (!model.IsPublished) continue;
                Money income = Money.FromCents((long)Math.Round(model.IncomePerMinute.Cents * seconds / 60));
                model.Age += seconds;
                model.Earned += income;
                total += income;
            }
            if (!total.IsPositive || !_wallet.Credit(total, TransactionReason.AiRevenue).IsAccepted) return;
            _progress.Add(Math.Max(1, total.Cents / 100));
            Done(LabChange.Paid, null);
        }

        internal LabSave CreateSave()
        {
            var save = new LabSave { isTraining = _training != null, workDone = _workDone };
            if (_training != null) save.training = Save(_training);
            foreach (AiModel model in _models) save.models.Add(Save(model));
            return save;
        }

        internal void Restore(LabSave save)
        {
            if (save == null) return;
            foreach (ModelSave entry in save.models ?? new List<ModelSave>())
            {
                AiModel model = Read(entry);
                if (model == null || Find(model.Name) != null || _models.Count >= MaxModels) continue;
                model.IsPublished = entry.published && !_models.Exists(other => other.Kind == model.Kind && other.IsPublished);
                _models.Add(model);
            }
            _training = save.isTraining ? Read(save.training) : null;
            _workDone = double.IsNaN(save.workDone) ? 0 : Math.Max(0, save.workDone);
        }

        private static ModelSave Save(AiModel model) => new ModelSave
        {
            name = model.Name, kind = (int)model.Kind, size = (int)model.Size, data = (int)model.Data,
            quality = model.Quality, published = model.IsPublished, age = model.Age, earnedCents = model.Earned.Cents
        };

        /// <summary>La qualité est recalculée : elle ne se gagne pas en modifiant le fichier.</summary>
        private static AiModel Read(ModelSave entry)
        {
            if (entry == null || !IsValidName(entry.name) || !Enum.IsDefined(typeof(AiKind), entry.kind)
                || !Enum.IsDefined(typeof(AiSize), entry.size) || !Enum.IsDefined(typeof(AiData), entry.data)) return null;
            return new AiModel(entry.name.Trim(), (AiKind)entry.kind, (AiSize)entry.size, (AiData)entry.data)
            {
                Age = entry.age >= 0 ? entry.age : 0,
                Earned = Money.FromCents(Math.Max(0, entry.earnedCents))
            };
        }

        /// <summary>Lettres, chiffres, espaces et - . _ : un nom ne peut pas contenir de mise en forme.</summary>
        public static bool IsValidName(string name)
        {
            string text = name?.Trim();
            return !string.IsNullOrEmpty(text) && text.Length <= MaxNameLength && text.All(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '.' || c == '_');
        }

        private AiModel Find(string name) => _models.Find(model => string.Equals(model.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));

        private CommandResult Done(LabChange change, IReadOnlyAiModel model)
        {
            Changed?.Invoke(change, model);
            return CommandResult.Accepted;
        }

        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
    }
}
