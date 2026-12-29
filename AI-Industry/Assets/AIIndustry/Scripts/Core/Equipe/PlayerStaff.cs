using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum JobStage
    {
        /// <summary>Attend un monteur, ou l'argent des pièces.</summary>
        Waiting = 0,
        Building,
        /// <summary>Monté, attend un livreur.</summary>
        Ready,
        Delivering
    }

    public enum StaffChange
    {
        Hired = 0,
        Dismissed,
        /// <summary>Un PC a changé d'étape.</summary>
        JobChanged,
        /// <summary>Un livreur a remis un PC : la vente est payée.</summary>
        Sold,
        /// <summary>L'atelier prend ou ne prend plus les commandes tout seul.</summary>
        AutoChanged
    }

    /// <summary>Employé du joueur.</summary>
    public interface IReadOnlyEmployee
    {
        EmployeeDefinition Definition { get; }

        /// <summary>PC montés ou livrés depuis son arrivée.</summary>
        int Done { get; }
    }

    /// <summary>Commande confiée à l'atelier.</summary>
    public interface IReadOnlyWorkshopJob
    {
        CustomerDefinition Customer { get; }
        JobStage Stage { get; }

        /// <summary>Qui s'en occupe, ou null.</summary>
        EmployeeDefinition Employee { get; }

        /// <summary>Avancée de l'étape, de 0 à 1.</summary>
        double Progress { get; }
        double SecondsLeft { get; }
        int Compute { get; }
        Money Reward { get; }

        /// <summary>Vrai si un monteur est libre mais que le solde ne couvre pas les pièces.</summary>
        bool NeedsMoney { get; }
    }

    public interface IReadOnlyPlayerStaff
    {
        /// <summary>Vrai si ce local a un atelier.</summary>
        bool HasWorkshop { get; }
        IReadOnlyList<IReadOnlyEmployee> Team { get; }
        IReadOnlyList<IReadOnlyWorkshopJob> Jobs { get; }

        /// <summary>L'atelier accepte tout seul les commandes de la vallée.</summary>
        bool TakesOrders { get; }
        int Sold { get; }

        /// <summary>Ce que les commerciaux ajoutent au prix des ventes, et les ingénieurs à ce que rapporte l'IA, en pour cent.</summary>
        int SalesBoost { get; }
        int AiBoost { get; }

        /// <summary>Bénéfice de l'atelier depuis le début : ventes, moins pièces et parts de l'équipe.</summary>
        Money Profit { get; }
        IReadOnlyWorkshopJob JobOf(string employeeId);
        IReadOnlyWorkshopJob JobFor(string customerId);
        CommandResult CanHire(string employeeId);
        CommandResult CanEntrust(string customerId);
    }

    /// <summary>
    /// Équipe et atelier. Une commande confiée passe d'un monteur à un livreur, puis elle est payée. L'atelier achète lui-même
    /// les pièces, et chacun touche une part de la vente : une équipe qui attend ne coûte rien.
    /// </summary>
    public sealed class PlayerStaff : IReadOnlyPlayerStaff
    {
        private sealed class Employee : IReadOnlyEmployee
        {
            public EmployeeDefinition Definition { get; set; }
            public int Done { get; set; }
        }

        private sealed class Job : IReadOnlyWorkshopJob
        {
            public CustomerDefinition Customer { get; set; }
            public JobStage Stage { get; set; }
            public EmployeeDefinition Employee { get; set; }
            public double SecondsLeft { get; set; }
            public int Compute { get; set; }
            public Money Reward { get; set; }
            public bool NeedsMoney { get; set; }

            /// <summary>Qui l'a monté : sa part est due à la vente, même s'il est parti.</summary>
            public EmployeeDefinition Builder;
            public double Progress => Employee == null ? 0 : Math.Max(0, Math.Min(1, 1 - SecondsLeft / Duration(Stage, Employee)));
        }

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly PlayerOrders _orders;
        private readonly List<Employee> _team = new List<Employee>();
        private readonly List<Job> _jobs = new List<Job>();

        internal PlayerStaff(Wallet wallet, PlayerProgress progress, PlayerOrders orders)
        {
            _wallet = wallet;
            _progress = progress;
            _orders = orders;
        }

        /// <summary>Employé concerné, ou null, puis client, ou null, puis bénéfice de la vente.</summary>
        public event Action<StaffChange, EmployeeDefinition, CustomerDefinition, Money> Changed;

        private PremisesDefinition Home => PremisesCatalog.Get(_progress.Premises);
        public bool HasWorkshop => Home.HasWorkshop;
        public int SalesBoost => Boost(StaffRole.Seller);
        public int AiBoost => Boost(StaffRole.Engineer);

        /// <summary>Commerciaux au travail, et leur rapidité à trouver des clients.</summary>
        internal int Sellers => HasWorkshop ? _team.Count(item => item.Definition.Role == StaffRole.Seller) : 0;
        internal double SellerSpeed => HasWorkshop ? _team.Where(item => item.Definition.Role == StaffRole.Seller).Sum(item => item.Definition.Speed) : 0;
        private int Boost(StaffRole role) => HasWorkshop ? _team.Where(item => item.Definition.Role == role).Sum(item => item.Definition.Boost) : 0;
        public IReadOnlyList<IReadOnlyEmployee> Team => _team;
        public IReadOnlyList<IReadOnlyWorkshopJob> Jobs => _jobs;
        public bool TakesOrders { get; private set; }
        public int Sold { get; private set; }
        public Money Profit { get; private set; }
        public IReadOnlyWorkshopJob JobOf(string employeeId) => _jobs.Find(job => job.Employee?.Id == employeeId);
        public IReadOnlyWorkshopJob JobFor(string customerId) => _jobs.Find(job => job.Customer.Id == customerId);

        public CommandResult CanHire(string employeeId)
        {
            EmployeeDefinition wanted = StaffCatalog.Find(employeeId);
            if (wanted == null || !StaffCatalog.For(Home).Contains(wanted)) return Rejected(RejectionReason.UnknownEmployee);
            if (!HasWorkshop) return Rejected(RejectionReason.NoWorkshop);
            if (_team.Exists(item => item.Definition == wanted)) return Rejected(RejectionReason.AlreadyOwned);
            if (_team.Count(item => item.Definition.Role == wanted.Role) >= StaffCatalog.Max(wanted.Role, Home)) return Rejected(RejectionReason.TeamFull);
            return wanted.HirePrice > _wallet.Balance ? Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        internal CommandResult Hire(string employeeId)
        {
            CommandResult result = CanHire(employeeId);
            if (!result.IsAccepted) return result;
            EmployeeDefinition wanted = StaffCatalog.Find(employeeId);
            result = _wallet.Debit(wanted.HirePrice, TransactionReason.Staff);
            if (!result.IsAccepted) return result;
            _team.Add(new Employee { Definition = wanted });
            Changed?.Invoke(StaffChange.Hired, wanted, null, Money.Zero);
            return result;
        }

        /// <summary>Il finit d'abord ce qu'il a en main.</summary>
        internal CommandResult Dismiss(string employeeId)
        {
            Employee employee = _team.Find(item => item.Definition.Id == employeeId);
            if (employee == null) return Rejected(RejectionReason.UnknownEmployee);
            if (JobOf(employeeId) != null) return Rejected(RejectionReason.EmployeeBusy);
            _team.Remove(employee);
            Changed?.Invoke(StaffChange.Dismissed, employee.Definition, null, Money.Zero);
            return CommandResult.Accepted;
        }

        public CommandResult CanEntrust(string customerId)
        {
            if (!HasWorkshop) return Rejected(RejectionReason.NoWorkshop);
            if (_orders.Find(customerId) == null) return Rejected(RejectionReason.UnknownOffer);
            if (JobFor(customerId) != null) return Rejected(RejectionReason.ContractInProgress); // un PC à la fois pour chaque client
            return Has(StaffRole.Builder) && Has(StaffRole.Courier) ? CommandResult.Accepted : Rejected(RejectionReason.TeamIncomplete);
        }

        /// <summary>Confie une commande à l'atelier. Le client patiente : elle n'expire plus.</summary>
        internal CommandResult Entrust(string customerId)
        {
            CommandResult result = CanEntrust(customerId);
            if (!result.IsAccepted) return result;
            IReadOnlyPcOrder order = _orders.Take(customerId);
            _jobs.Add(new Job { Customer = order.Customer, Compute = order.Compute, Reward = order.Reward });
            Changed?.Invoke(StaffChange.JobChanged, null, order.Customer, Money.Zero);
            return result;
        }

        internal CommandResult SetTakesOrders(bool takes)
        {
            if (!HasWorkshop) return Rejected(RejectionReason.NoWorkshop);
            if (TakesOrders == takes) return CommandResult.Accepted;
            TakesOrders = takes;
            Changed?.Invoke(StaffChange.AutoChanged, null, null, Money.Zero);
            return CommandResult.Accepted;
        }

        internal void Advance(double seconds)
        {
            if (!HasWorkshop) return;
            foreach (Job job in _jobs.ToArray())
            {
                if (job.Employee == null) continue;
                job.SecondsLeft -= seconds;
                if (job.SecondsLeft <= 0) Finish(job);
            }
            foreach (Job job in _jobs)
            {
                if (job.Employee != null) continue;
                bool isBuilt = job.Stage == JobStage.Ready;
                Employee free = Free(isBuilt ? StaffRole.Courier : StaffRole.Builder);
                job.NeedsMoney = !isBuilt && free != null && StaffCatalog.PartsPrice(job.Reward) > _wallet.Balance;
                if (free != null && !job.NeedsMoney) Begin(job, free.Definition);
            }
            // Un seul PC d'avance : le joueur garde des commandes à faire lui-même.
            if (!TakesOrders || Free(StaffRole.Builder) == null || _jobs.Exists(job => job.Stage == JobStage.Waiting)) return;
            IReadOnlyPcOrder next = _orders.All.Where(order => !order.IsAccepted && JobFor(order.Customer.Id) == null).OrderByDescending(order => order.Reward.Cents).FirstOrDefault();
            if (next != null) Entrust(next.Customer.Id);
        }

        internal void Reset()
        {
            _team.Clear();
            _jobs.Clear();
            TakesOrders = false;
            Sold = 0;
            Profit = Money.Zero;
        }

        private void Begin(Job job, EmployeeDefinition employee)
        {
            if (job.Stage == JobStage.Waiting)
            {
                Money parts = StaffCatalog.PartsPrice(job.Reward);
                if (!_wallet.Debit(parts, TransactionReason.Purchase).IsAccepted) return;
                Profit -= parts;
                job.Builder = employee;
            }
            job.Employee = employee;
            job.Stage = employee.Role == StaffRole.Builder ? JobStage.Building : JobStage.Delivering;
            job.SecondsLeft = Duration(job.Stage, employee);
            Changed?.Invoke(StaffChange.JobChanged, employee, job.Customer, Money.Zero);
        }

        private void Finish(Job job)
        {
            EmployeeDefinition employee = job.Employee;
            Employee worker = _team.Find(item => item.Definition == employee);
            if (worker != null) worker.Done++;
            job.Employee = null;
            job.SecondsLeft = 0;
            if (job.Stage == JobStage.Building)
            {
                job.Stage = JobStage.Ready;
                Changed?.Invoke(StaffChange.JobChanged, employee, job.Customer, Money.Zero);
                return;
            }
            _jobs.Remove(job);
            Money paid = Money.FromCents(job.Reward.Cents * (100 + SalesBoost - SellerShare - employee.Share - (job.Builder?.Share ?? 0)) / 100);
            _wallet.Credit(paid, TransactionReason.Contract);
            Sold++;
            Profit += paid;
            _progress.Add(_progress.ExperienceFor(job.Reward) / 2); // la moitié : le joueur apprend plus en montant lui-même
            Changed?.Invoke(StaffChange.Sold, employee, job.Customer, paid);
        }

        /// <summary>Les commerciaux touchent leur part de chaque vente.</summary>
        private int SellerShare => _team.Where(item => item.Definition.Role == StaffRole.Seller).Sum(item => item.Definition.Share);

        private static double Duration(JobStage stage, EmployeeDefinition employee) => (stage == JobStage.Building ? StaffCatalog.BuildSeconds : StaffCatalog.DeliverySeconds) / employee.Speed;
        private bool Has(StaffRole role) => _team.Exists(item => item.Definition.Role == role);

        /// <summary>Le plus rapide de ceux qui attendent.</summary>
        private Employee Free(StaffRole role) => _team.Where(item => item.Definition.Role == role && JobOf(item.Definition.Id) == null).OrderByDescending(item => item.Definition.Speed).FirstOrDefault();

        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);

        internal StaffSave CreateSave() => new StaffSave
        {
            takesOrders = TakesOrders, sold = Sold, profitCents = Profit.Cents,
            team = _team.Select(item => new EmployeeSave { id = item.Definition.Id, done = item.Done }).ToList(),
            jobs = _jobs.Select(job => new JobSave
            {
                customer = job.Customer.Id, stage = (int)job.Stage, employee = job.Employee?.Id ?? "", builder = job.Builder?.Id ?? "", secondsLeft = job.SecondsLeft, compute = job.Compute, rewardCents = job.Reward.Cents
            }).ToList()
        };

        internal void Restore(StaffSave save)
        {
            if (save == null) return;
            TakesOrders = save.takesOrders;
            Sold = Math.Max(0, save.sold);
            Profit = Money.FromCents(save.profitCents);
            foreach (EmployeeSave entry in save.team ?? new List<EmployeeSave>())
            {
                EmployeeDefinition definition = StaffCatalog.Find(entry?.id);
                if (definition == null || !StaffCatalog.For(Home).Contains(definition) || _team.Exists(item => item.Definition == definition) || _team.Count(item => item.Definition.Role == definition.Role) >= StaffCatalog.Max(definition.Role, Home)) continue;
                _team.Add(new Employee { Definition = definition, Done = Math.Max(0, entry.done) });
            }
            foreach (JobSave entry in save.jobs ?? new List<JobSave>())
            {
                CustomerDefinition customer = OrderCatalog.Find(entry?.customer);
                if (customer == null || JobFor(customer.Id) != null || entry.rewardCents <= 0 || entry.stage < 0 || entry.stage > (int)JobStage.Delivering) continue;
                var job = new Job { Customer = customer, Stage = (JobStage)entry.stage, Compute = Math.Max(1, entry.compute), Reward = Money.FromCents(entry.rewardCents), Builder = StaffCatalog.Find(entry.builder) };
                if (job.Stage == JobStage.Building || job.Stage == JobStage.Delivering)
                {
                    StaffRole role = job.Stage == JobStage.Building ? StaffRole.Builder : StaffRole.Courier;
                    EmployeeDefinition worker = _team.Find(item => item.Definition.Id == entry.employee)?.Definition;
                    if (worker == null || worker.Role != role || JobOf(worker.Id) != null) job.Stage = job.Stage == JobStage.Building ? JobStage.Waiting : JobStage.Ready; // il reprendra l'étape
                    else
                    {
                        job.Employee = worker;
                        job.SecondsLeft = entry.secondsLeft > 0 ? Math.Min(entry.secondsLeft, Duration(job.Stage, worker)) : 0;
                    }
                }
                _jobs.Add(job);
            }
        }
    }
}
