using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerProfile
    {
        PlayerId Id { get; }
        IReadOnlyWallet Wallet { get; }
        IReadOnlyPlayerSpace Space { get; }
        IReadOnlyPlayerHardware Hardware { get; }
        IReadOnlyPlayerProgress Progress { get; }
        IReadOnlyAiLab Lab { get; }
        IReadOnlyPlayerEnergy Energy { get; }
        IReadOnlyPlayerClients Clients { get; }
        IReadOnlyPlayerOrders Orders { get; }
        IReadOnlyPlayerMarket Market { get; }
        IReadOnlyPlayerStaff Staff { get; }
        IReadOnlyPlayerShowcases Showcases { get; }
        IReadOnlyPlayerStyle Style { get; }
        IReadOnlyPlayerAvatar Avatar { get; }
        IReadOnlyPlayerGarage Garage { get; }
        IReadOnlyPlayerPets Pets { get; }
        IReadOnlyPlayerBonus Bonus { get; }
        IReadOnlyPlayerEditions Editions { get; }

        /// <summary>Vrai s'il a le panneau admin, donné par un code.</summary>
        bool IsAdmin { get; }

        /// <summary>Ce que les autres joueurs peuvent faire chez lui.</summary>
        IReadOnlyPlayerAccess Access { get; }

        /// <summary>Puissance de calcul de toutes les machines allumées, réduite pour les PC trop chauds.</summary>
        int Compute { get; }

        /// <summary>Mémoire pour l'IA de tous les PC allumés, en Go. Le vieil ordinateur ne compte que s'il est seul.</summary>
        int AiMemory { get; }

        /// <summary>Raison qui empêche d'acheter ce produit (niveau ou local), ou « None ».</summary>
        RejectionReason CheckUnlocked(ProductDefinition product);

        /// <summary>Dit si le joueur peut acheter le local suivant.</summary>
        CommandResult CanMove();

        /// <summary>Dit si le joueur peut partir vers la région suivante.</summary>
        CommandResult CanChangeRegion();
    }

    /// <summary>Toutes les données d'un joueur. Chaque joueur a le sien : rien n'est partagé.</summary>
    public sealed class PlayerProfile : IReadOnlyPlayerProfile
    {
        /// <summary>L'ordinateur personnel de la chambre : vieux et lent, mais il permet de commencer.</summary>
        public const string PersonalComputerId = "ordinateur";
        public const int PersonalCompute = 1, PersonalAiMemory = 2, FirstBuildExperience = 60;
        private const double MaxStep = 1;

        private readonly IReadOnlyList<PremisesSite> _sites;

        /// <param name="sites">Tous les locaux que le joueur pourra occuper.</param>
        /// <param name="premises">Celui où il se trouve.</param>
        public PlayerProfile(PlayerId id, IReadOnlyList<PremisesSite> sites, Premises premises = Premises.Bedroom)
        {
            Id = id;
            _sites = sites;
            PremisesSite site = FindSite(premises) ?? sites[0];
            Wallet = new Wallet();
            Space = new PlayerSpace(site.Devices);
            Progress = new PlayerProgress { Premises = site.Premises };
            Hardware = new PlayerHardware(Wallet, CheckUnlocked, site.Layout, rank => Energy.HasSocket(rank), Progress.Local);
            Lab = new AiLab(Wallet, Progress, () => ExactCompute, () => AiMemory, () => Clients.TrainingShare * Bonus.TrainingFactor, () => RegionCatalog.Of(Progress.Premises).IncomeFactor * (100 + Staff.AiBoost) / 100.0);
            Orders = new PlayerOrders(Wallet, Progress, Hardware, CheckUnlocked, (uint)id.GetHashCode() * 5087u + 362436069u);
            Staff = new PlayerStaff(Wallet, Progress, Orders);
            Orders.Sellers = () => (Staff.Sellers, Staff.SellerSpeed);
            Clients = new PlayerClients(Wallet, Progress, () => Lab.Model, () => ExactCompute, (uint)id.GetHashCode() * 7919u + 2463534242u);
            Market = new PlayerMarket(Wallet, Hardware, Progress.Local, (uint)id.GetHashCode() * 4391u + 521288629u);
            Showcases = new PlayerShowcases(Wallet, Progress, site.Layout);
            Style = new PlayerStyle(Wallet, Progress);
            Avatar = new PlayerAvatar(Wallet, Progress);
            Garage = new PlayerGarage(Wallet, Progress, () => Hardware.LoadedSpace);
            Pets = new PlayerPets(Wallet, Progress);
            Bonus = new PlayerBonus(Wallet, Progress, Avatar, () => Lab.IsTraining, (uint)id.GetHashCode() * 6271u + 88675123u);
            Energy = new PlayerEnergy(Wallet, Space, Hardware, Progress, site.Layout, () => Lab.IsWorking);
            Editions = new PlayerEditions(Wallet, Hardware);
            Space.DeviceChanged += (_, __) => StopWithoutPower();
        }

        /// <summary>Le joueur vient d'emménager dans un nouveau local.</summary>
        public event System.Action<Premises> Moved;

        public PlayerId Id { get; }
        public Wallet Wallet { get; }
        public PlayerSpace Space { get; }
        public PlayerHardware Hardware { get; }
        public PlayerProgress Progress { get; }
        public AiLab Lab { get; }
        public PlayerEnergy Energy { get; }
        public PlayerClients Clients { get; }
        public PlayerOrders Orders { get; }
        public PlayerMarket Market { get; }
        public PlayerStaff Staff { get; }
        public PlayerShowcases Showcases { get; }
        public PlayerStyle Style { get; }
        public PlayerAvatar Avatar { get; }
        public PlayerGarage Garage { get; }
        public PlayerPets Pets { get; }
        public PlayerBonus Bonus { get; }
        public PlayerEditions Editions { get; }
        public bool IsAdmin { get; internal set; }
        public PlayerAccess Access { get; } = new PlayerAccess();

        public int Compute => ExactCompute > 0 ? System.Math.Max(1, (int)System.Math.Round(ExactCompute)) : 0;
        public int AiMemory => System.Math.Max(IsPersonalComputerRunning ? PersonalAiMemory : 0, Running.Sum(computer => computer.Build.AiMemory));

        IReadOnlyWallet IReadOnlyPlayerProfile.Wallet => Wallet;
        IReadOnlyPlayerSpace IReadOnlyPlayerProfile.Space => Space;
        IReadOnlyPlayerHardware IReadOnlyPlayerProfile.Hardware => Hardware;
        IReadOnlyPlayerProgress IReadOnlyPlayerProfile.Progress => Progress;
        IReadOnlyAiLab IReadOnlyPlayerProfile.Lab => Lab;
        IReadOnlyPlayerEnergy IReadOnlyPlayerProfile.Energy => Energy;
        IReadOnlyPlayerClients IReadOnlyPlayerProfile.Clients => Clients;
        IReadOnlyPlayerOrders IReadOnlyPlayerProfile.Orders => Orders;
        IReadOnlyPlayerMarket IReadOnlyPlayerProfile.Market => Market;
        IReadOnlyPlayerStaff IReadOnlyPlayerProfile.Staff => Staff;
        IReadOnlyPlayerShowcases IReadOnlyPlayerProfile.Showcases => Showcases;
        IReadOnlyPlayerStyle IReadOnlyPlayerProfile.Style => Style;
        IReadOnlyPlayerAvatar IReadOnlyPlayerProfile.Avatar => Avatar;
        IReadOnlyPlayerPets IReadOnlyPlayerProfile.Pets => Pets;
        IReadOnlyPlayerGarage IReadOnlyPlayerProfile.Garage => Garage;
        IReadOnlyPlayerBonus IReadOnlyPlayerProfile.Bonus => Bonus;
        IReadOnlyPlayerEditions IReadOnlyPlayerProfile.Editions => Editions;
        IReadOnlyPlayerAccess IReadOnlyPlayerProfile.Access => Access;

        private double ExactCompute => (IsPersonalComputerRunning ? PersonalCompute : 0) + Running.Sum(computer => computer.Build.Compute * computer.Speed);
        private IEnumerable<Computer> Running => Hardware.All.Where(computer => computer.Build.IsRunning);
        private bool IsPersonalComputerRunning => Space.TryGetDevice(PersonalComputerId, out DeviceState state) && state.IsRunning;

        public RejectionReason CheckUnlocked(ProductDefinition product) =>
            product.RequiredRegion > PremisesCatalog.Get(Progress.Premises).Region ? RejectionReason.RegionMissing
            : !PremisesCatalog.Reaches(Progress.Premises, product.RequiredPremises) ? RejectionReason.PremisesMissing
            : product.RequiredLevel > Progress.Level ? RejectionReason.LevelTooLow : RejectionReason.None;

        internal void Advance(double seconds)
        {
            // Par petits pas : une longue durée ne saute ni une surcharge ni un coup de chaud.
            for (double left = seconds; left > 0; left -= MaxStep)
            {
                double step = System.Math.Min(MaxStep, left);
                Hardware.Advance(step);
                Energy.Advance(step);
                Lab.Advance(step);
                Clients.Advance(step);
                Orders.Advance(step);
                Staff.Advance(step);
                Showcases.Advance(step);
                Market.Advance(step);
                Bonus.Advance(step);
            }
        }

        internal CommandResult ToggleDevice(string deviceId) =>
            Energy.IsMissing(deviceId) ? CommandResult.Rejected(RejectionReason.UnknownDevice) : Space.Toggle(deviceId);

        internal CommandResult LiftDevice(string deviceId) =>
            !EnergyCatalog.IsMovable(deviceId) || Energy.IsMissing(deviceId) || !Space.TryGetDevice(deviceId, out _) ? CommandResult.Rejected(RejectionReason.UnknownDevice) : Hardware.LiftDevice(deviceId);

        private void StopWithoutPower()
        {
            if (!Energy.HasPower) Hardware.CutPower();
        }

        internal CommandResult ToggleComputer(int computerId)
        {
            IReadOnlyComputer computer = Hardware.FindComputer(computerId);
            if (computer != null && !computer.Build.IsRunning && !Energy.HasPower) return CommandResult.Rejected(RejectionReason.NoPower);
            bool first = !Hardware.HasBuiltComputer;
            CommandResult result = Hardware.ToggleComputer(computerId);
            if (first && Hardware.HasBuiltComputer) Progress.Add(FirstBuildExperience);
            return result;
        }

        public CommandResult CanMove()
        {
            PremisesDefinition next = PremisesCatalog.Next(Progress.Premises);
            if (next == null || FindSite(next.Premises) == null) return CommandResult.Rejected(RejectionReason.LargestPremises);
            if ((Lab.Model?.Version ?? 0) < next.RequiredVersion) return CommandResult.Rejected(RejectionReason.AiTooSmall);
            return next.Price > Wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Achète le local suivant et y emmène tout le matériel. L'IA et l'argent suivent ; l'installation électrique et les climatiseurs restent.</summary>
        internal CommandResult Move()
        {
            CommandResult result = CanMove();
            if (!result.IsAccepted) return result;
            PremisesDefinition next = PremisesCatalog.Next(Progress.Premises);
            result = Wallet.Debit(next.Price, TransactionReason.Premises);
            if (!result.IsAccepted) return result;
            PremisesSite site = FindSite(next.Premises);
            Progress.Premises = next.Premises;
            Space.Load(site.Devices);
            Energy.MoveTo(site.Layout); // avant le matériel : les prises ajoutées ne suivent pas
            Hardware.MoveTo(site.Layout);
            Showcases.MoveTo(site.Layout);
            Moved?.Invoke(next.Premises);
            return result;
        }

        public CommandResult CanChangeRegion()
        {
            RegionDefinition next = RegionCatalog.Next(PremisesCatalog.Get(Progress.Premises).Region);
            if (next == null || FindSite(next.FirstPremises) == null) return CommandResult.Rejected(RejectionReason.LastRegion);
            if (Progress.Premises != next.RequiredPremises) return CommandResult.Rejected(RejectionReason.PremisesMissing);
            if ((Lab.Model?.Version ?? 0) < next.RequiredVersion) return CommandResult.Rejected(RejectionReason.AiTooSmall);
            return next.Price > Wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Renaissance : le joueur garde son argent, ses véhicules, son avatar, ses animaux et ses PC numérotés. Tout le reste repart de zéro.</summary>
        internal CommandResult ChangeRegion()
        {
            CommandResult result = CanChangeRegion();
            if (!result.IsAccepted) return result;
            RegionDefinition next = RegionCatalog.Next(PremisesCatalog.Get(Progress.Premises).Region);
            result = Wallet.Debit(next.Price, TransactionReason.Premises);
            if (!result.IsAccepted) return result;
            PremisesSite site = FindSite(next.FirstPremises);
            Progress.Reset();
            Progress.Premises = site.Premises;
            Lab.Reset();
            Clients.Reset();
            Orders.Reset();
            Staff.Reset();
            Market.Reset();
            Style.Reset();
            Bonus.Reset();
            Space.Load(site.Devices);
            Energy.Reset(site.Layout);
            Hardware.Reset(site.Layout);
            Showcases.MoveTo(site.Layout);
            Editions.Redeliver();
            Moved?.Invoke(site.Premises);
            return result;
        }

        /// <summary>Met dans le coffre du véhicule sorti ce que le joueur porte.</summary>
        internal CommandResult LoadVehicle() => Garage.Out == null ? CommandResult.Rejected(RejectionReason.NoVehicleOut) : Hardware.Load(Garage.Out.Definition.Space);

        private PremisesSite FindSite(Premises premises) => _sites.FirstOrDefault(site => site.Premises == premises);

        public PlayerSave CreateSave() => new PlayerSave
        {
            moneyCents = Wallet.Balance.Cents,
            devices = Space.CreateSave(),
            hardware = Hardware.CreateSave(),
            experience = Progress.Experience,
            lab = Lab.CreateSave(),
            energy = Energy.CreateSave(),
            premises = (int)Progress.Premises,
            plan = PlayerSave.CurrentPlan,
            clients = Clients.CreateSave(),
            orders = Orders.CreateSave(),
            market = Market.CreateSave(),
            staff = Staff.CreateSave(),
            showcases = Showcases.CreateSave(),
            style = Style.CreateSave(),
            avatar = Avatar.CreateSave(),
            garage = Garage.CreateSave(),
            bonus = Bonus.CreateSave(),
            jojo = Editions.NumberOf(EditionCatalog.Jojo),
            editions = Editions.CreateSave(),
            admin = IsAdmin,
            pets = Pets.CreateSave()
        };

        internal void Restore(PlayerSave save)
        {
            Wallet.Restore(Money.FromCents(save.moneyCents));
            Space.Restore(save.devices);
            Progress.Restore(save.experience);
            Energy.Restore(save.energy); // avant le matériel : il peut être branché sur une prise ajoutée
            Hardware.Restore(save.hardware);
            Lab.Restore(save.lab);
            Clients.Restore(save.clients);
            Orders.Restore(save.orders);
            Staff.Restore(save.staff);
            Showcases.Restore(save.showcases);
            Market.Restore(save.market); // après le matériel : une annonce montre un PC
            Style.Restore(save.style);
            Avatar.Restore(save.avatar);
            Garage.Restore(save.garage);
            Bonus.Restore(save.bonus);
            IsAdmin = save.admin;
            Editions.Restore(save.jojo, save.editions); // après le matériel : l'exemplaire revient s'il manque
            Pets.Restore(save.pets);
            if (save.plan < PlayerSave.CurrentPlan && PremisesCatalog.Get(Progress.Premises).Region == Region.Mountain) Hardware.Rearrange(); // murs et escaliers ont changé
            StopWithoutPower();
        }
    }
}
