namespace AIIndustry.Core
{
    /// <summary>Raison pour laquelle une commande est refusée. L'interface la traduit en texte.</summary>
    public enum RejectionReason
    {
        None = 0,
        UnknownPlayer,
        UnknownDevice,
        NotAllowed,
        NoPower,
        NotEnoughMoney,
        InvalidAmount,

        // Achats et transport
        UnknownProduct,
        UnknownItem,
        TooManyParcels,
        HandsEmpty,
        StorageFull,
        HandsFull,
        NothingToThrow,
        OutsideSpace,
        TooManyComputers,

        // Montage impossible
        ComputerRunning,
        SlotTaken,
        BlockedByAnotherPart,
        MotherboardTooLarge,
        WrongSocket,
        WrongMemory,
        CardTooLong,
        NothingToConnect,

        // Pièce manquante : pour monter la suivante ou pour démarrer
        MissingCase,
        MissingMotherboard,
        MissingProcessor,
        MissingCooler,
        MissingMemory,
        MissingStorage,
        MissingPowerSupply,

        // La machine est complète mais refuse de démarrer
        NoDisplay,
        CoolerTooWeak,
        PowerSupplyTooWeak,
        CableMissing,
        MissingPowerCord,
        MissingNetworkCable,
        CordUnplugged,
        NoSocketInReach,
        SocketTaken,
        /// <summary>Un câble électrique n'entre pas dans la box internet, et inversement.</summary>
        WrongCable,

        // Progression
        LevelTooLow,
        PremisesMissing,
        LargestPremises,

        // Atelier IA
        InvalidName,
        TrainingInProgress,
        NothingToCancel,
        NothingToTest,
        NoComputerRunning,
        NotEnoughAiMemory,
        UnknownModel,

        // Énergie
        HighestPlan,
        ElectricianBusy,
        NoRoomForSocket,
        AlreadyOwned,

        // Clients
        UnknownOffer,
        ContractInProgress,
        NoContract,

        // Véhicules
        UnknownVehicle,

        // Bonus
        CrateNotReady,
        UnknownCode,
        CodeAlreadyUsed,

        // Serveurs
        /// <summary>Trop lourd pour les bras.</summary>
        NeedsForklift,
        NoForklift,
        ForkliftLoaded,
        /// <summary>Pièce de PC dans une baie, ou l'inverse.</summary>
        WrongMachineKind,
        DockFull,
        GroundFloorOnly,
        AiTooSmall,

        // Régions et livraisons
        RegionMissing,
        LastRegion,
        NoVehicleOut,
        VehicleFull,
        VehicleLoaded,
        /// <summary>Le PC n'a pas la puissance ou la mémoire demandée.</summary>
        OrderTooWeak,

        // Vente d'occasion
        TooManyListings,

        // Atelier et équipe
        NoWorkshop,
        UnknownEmployee,
        TeamFull,
        EmployeeBusy,
        /// <summary>Il faut un monteur et un livreur.</summary>
        TeamIncomplete,

        // Vitrines
        UnknownShowcase,
        CarpenterBusy,

        // Multiprises
        /// <summary>Un PC est branché dessus : on ne la déplace pas.</summary>
        StripInUse,
        /// <summary>Une multiprise se pose, elle ne se monte pas dans un PC.</summary>
        StripIsNotAPart,

        // À plusieurs
        /// <summary>Le propriétaire ne l'a pas autorisé dans son application Accès.</summary>
        NoAccess,
        SeatTaken,
        /// <summary>Un autre joueur s'en occupe en ce moment.</summary>
        InOtherHands,

        /// <summary>PC de série limitée : il reste entier et reste au joueur.</summary>
        SealedEdition,

        /// <summary>Ce client n'a la place que pour un mini PC.</summary>
        MiniOnly,
        /// <summary>Réservé à ceux qui ont le panneau admin.</summary>
        NotAdmin,

        // Installation chez un client
        /// <summary>Ce client veut que le PC soit installé chez lui.</summary>
        InstallFirst,
        AlreadyConnected,
        CablesMissing,
        /// <summary>Le PC est déjà chez lui : on finit ce que l'on a commencé.</summary>
        BeingInstalled
    }

    /// <summary>Résultat d'une commande : acceptée, ou refusée avec une raison.</summary>
    public readonly struct CommandResult
    {
        private CommandResult(RejectionReason reason) => Reason = reason;

        public RejectionReason Reason { get; }
        public bool IsAccepted => Reason == RejectionReason.None;

        public static CommandResult Accepted => new CommandResult(RejectionReason.None);
        public static CommandResult Rejected(RejectionReason reason) => new CommandResult(reason);
    }
}
