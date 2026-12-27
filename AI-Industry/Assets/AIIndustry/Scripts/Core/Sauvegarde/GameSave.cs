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
    }

    [Serializable]
    public sealed class ItemSave
    {
        public string product;
        public int place;
        public int slot;
        public double secondsLeft;
    }
}
