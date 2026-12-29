using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// Contenu d'un fichier de sauvegarde. Des champs simples, pour rester lisible par toutes les versions
    /// suivantes : on peut ajouter un champ, jamais en changer le sens.
    /// </summary>
    [Serializable]
    public sealed class PlayerSave
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public long moneyCents;
        public List<DeviceSave> devices = new List<DeviceSave>();
        public HardwareSave hardware = new HardwareSave();
        public long experience;
        public LabSave lab = new LabSave();
        public EnergySave energy = new EnergySave();
        public int premises;
        /// <summary>Plan des logements : 0 avant la version 0.25.0, où les chalets ont été agrandis.</summary>
        public int plan;
        public const int CurrentPlan = 1;
        public WorldSave world = new WorldSave();
        public ClientsSave clients = new ClientsSave();
        public StyleSave style = new StyleSave();
        public AvatarSave avatar = new AvatarSave();
        public GarageSave garage = new GarageSave();
        public BonusSave bonus = new BonusSave();
        /// <summary>Numéro de son PC jojolebg35120, ou 0.</summary>
        public int jojo;
        /// <summary>Numéros de ses autres PC exclusifs.</summary>
        public List<EditionSave> editions = new List<EditionSave>();
        public bool admin;
        public PetsSave pets = new PetsSave();
        public OrdersSave orders = new OrdersSave();
        public MarketSave market = new MarketSave();
        public StaffSave staff = new StaffSave();
        public ShowcasesSave showcases = new ShowcasesSave();
    }

    /// <summary>Exemplaire numéroté d'un PC exclusif.</summary>
    [Serializable]
    public sealed class EditionSave
    {
        public string id;
        public int number;
    }

    /// <summary>Vitrines du menuisier. Vide dans les parties d'avant la version 0.18.0.</summary>
    [Serializable]
    public sealed class ShowcasesSave
    {
        public List<ShowcaseSave> installed = new List<ShowcaseSave>();
        /// <summary>Vitrine en cours de pose : une seule, ou aucune.</summary>
        public List<ShowcaseSave> job = new List<ShowcaseSave>();
        public double jobSeconds;
    }

    [Serializable]
    public sealed class ShowcaseSave
    {
        public string id;
        public int finish, light, back;
    }

    /// <summary>Équipe et atelier. Vide dans les parties d'avant la version 0.18.0.</summary>
    [Serializable]
    public sealed class StaffSave
    {
        public bool takesOrders;
        public int sold;
        public long profitCents;
        public List<EmployeeSave> team = new List<EmployeeSave>();
        public List<JobSave> jobs = new List<JobSave>();
    }

    [Serializable]
    public sealed class EmployeeSave
    {
        public string id;
        public int done;
    }

    [Serializable]
    public sealed class JobSave
    {
        public string customer;
        public int stage;
        public string employee = "";
        public string builder = "";
        public double secondsLeft;
        public int compute;
        public long rewardCents;
    }

    /// <summary>Annonces d'occasion. « random » vaut 0 dans les parties d'avant la version 0.16.0.</summary>
    [Serializable]
    public sealed class MarketSave
    {
        public long random;
        public int sold;
        public int lastOffer;
        public List<ListingSave> listings = new List<ListingSave>();
    }

    [Serializable]
    public sealed class ListingSave
    {
        public int computer;
        public int asking;
        public int views;
        public double nextBuyer;
        public double nextView;
        public List<OfferSave> offers = new List<OfferSave>();
    }

    [Serializable]
    public sealed class OfferSave
    {
        public int id;
        public int buyer;
        public long cents;
        public double secondsLeft;
        public bool isFinal;
    }

    /// <summary>PC à livrer. « random » vaut 0 dans les parties d'avant la version 0.14.0.</summary>
    [Serializable]
    public sealed class OrdersSave
    {
        public long random;
        public double refill;
        public int delivered;
        /// <summary>Avis : leur nombre et leur somme, sur 5. Puis la tournée en cours.</summary>
        public int reviews;
        public double stars;
        public int streak;
        public double streakLeft;
        public List<OrderSave> orders = new List<OrderSave>();
    }

    [Serializable]
    public sealed class OrderSave
    {
        public string customer;
        public int compute;
        public int memory;
        public long rewardCents;
        public bool accepted;
        public double secondsLeft;
        /// <summary>Câbles déjà branchés chez le client, puis temps avant la fin du démarrage.</summary>
        public int cables;
        public double boot;
    }

    [Serializable]
    public sealed class PetsSave
    {
        public List<string> owned = new List<string>();
        /// <summary>Animal qui suit le joueur, ou vide.</summary>
        public string current = "";
    }

    [Serializable]
    public sealed class BonusSave
    {
        public double crateSeconds;
        public double boostSeconds;
        public bool statue;
        public List<string> codes = new List<string>();
        public long random;
    }

    [Serializable]
    public sealed class AvatarSave
    {
        public List<string> owned = new List<string>();
        public List<string> current = new List<string>();
    }

    [Serializable]
    public sealed class GarageSave
    {
        public List<VehicleSave> vehicles = new List<VehicleSave>();
        /// <summary>Véhicule sorti, ou vide.</summary>
        public string current = "";
    }

    [Serializable]
    public sealed class VehicleSave
    {
        public string id;
        public int engine;
        public int tyres;
        public List<string> owned = new List<string>();
        public List<string> current = new List<string>();
    }

    /// <summary>Clients et contrat en cours. « random » vaut 0 dans les parties d'avant la version 0.9.0.</summary>
    [Serializable]
    public sealed class ClientsSave
    {
        public long random;
        public double refill;
        public int trust;
        public int delivered;
        public List<ContractSave> offers = new List<ContractSave>();
        public bool hasContract;
        public ContractSave contract = new ContractSave();
        public double workDone;
        public double secondsLeft;
    }

    [Serializable]
    public sealed class ContractSave
    {
        public string client;
        public double work;
        public long rewardCents;
        public double delay;
        /// <summary>Temps avant que la demande ne reparte.</summary>
        public double secondsLeft;
    }

    [Serializable]
    public sealed class StyleSave
    {
        public List<string> owned = new List<string>();
        public List<string> current = new List<string>();
    }

    /// <summary>L'heure et la météo. « day » vaut 0 dans les parties d'avant la version 0.8.0.</summary>
    [Serializable]
    public sealed class WorldSave
    {
        public int day;
        public double hour;
        public int weather;
        public double weatherHoursLeft;
        public long random;
    }

    [Serializable]
    public sealed class DeviceSave
    {
        public string id;
        public bool isOn;
    }

    [Serializable]
    public sealed class HardwareSave
    {
        public List<ItemSave> items = new List<ItemSave>();
        public List<ComputerSave> computers = new List<ComputerSave>();
        public bool hasBuilt;
        /// <summary>0 : avant la version 0.5.0, PC sur un établi. 1 : avant la 0.6.0, un seul PC.</summary>
        public int format;
        public List<EmptyBoxSave> emptyBoxes = new List<EmptyBoxSave>();
        public List<DevicePlaceSave> devices = new List<DevicePlaceSave>();

        // Lus seulement dans les parties d'avant la 0.6.0, où l'on n'avait qu'un PC.
        public int cables;
        public bool running;
        public PlacementSave computer = new PlacementSave();
        public bool computerCarried;
        public string powerSocket;
        public string networkSocket;
    }

    [Serializable]
    public sealed class ComputerSave
    {
        public int cables;
        public bool running;
        public bool carried;
        /// <summary>Vrai s'il est dans le véhicule.</summary>
        public bool loaded;
        /// <summary>Client chez qui il est posé, ou vide.</summary>
        public string customer;
        public PlacementSave at = new PlacementSave();
        public string powerSocket;
        public string networkSocket;
        public double temperature;
        /// <summary>Affichage et couleur de l'écran du watercooling.</summary>
        public int screen;
        public int screenTint;
        /// <summary>Secoué pendant le transport, de 0 à 1.</summary>
        public double wear;
    }

    [Serializable]
    public sealed class ItemSave
    {
        public string product;
        public int place;
        public int slot;
        public double secondsLeft;
        /// <summary>Rang du PC où la pièce est montée.</summary>
        public int computer;
        /// <summary>Multiprise posée : son numéro, et sa prise murale.</summary>
        public int strip;
        public string wall;
        public PlacementSave at = new PlacementSave();
    }

    [Serializable]
    public sealed class EmptyBoxSave
    {
        public int content;
        public bool large;
        public bool carried;
        public PlacementSave at = new PlacementSave();
    }

    /// <summary>Appareil que le joueur a changé de place.</summary>
    [Serializable]
    public sealed class DevicePlaceSave
    {
        public string id;
        public PlacementSave at = new PlacementSave();
    }

    [Serializable]
    public sealed class PlacementSave
    {
        public double x;
        public double y;
        public double z;
        public double yaw;
    }

    [Serializable]
    public sealed class EnergySave
    {
        public int plan;
        public bool fan;
        public bool airConditioner;
        public bool secondAirConditioner;
        public bool thirdAirConditioner;
        public int extraSockets;

        /// <summary>Rangs des prises ajoutées. Vide avant la 0.24 : elles étaient alors posées dans l'ordre.</summary>
        public List<int> sockets = new List<int>();
        public int jobStorey;
        /// <summary>Travaux en cours : 0 aucun, 1 puissance, 2 prise.</summary>
        public int job;
        public double jobSeconds;
        public double room;
        public double dueCents;
        public double sinceBill;
    }

    [Serializable]
    public sealed class LabSave
    {
        public bool hasModel;
        public ModelSave model = new ModelSave();
        public bool isTraining;
        public bool isReady;
        public int data;
        public double workDone;

        /// <summary>Lu seulement dans les parties d'avant la 0.5.0, où l'on avait plusieurs IA.</summary>
        public List<ModelSave> models = new List<ModelSave>();
    }

    [Serializable]
    public sealed class ModelSave
    {
        public string name;
        public int kind;
        public int version;
        public long earnedCents;

        /// <summary>Forme, regard, couleur, aura, caractère. Vide avant la 0.19.</summary>
        public int[] look = new int[0];

        /// <summary>Parties d'avant la 0.5.0.</summary>
        public int size;
    }
}
