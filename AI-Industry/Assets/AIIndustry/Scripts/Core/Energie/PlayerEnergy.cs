using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum EnergyChange
    {
        /// <summary>Trop d'appareils allumés : le disjoncteur va sauter.</summary>
        Overloaded = 0,
        Tripped,
        /// <summary>Le PC est trop chaud et ralentit.</summary>
        Slowed,
        /// <summary>Le PC est revenu à une température normale.</summary>
        Recovered,
        /// <summary>Le PC s'est arrêté tout seul pour se protéger.</summary>
        Overheated,
        Billed,
        /// <summary>La facture n'a pas pu être payée en entier : le reste s'ajoute à la suivante.</summary>
        Unpaid,
        /// <summary>L'électricien a installé plus de puissance.</summary>
        Upgraded,
        Installed,
        /// <summary>L'électricien est en route.</summary>
        ElectricianCalled,
        /// <summary>L'électricien a ajouté une prise.</summary>
        SocketAdded
    }

    public interface IReadOnlyPlayerEnergy
    {
        /// <summary>Faux quand le disjoncteur est baissé.</summary>
        bool HasPower { get; }
        int Plan { get; }

        /// <summary>Watts disponibles.</summary>
        int Capacity { get; }

        /// <summary>Watts consommés en ce moment par tout le local.</summary>
        int WattsUsed { get; }

        /// <summary>Watts consommés en ce moment par tous les PC montés.</summary>
        int ComputerWatts { get; }

        /// <summary>Watts que ce PC consomme en ce moment.</summary>
        int WattsOf(IReadOnlyComputer computer);

        /// <summary>Watts que demanderaient les appareils allumés pendant un entraînement.</summary>
        int WattsWhileTraining { get; }
        bool IsOverloaded { get; }

        double RoomTemperature { get; }

        /// <summary>Température du PC le plus chaud, ou celle du local s'il n'y en a pas.</summary>
        double ComputerTemperature { get; }

        /// <summary>Vitesse du PC allumé le plus ralenti par la chaleur : 1 si tout va bien.</summary>
        double ComputerSpeed { get; }

        Money CostPerMinute { get; }

        /// <summary>Consommation pas encore payée.</summary>
        Money Due { get; }
        double SecondsToBill { get; }

        /// <summary>Travaux en cours, ou None.</summary>
        ElectricianJob Job { get; }
        double JobSecondsLeft { get; }

        /// <summary>Prises déjà ajoutées par l'électricien dans ce local, et combien il peut en ajouter en tout.</summary>
        int ExtraSockets { get; }
        int MaxExtraSockets { get; }
        Money SocketPrice { get; }

        bool Owns(Equipment equipment);
        CommandResult CanUpgrade();

        /// <summary>Vrai si l'électricien a déjà posé la prise de ce rang.</summary>
        bool HasSocket(int rank);

        /// <summary>Prises encore possibles à cet étage : 0 au rez-de-chaussée.</summary>
        int SocketsLeft(int storey);

        /// <summary>Étage de la prise en cours de pose.</summary>
        int JobStorey { get; }

        /// <summary>Degrés de plus que la pièce pour cette multiprise : elle chauffe avec le nombre d'appareils allumés dessus.</summary>
        double StripHeat(string stripId);
        CommandResult CanAddSocket(int storey);
        CommandResult CanBuy(Equipment equipment);
    }

    /// <summary>
    /// Électricité, chaleur et factures d'un joueur. Ne pas pouvoir payer ne coupe jamais le courant :
    /// un joueur sans argent peut toujours entraîner une IA pour se refaire.
    /// </summary>
    public sealed class PlayerEnergy : IReadOnlyPlayerEnergy
    {
        private readonly Wallet _wallet;
        private readonly PlayerSpace _space;
        private readonly PlayerHardware _hardware;
        private readonly PlayerProgress _progress;
        private SpaceLayout _layout;
        private readonly Func<bool> _isTraining;
        private readonly HashSet<Equipment> _equipment = new HashSet<Equipment>();
        private readonly SortedSet<int> _sockets = new SortedSet<int>();
        private double _overload;
        private double _dueCents;
        private double _sinceBill;

        public PlayerEnergy(Wallet wallet, PlayerSpace space, PlayerHardware hardware, PlayerProgress progress, SpaceLayout layout, Func<bool> isTraining)
        {
            _wallet = wallet;
            _space = space;
            _hardware = hardware;
            _isTraining = isTraining;
            _progress = progress;
            _layout = layout;
            RoomTemperature = Site.OutsideTemperature;
        }

        public event Action<EnergyChange> Changed;

        // Un local sans tableau électrique est toujours alimenté.
        public bool HasPower => !_space.TryGetDevice(EnergyCatalog.BreakerId, out DeviceState breaker) || breaker.IsRunning;
        public int Plan { get; private set; }
        public int Capacity => Site.Capacities[Plan];
        public int WattsUsed => _space.WattsUsed + ComputerWatts;
        public int ComputerWatts => Load(_isTraining());
        public int WattsWhileTraining => _space.WattsUsed + Load(true);
        public int WattsOf(IReadOnlyComputer computer) => Load(computer, _isTraining());
        public bool IsOverloaded => WattsUsed > Capacity;
        public double RoomTemperature { get; private set; }

        public double ComputerTemperature
        {
            get
            {
                double hottest = RoomTemperature;
                foreach (Computer computer in _hardware.All) hottest = Math.Max(hottest, computer.Temperature);
                return hottest;
            }
        }

        public double ComputerSpeed
        {
            get
            {
                double slowest = 1;
                foreach (Computer computer in _hardware.All) if (computer.Build.IsRunning) slowest = Math.Min(slowest, computer.Speed);
                return slowest;
            }
        }

        public ElectricianJob Job { get; private set; }
        public double JobSecondsLeft { get; private set; }
        public int JobStorey { get; private set; }
        public int ExtraSockets => _sockets.Count;
        public bool HasSocket(int rank) => _sockets.Contains(rank);
        public int SocketsLeft(int storey) => _layout.ExtraRanks(storey).Count(rank => !HasSocket(rank));
        public int MaxExtraSockets => _layout.MaxExtraSockets;
        public Money SocketPrice => Money.FromCents(Site.SocketPrice.Cents * (ExtraSockets + 1));
        private PremisesDefinition Site => PremisesCatalog.Get(_progress.Premises);

        public Money CostPerMinute => Money.FromCents((long)Math.Round(WattsUsed * EnergyCatalog.CentsPerWattMinute));
        public Money Due => Money.FromCents((long)Math.Floor(_dueCents + 1e-6));
        public double SecondsToBill => EnergyCatalog.BillSeconds - _sinceBill;

        public bool Owns(Equipment equipment) => _equipment.Contains(equipment);

        public CommandResult CanUpgrade()
        {
            if (Plan + 1 >= Site.Capacities.Count) return Rejected(RejectionReason.HighestPlan);
            return Job != ElectricianJob.None ? Rejected(RejectionReason.ElectricianBusy) : CanPay(Site.PlanPrices[Plan + 1]);
        }

        public CommandResult CanAddSocket(int storey)
        {
            if (SocketsLeft(storey) == 0) return Rejected(RejectionReason.NoRoomForSocket);
            return Job != ElectricianJob.None ? Rejected(RejectionReason.ElectricianBusy) : CanPay(SocketPrice);
        }

        public CommandResult CanBuy(Equipment equipment)
        {
            if (!EnergyCatalog.IsAvailable(_progress.Premises, equipment)) return Rejected(RejectionReason.UnknownProduct);
            return Owns(equipment) ? Rejected(RejectionReason.AlreadyOwned) : CanPay(EnergyCatalog.Price(_progress.Premises, equipment));
        }

        /// <summary>Fait venir l'électricien, payé d'avance. Les travaux sont finis quelques secondes plus tard.</summary>
        public CommandResult CallElectrician(ElectricianJob job, int storey)
        {
            if (job != ElectricianJob.Power && job != ElectricianJob.Socket) return Rejected(RejectionReason.UnknownProduct);
            CommandResult result = job == ElectricianJob.Power ? CanUpgrade() : CanAddSocket(storey);
            if (result.IsAccepted) result = _wallet.Debit(job == ElectricianJob.Power ? Site.PlanPrices[Plan + 1] : SocketPrice, TransactionReason.PowerPlan);
            if (!result.IsAccepted) return result;
            Job = job;
            JobStorey = job == ElectricianJob.Socket ? storey : 0;
            JobSecondsLeft = EnergyCatalog.ElectricianSeconds;
            Changed?.Invoke(EnergyChange.ElectricianCalled);
            return result;
        }

        public CommandResult Buy(Equipment equipment)
        {
            CommandResult result = CanBuy(equipment);
            if (result.IsAccepted) result = _wallet.Debit(EnergyCatalog.Price(_progress.Premises, equipment), TransactionReason.Equipment);
            if (!result.IsAccepted) return result;
            _equipment.Add(equipment);
            Changed?.Invoke(EnergyChange.Installed);
            return result;
        }

        /// <summary>Vrai si cet appareil existe dans le décor mais n'a pas encore été acheté.</summary>
        internal bool IsMissing(string deviceId)
        {
            foreach (Equipment equipment in EnergyCatalog.AllEquipment)
                if (EnergyCatalog.DeviceId(equipment) == deviceId) return !Owns(equipment);
            return false;
        }

        internal void Advance(double seconds)
        {
            AdvanceBill(seconds);
            AdvanceHeat(seconds);
            AdvanceBreaker(seconds);
            AdvanceJob(seconds);
        }

        private void AdvanceJob(double seconds)
        {
            if (Job == ElectricianJob.None) return;
            JobSecondsLeft = Math.Max(0, JobSecondsLeft - seconds);
            if (JobSecondsLeft > 0) return;
            ElectricianJob done = Job;
            Job = ElectricianJob.None;
            if (done == ElectricianJob.Power) Plan++;
            else AddSocket(JobStorey);
            Changed?.Invoke(done == ElectricianJob.Power ? EnergyChange.Upgraded : EnergyChange.SocketAdded);
        }

        private void AddSocket(int storey)
        {
            foreach (int rank in _layout.ExtraRanks(storey))
                if (_sockets.Add(rank)) return;
        }

        /// <summary>Nouveau local, nouvelle installation : tout ce qui était fixé aux murs reste dans l'ancien.</summary>
        internal void MoveTo(SpaceLayout layout)
        {
            _layout = layout;
            _equipment.Clear();
            _sockets.Clear();
            Plan = 0;
            Job = ElectricianJob.None;
            JobSecondsLeft = _overload = 0;
            RoomTemperature = Site.OutsideTemperature;
            foreach (Computer computer in _hardware.All)
            {
                computer.Temperature = Site.OutsideTemperature;
                computer.IsSlowed = false;
            }
        }

        /// <summary>Nouveau départ dans une autre région : la dernière facture reste derrière.</summary>
        internal void Reset(SpaceLayout layout)
        {
            MoveTo(layout);
            _dueCents = _sinceBill = 0;
        }

        private void AdvanceBreaker(double seconds)
        {
            if (!IsOverloaded || !_space.TryGetDevice(EnergyCatalog.BreakerId, out _))
            {
                _overload = 0;
                return;
            }
            bool isNew = _overload <= 0;
            _overload += seconds;
            if (_overload >= EnergyCatalog.OverloadSeconds)
            {
                _overload = 0;
                _space.SwitchOff(EnergyCatalog.BreakerId);
                Changed?.Invoke(EnergyChange.Tripped);
            }
            else if (isNew) Changed?.Invoke(EnergyChange.Overloaded);
        }

        private void AdvanceHeat(double seconds)
        {
            // Toute l'électricité consommée finit en chaleur, sauf celle des climatiseurs, qui la rejettent dehors.
            double heat = WattsUsed;
            foreach (Equipment equipment in _equipment)
                if (equipment != Equipment.Fan && IsRunning(equipment)) heat -= Site.AirConditionerWatts + Site.AirConditionerCooling;
            double degrees = Math.Max(0, heat) * Site.DegreesPerWatt;
            if (IsOpen(EnergyCatalog.DoorId) || IsOpen(EnergyCatalog.GateId)) degrees *= EnergyCatalog.DoorFactor;
            if (IsRunning(Equipment.Fan)) degrees *= EnergyCatalog.FanFactor;
            RoomTemperature = Approach(RoomTemperature, Site.OutsideTemperature + degrees, seconds / EnergyCatalog.RoomSeconds);
            for (int i = _hardware.All.Count - 1; i >= 0; i--) AdvanceHeat(_hardware.All[i], seconds);
        }

        private void AdvanceHeat(Computer computer, double seconds)
        {
            computer.Temperature = Approach(computer.Temperature, RoomTemperature + Heat(computer.Build) + EnergyCatalog.StripShare * StripHeat(computer.Build.PluggedInto(ComponentCategory.PowerCord)), seconds / EnergyCatalog.ComputerSeconds);
            bool running = computer.Build.IsRunning;
            if (running && computer.Temperature >= EnergyCatalog.StopTemperature)
            {
                computer.IsSlowed = false;
                _hardware.CutPower(computer);
                Changed?.Invoke(EnergyChange.Overheated);
            }
            else if (!computer.IsSlowed && running && computer.Temperature > EnergyCatalog.SlowTemperature)
            {
                computer.IsSlowed = true;
                Changed?.Invoke(EnergyChange.Slowed);
            }
            else if (computer.IsSlowed && computer.Temperature < EnergyCatalog.SlowTemperature - 2)
            {
                computer.IsSlowed = false;
                Changed?.Invoke(EnergyChange.Recovered);
            }
        }

        public double StripHeat(string stripId)
        {
            IReadOnlyHardwareItem strip = stripId == null ? null : _hardware.Items.FirstOrDefault(item => item.StripId == stripId);
            if (strip == null || strip.WallSocket == null) return 0;
            int running = _hardware.All.Count(computer => computer.Build.IsRunning && computer.Build.PluggedInto(ComponentCategory.PowerCord) == stripId);
            return EnergyCatalog.FullStripHeat * running / strip.Product.Outlets * (_isTraining() ? 1 : 0.5);
        }

        /// <summary>Degrés de plus que la pièce : un refroidisseur généreux et une carte sobre gardent le PC au frais.</summary>
        private double Heat(ComputerBuild computer)
        {
            if (!computer.IsRunning) return 0;
            if (!_isTraining()) return 12;
            ProductDefinition processor = computer.Installed(ComponentCategory.Processor).Product, cooler = computer.Installed(ComponentCategory.Cooler).Product;
            // L'eau d'une baie passe aussi dans ses accélérateurs : ils chauffent dix fois moins, à puissance égale.
            return 22 + 25.0 * processor.WattsUsed / cooler.Capacity + (computer.IsServer ? 0.0013 : 0.015) * (computer.Installed(ComponentCategory.GraphicsCard)?.Product.WattsUsed ?? 0);
        }

        private void AdvanceBill(double seconds)
        {
            _dueCents += WattsUsed * EnergyCatalog.CentsPerWattMinute * seconds / 60;
            _sinceBill += seconds;
            if (_sinceBill < EnergyCatalog.BillSeconds) return;
            _sinceBill -= EnergyCatalog.BillSeconds;
            Money due = Due, paid = due > _wallet.Balance ? _wallet.Balance : due;
            if (!due.IsPositive) return;
            if (paid.IsPositive && _wallet.Debit(paid, TransactionReason.ElectricityBill).IsAccepted) _dueCents -= paid.Cents;
            Changed?.Invoke(_dueCents < 1 ? EnergyChange.Billed : EnergyChange.Unpaid);
        }

        internal EnergySave CreateSave() => new EnergySave
        {
            plan = Plan, fan = Owns(Equipment.Fan), airConditioner = Owns(Equipment.AirConditioner),
            secondAirConditioner = Owns(Equipment.SecondAirConditioner), thirdAirConditioner = Owns(Equipment.ThirdAirConditioner),
            extraSockets = ExtraSockets, sockets = _sockets.ToList(), jobStorey = JobStorey, job = (int)Job, jobSeconds = JobSecondsLeft, room = RoomTemperature, dueCents = _dueCents, sinceBill = _sinceBill
        };

        internal void Restore(EnergySave save)
        {
            if (save == null) return;
            Plan = Math.Max(0, Math.Min(Site.Capacities.Count - 1, save.plan));
            bool isOld = save.sockets == null || save.sockets.Count == 0;
            foreach (int rank in isOld ? Enumerable.Range(1, Math.Max(0, Math.Min(MaxExtraSockets, save.extraSockets))) : save.sockets)
                if (rank > 0 && rank <= MaxExtraSockets) _sockets.Add(rank);
            // Travaux commencés avant de pouvoir choisir l'étage : la prise va là où il reste de la place.
            JobStorey = SocketsLeft(save.jobStorey) > 0 ? save.jobStorey : Enumerable.Range(0, 3).FirstOrDefault(storey => SocketsLeft(storey) > 0);
            foreach ((Equipment equipment, bool isOwned) in new[] { (Equipment.Fan, save.fan), (Equipment.AirConditioner, save.airConditioner), (Equipment.SecondAirConditioner, save.secondAirConditioner), (Equipment.ThirdAirConditioner, save.thirdAirConditioner) })
                if (isOwned && EnergyCatalog.IsAvailable(_progress.Premises, equipment)) _equipment.Add(equipment);
            bool isPossible = save.job == (int)ElectricianJob.Power && Plan + 1 < Site.Capacities.Count || save.job == (int)ElectricianJob.Socket && SocketsLeft(JobStorey) > 0;
            Job = isPossible ? (ElectricianJob)save.job : ElectricianJob.None;
            JobSecondsLeft = isPossible ? Clamp(save.jobSeconds, 0, EnergyCatalog.ElectricianSeconds) : 0;
            RoomTemperature = Clamp(save.room, Site.OutsideTemperature, EnergyCatalog.StopTemperature);
            _dueCents = Clamp(save.dueCents, 0, 1e9);
            _sinceBill = Clamp(save.sinceBill, 0, EnergyCatalog.BillSeconds);
        }

        private int Load(bool training)
        {
            int watts = 0;
            foreach (Computer computer in _hardware.All) watts += Load(computer, training);
            return watts;
        }

        private static int Load(IReadOnlyComputer computer, bool training) =>
            computer.Build.IsRunning ? (int)Math.Round(computer.Build.WattsUsed * (training ? 1 : EnergyCatalog.IdleLoad)) : 0;

        private bool IsOpen(string doorId) => _space.TryGetDevice(doorId, out DeviceState door) && door.IsOn;

        private bool IsRunning(Equipment equipment) =>
            Owns(equipment) && _space.TryGetDevice(EnergyCatalog.DeviceId(equipment), out DeviceState state) && state.IsRunning;

        private CommandResult CanPay(Money price) => price > _wallet.Balance ? Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
        private static double Approach(double value, double target, double time) => target + (value - target) * ExactMath.Exp(-time);
        private static double Clamp(double value, double min, double max) => EnergyCatalog.Clamp(value, min, max);
    }
}
