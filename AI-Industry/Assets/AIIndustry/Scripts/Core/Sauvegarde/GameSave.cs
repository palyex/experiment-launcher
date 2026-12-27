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
    }

    [Serializable]
    public sealed class ItemSave
    {
        public string product;
        public int place;
        public int slot;
        public double secondsLeft;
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
        public List<ModelSave> models = new List<ModelSave>();
        public bool isTraining;
        public ModelSave training = new ModelSave();
        public double workDone;
    }

    [Serializable]
    public sealed class ModelSave
    {
        public string name;
        public int kind;
        public int size;
        public int data;
        public int quality;
        public bool published;
        public double age;
        public long earnedCents;
    }
}
