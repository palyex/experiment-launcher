namespace AIIndustry.Core
{
    public readonly struct MoneyChanged
    {
        public MoneyChanged(PlayerId player, Transaction transaction)
        {
            Player = player;
            Transaction = transaction;
        }

        public PlayerId Player { get; }
        public Transaction Transaction { get; }
    }

    public readonly struct DeviceChanged
    {
        public DeviceChanged(PlayerId owner, string deviceId, DeviceState state)
        {
            Owner = owner;
            DeviceId = deviceId;
            State = state;
        }

        public PlayerId Owner { get; }
        public string DeviceId { get; }
        public DeviceState State { get; }
    }

    public readonly struct LabChanged
    {
        public LabChanged(PlayerId owner, LabChange change, IReadOnlyAiModel model)
        {
            Owner = owner;
            Change = change;
            Model = model;
        }

        public PlayerId Owner { get; }
        public LabChange Change { get; }
        public IReadOnlyAiModel Model { get; }
    }

    public readonly struct ProgressChanged
    {
        public ProgressChanged(PlayerId owner, bool levelUp)
        {
            Owner = owner;
            LevelUp = levelUp;
        }

        public PlayerId Owner { get; }
        public bool LevelUp { get; }
    }

    public readonly struct PremisesChanged
    {
        public PremisesChanged(PlayerId owner, Premises premises)
        {
            Owner = owner;
            Premises = premises;
        }

        public PlayerId Owner { get; }
        public Premises Premises { get; }
    }

    public readonly struct ClientsChanged
    {
        public ClientsChanged(PlayerId owner, ClientChange change, ClientDefinition client, Money reward, CustomerDefinition customer = null)
        {
            Customer = customer;
            Owner = owner;
            Change = change;
            Client = client;
            Reward = reward;
        }

        public PlayerId Owner { get; }
        public ClientChange Change { get; }

        /// <summary>Client du contrat, ou null si seules les demandes ont changé.</summary>
        public ClientDefinition Client { get; }

        /// <summary>Habitant qui attend un PC, ou null.</summary>
        public CustomerDefinition Customer { get; }
        public Money Reward { get; }
    }

    public readonly struct ShowcaseChanged
    {
        public ShowcaseChanged(PlayerId owner, ShowcaseChange change, IReadOnlyShowcase showcase)
        {
            Owner = owner;
            Change = change;
            Showcase = showcase;
        }

        public PlayerId Owner { get; }
        public ShowcaseChange Change { get; }
        public IReadOnlyShowcase Showcase { get; }
    }

    public readonly struct StaffChanged
    {
        public StaffChanged(PlayerId owner, StaffChange change, EmployeeDefinition employee, CustomerDefinition customer, Money amount)
        {
            Owner = owner;
            Change = change;
            Employee = employee;
            Customer = customer;
            Amount = amount;
        }

        public PlayerId Owner { get; }
        public StaffChange Change { get; }

        /// <summary>Employé concerné, ou null.</summary>
        public EmployeeDefinition Employee { get; }

        /// <summary>Client concerné, ou null.</summary>
        public CustomerDefinition Customer { get; }

        /// <summary>Ce que la vente rapporte au joueur, ou zéro.</summary>
        public Money Amount { get; }
    }

    public readonly struct MarketChanged
    {
        public MarketChanged(PlayerId owner, MarketChange change, int buyer, Money amount)
        {
            Owner = owner;
            Change = change;
            Buyer = buyer;
            Amount = amount;
        }

        public PlayerId Owner { get; }
        public MarketChange Change { get; }

        /// <summary>Numéro de l'acheteur, ou -1.</summary>
        public int Buyer { get; }
        public Money Amount { get; }
    }

    /// <summary>Ce qui a changé dans l'apparence d'un joueur ou dans ce qu'il conduit.</summary>
    public enum LookPart { Avatar, Vehicle, Pet }

    public readonly struct LookChanged
    {
        public LookChanged(PlayerId owner, LookPart part)
        {
            Owner = owner;
            Part = part;
        }

        public PlayerId Owner { get; }
        public LookPart Part { get; }
    }

    /// <summary>Un joueur a ouvert une caisse ou utilisé un code.</summary>
    public readonly struct BonusReceived
    {
        public BonusReceived(PlayerId owner, BonusGift gift)
        {
            Owner = owner;
            Gift = gift;
        }

        public PlayerId Owner { get; }
        public BonusGift Gift { get; }
    }

    /// <summary>Quelqu'un monte dans le véhicule de ce joueur, ou en descend.</summary>
    public readonly struct RideChanged
    {
        public RideChanged(PlayerId owner) => Owner = owner;
        public PlayerId Owner { get; }
    }

    /// <summary>Ce joueur a changé ce que les autres peuvent faire chez lui.</summary>
    public readonly struct AccessChanged
    {
        public AccessChanged(PlayerId owner) => Owner = owner;
        public PlayerId Owner { get; }
    }

    public readonly struct StyleChanged
    {
        public StyleChanged(PlayerId owner, StyleTarget target)
        {
            Owner = owner;
            Target = target;
        }

        public PlayerId Owner { get; }
        public StyleTarget Target { get; }
    }

    public readonly struct EnergyChanged
    {
        public EnergyChanged(PlayerId owner, EnergyChange change)
        {
            Owner = owner;
            Change = change;
        }

        public PlayerId Owner { get; }
        public EnergyChange Change { get; }
    }

    public readonly struct HardwareChanged
    {
        public HardwareChanged(PlayerId owner, HardwareChange change, IReadOnlyHardwareItem item, PlayerId? by = null)
        {
            Owner = owner;
            By = by ?? owner;
            Change = change;
            Item = item;
        }

        public PlayerId Owner { get; }

        /// <summary>Joueur qui a fait le geste : le propriétaire, ou un ami qui l'aide.</summary>
        public PlayerId By { get; }
        public HardwareChange Change { get; }

        /// <summary>Objet concerné, ou null (câble, mise en marche, déménagement).</summary>
        public IReadOnlyHardwareItem Item { get; }
    }
}
