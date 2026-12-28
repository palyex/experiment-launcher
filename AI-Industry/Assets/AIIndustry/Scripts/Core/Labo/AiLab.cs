using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum LabChange
    {
        /// <summary>L'IA vient d'être créée ; elle ne sait encore rien.</summary>
        Created = 0,
        Renamed,
        Started,
        Cancelled,
        /// <summary>Entraînement fini : la version attend son test.</summary>
        Trained,
        /// <summary>Test réussi : la nouvelle version est en service.</summary>
        Validated,
        /// <summary>Son apparence ou son caractère a changé.</summary>
        Dressed
    }

    public interface IReadOnlyAiLab
    {
        /// <summary>L'IA du joueur, ou null tant qu'il ne l'a pas créée. Il n'en a qu'une et l'améliore de version en version.</summary>
        IReadOnlyAiModel Model { get; }

        /// <summary>Version en préparation, ou 0 si l'IA a atteint la dernière.</summary>
        int NextVersion { get; }
        bool IsTraining { get; }

        /// <summary>Vrai quand la version est entraînée et attend son test.</summary>
        bool IsReadyToTest { get; }

        /// <summary>Vrai si les ordinateurs allumés travaillent pour l'IA.</summary>
        bool IsWorking { get; }

        /// <summary>Données de l'entraînement en cours.</summary>
        AiData Data { get; }

        /// <summary>De 0 à 1.</summary>
        double TrainingProgress { get; }
        double TrainingSecondsLeft { get; }

        /// <summary>Ce que l'IA rapporte en ce moment.</summary>
        Money IncomePerMinute { get; }

        /// <summary>Ce qu'elle rapporterait pendant un entraînement, avec les ordinateurs allumés.</summary>
        Money TrainingIncomePerMinute { get; }

        CommandResult CanTrain(AiData data);
    }

    /// <summary>
    /// Atelier d'IA d'un joueur : une seule IA, améliorée de version en version. Chaque version s'entraîne plus
    /// longtemps et demande plus de mémoire. L'entraînement avance selon la puissance des machines allumées et
    /// attend si elles s'arrêtent. L'argent rentre chaque seconde : plein tarif pendant l'entraînement, moitié
    /// moins quand l'IA sert seulement ses utilisateurs.
    /// </summary>
    public sealed class AiLab : IReadOnlyAiLab
    {
        public const int MaxNameLength = 24;
        public const double PaySeconds = 1;

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly Func<double> _compute;
        private readonly Func<int> _memory;
        private readonly Func<double> _share;
        private readonly Func<double> _incomeFactor;
        private AiModel _model;
        private double _workDone;
        private double _dueCents;
        private double _dueExperience;
        private double _sincePay;

        /// <param name="share">Part de la puissance laissée à l'entraînement : un contrat en prend une partie.</param>
        public AiLab(Wallet wallet, PlayerProgress progress, Func<double> compute, Func<int> memory, Func<double> share, Func<double> incomeFactor = null)
        {
            _incomeFactor = incomeFactor ?? (() => 1);
            _wallet = wallet;
            _progress = progress;
            _compute = compute;
            _memory = memory;
            _share = share;
        }

        public event Action<LabChange, IReadOnlyAiModel> Changed;

        public IReadOnlyAiModel Model => _model;
        public int NextVersion => _model == null ? 1 : _model.Version >= AiCatalog.MaxVersion ? 0 : _model.Version + 1;
        public bool IsTraining { get; private set; }
        public bool IsReadyToTest { get; private set; }
        public bool IsWorking => IsTraining || _model != null && _model.Version > 0;
        public AiData Data { get; private set; }
        public double TrainingProgress => IsReadyToTest ? 1 : IsTraining ? Math.Min(1, _workDone / AiCatalog.Work(NextVersion)) : 0;
        public double TrainingSecondsLeft => !IsTraining ? 0 : Speed <= 0 ? double.PositiveInfinity : (AiCatalog.Work(NextVersion) - _workDone) / Speed;
        public Money IncomePerMinute => Money.FromCents((long)ExactIncome);
        public Money TrainingIncomePerMinute => Money.FromCents((long)FullIncome);

        /// <summary>Une machine dont la mémoire ne suffit plus (carte retirée en cours de route) met l'entraînement en pause.</summary>
        private double Speed => _memory() < AiCatalog.Memory(NextVersion) ? 0 : _compute() * _share() * AiCatalog.Speed(Data);
        private double FullIncome => AiCatalog.TrainingIncome(_compute(), AiCatalog.Quality(_model?.Version ?? 1)) * _incomeFactor();
        private double ExactIncome => !IsWorking ? 0 : IsTraining && Speed > 0 ? FullIncome : _model.Version > 0 ? FullIncome * AiCatalog.ServingShare : 0;

        public CommandResult Create(string name, AiKind kind)
        {
            if (_model != null) return Rejected(RejectionReason.AlreadyOwned);
            if (!Enum.IsDefined(typeof(AiKind), kind)) return Rejected(RejectionReason.UnknownModel);
            if (!IsValidName(name)) return Rejected(RejectionReason.InvalidName);
            _model = new AiModel(name.Trim(), kind);
            return Done(LabChange.Created);
        }

        public CommandResult Dress(AiLook look)
        {
            if (_model == null || !look.IsValid) return CommandResult.Rejected(RejectionReason.UnknownModel);
            _model.Look = look;
            return Done(LabChange.Dressed);
        }

        public CommandResult Rename(string name)
        {
            if (_model == null) return Rejected(RejectionReason.UnknownModel);
            if (!IsValidName(name)) return Rejected(RejectionReason.InvalidName);
            _model.Name = name.Trim();
            return Done(LabChange.Renamed);
        }

        public CommandResult CanTrain(AiData data)
        {
            if (_model == null || NextVersion == 0 || !Enum.IsDefined(typeof(AiData), data)) return Rejected(RejectionReason.UnknownModel);
            if (IsTraining || IsReadyToTest) return Rejected(RejectionReason.TrainingInProgress);
            if (_compute() <= 0) return Rejected(RejectionReason.NoComputerRunning);
            if (_memory() < AiCatalog.Memory(NextVersion)) return Rejected(RejectionReason.NotEnoughAiMemory);
            return _progress.Local(AiCatalog.DataPrice(NextVersion, data)) > _wallet.Balance ? Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Lance l'entraînement de la version suivante.</summary>
        public CommandResult Train(AiData data)
        {
            CommandResult result = CanTrain(data);
            if (!result.IsAccepted) return result;
            Money price = _progress.Local(AiCatalog.DataPrice(NextVersion, data));
            if (price.IsPositive) result = _wallet.Debit(price, TransactionReason.TrainingData);
            if (!result.IsAccepted) return result;
            Data = data;
            IsTraining = true;
            _workDone = 0;
            return Done(LabChange.Started);
        }

        /// <summary>Abandonne l'entraînement : les données achetées sont perdues, la version en service est gardée.</summary>
        public CommandResult Cancel()
        {
            if (!IsTraining) return Rejected(RejectionReason.NothingToCancel);
            IsTraining = false;
            _workDone = 0;
            return Done(LabChange.Cancelled);
        }

        /// <summary>Fait passer le test à la version entraînée : elle entre en service.</summary>
        public CommandResult Test()
        {
            if (!IsReadyToTest) return Rejected(RejectionReason.NothingToTest);
            IsReadyToTest = false;
            _workDone = 0;
            _model.Version++;
            Done(LabChange.Validated);
            _progress.Add(AiCatalog.Experience(_model.Version));
            return CommandResult.Accepted;
        }

        internal void Advance(double seconds)
        {
            double cents = ExactIncome * seconds / 60;
            if (_model != null) _model.EarnedCents += cents;
            _dueCents += cents;
            if (IsTraining)
            {
                _workDone += Speed * seconds;
                if (_workDone >= AiCatalog.Work(NextVersion))
                {
                    IsTraining = false;
                    IsReadyToTest = true;
                    Done(LabChange.Trained);
                }
            }

            _sincePay += seconds;
            if (_sincePay < PaySeconds) return;
            _sincePay %= PaySeconds;
            Pay();
        }

        /// <summary>Verse les centimes entiers ; le reste attend la seconde suivante.</summary>
        private void Pay()
        {
            Money total = Money.FromCents((long)Math.Floor(_dueCents + 1e-6));
            if (!total.IsPositive || !_wallet.Credit(total, TransactionReason.AiRevenue).IsAccepted) return;
            _dueCents -= total.Cents;
            _dueExperience += total.Cents / 100.0 / _incomeFactor(); // sinon les niveaux défileraient avec les prix
            long experience = (long)_dueExperience;
            if (experience <= 0) return;
            _dueExperience -= experience;
            _progress.Add(experience);
        }

        internal void Reset()
        {
            _model = null;
            IsTraining = IsReadyToTest = false;
            _workDone = _dueCents = _dueExperience = 0;
        }

        internal LabSave CreateSave() => new LabSave
        {
            hasModel = _model != null,
            model = _model == null ? new ModelSave() : new ModelSave { name = _model.Name, kind = (int)_model.Kind, version = _model.Version, earnedCents = _model.Earned.Cents, look = new[] { (int)_model.Look.Shape, (int)_model.Look.Eyes, (int)_model.Look.Tint, (int)_model.Look.Aura, (int)_model.Look.Mood } },
            isTraining = IsTraining, isReady = IsReadyToTest, data = (int)Data, workDone = _workDone
        };

        internal void Restore(LabSave save)
        {
            if (save == null) return;
            _model = save.hasModel ? Read(save.model) : ReadOldModels(save);
            if (_model == null || !save.hasModel || NextVersion == 0) return;
            Data = Enum.IsDefined(typeof(AiData), save.data) ? (AiData)save.data : AiData.Public;
            IsReadyToTest = save.isReady;
            IsTraining = save.isTraining && !save.isReady;
            _workDone = double.IsNaN(save.workDone) ? 0 : Math.Max(0, save.workDone);
        }

        private static AiLook ReadLook(int[] look)
        {
            if (look == null || look.Length != 5) return default;
            var read = new AiLook((AiShape)look[0], (AiEyes)look[1], (AiTint)look[2], (AiAura)look[3], (AiMood)look[4]);
            return read.IsValid ? read : default;
        }

        private static AiModel Read(ModelSave entry)
        {
            if (entry == null || !IsValidName(entry.name) || !Enum.IsDefined(typeof(AiKind), entry.kind)) return null;
            return new AiModel(entry.name.Trim(), (AiKind)entry.kind)
            {
                EarnedCents = Math.Max(0, entry.earnedCents),
                Version = Math.Max(0, Math.Min(AiCatalog.MaxVersion, entry.version)),
                Look = ReadLook(entry.look)
            };
        }

        /// <summary>Avant la 0.5.0 on avait plusieurs IA : la plus grande devient l'unique, avec les gains de toutes.</summary>
        private static AiModel ReadOldModels(LabSave save)
        {
            int[] versions = { 2, 5, 9, 11 }; // petite, moyenne, grande, géante
            ModelSave best = null;
            long earned = 0;
            foreach (ModelSave entry in save.models ?? new List<ModelSave>())
            {
                if (Read(entry) == null || entry.size < 0 || entry.size >= versions.Length) continue;
                earned += Math.Max(0, entry.earnedCents);
                if (best == null || entry.size > best.size) best = entry;
            }
            if (best == null) return null;
            return new AiModel(best.name.Trim(), (AiKind)best.kind) { EarnedCents = earned, Version = versions[best.size] };
        }

        /// <summary>Lettres, chiffres, espaces et - . _ : un nom ne peut pas contenir de mise en forme.</summary>
        public static bool IsValidName(string name)
        {
            string text = name?.Trim();
            return !string.IsNullOrEmpty(text) && text.Length <= MaxNameLength && text.All(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '.' || c == '_');
        }

        private CommandResult Done(LabChange change)
        {
            Changed?.Invoke(change, _model);
            return CommandResult.Accepted;
        }

        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
    }
}
