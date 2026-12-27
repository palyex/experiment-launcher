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
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public long moneyCents;
        public List<DeviceSave> devices = new List<DeviceSave>();
        public HardwareSave hardware = new HardwareSave();
        public long experience;
        public LabSave lab = new LabSave();
        public EnergySave energy = new EnergySave();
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
        public int cables;
        public bool running;
        public bool hasBuilt;
        /// <summary>0 : avant la version 0.5.0, quand le PC se montait sur un établi.</summary>
        public int format;
        public PlacementSave computer = new PlacementSave();
        public bool computerCarried;
        public string powerSocket;
        public string networkSocket;
        public List<EmptyBoxSave> emptyBoxes = new List<EmptyBoxSave>();
    }

    [Serializable]
    public sealed class ItemSave
    {
        public string product;
        public int place;
        public int slot;
        public double secondsLeft;
        public PlacementSave at = new PlacementSave();
    }

    [Serializable]
    public sealed class EmptyBoxSave
    {
        public int content;
        public bool carried;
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
        public double room;
        public double computer;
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

        /// <summary>Parties d'avant la 0.5.0.</summary>
        public int size;
    }
}
