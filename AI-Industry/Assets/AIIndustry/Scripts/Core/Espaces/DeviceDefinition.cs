using System;

namespace AIIndustry.Core
{
    /// <summary>Description fixe d'un appareil commutable (lampe, multiprise, ordinateur...).</summary>
    public sealed class DeviceDefinition
    {
        public DeviceDefinition(string id, string powerSourceId = null, bool startsOn = false, bool restartsWithPower = true, int watts = 0)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Un appareil doit avoir un identifiant.", nameof(id));
            Id = id;
            PowerSourceId = string.IsNullOrWhiteSpace(powerSourceId) ? null : powerSourceId;
            StartsOn = startsOn;
            RestartsWithPower = restartsWithPower;
            Watts = Math.Max(0, watts);
        }

        /// <summary>Identifiant unique dans l'espace du joueur.</summary>
        public string Id { get; }

        /// <summary>Appareil qui l'alimente, ou null s'il est relié directement au mur.</summary>
        public string PowerSourceId { get; }

        public bool StartsOn { get; }

        /// <summary>Une lampe se rallume quand le courant revient ; un ordinateur reste éteint.</summary>
        public bool RestartsWithPower { get; }

        /// <summary>Consommation quand il fonctionne.</summary>
        public int Watts { get; }
    }

    /// <summary>État d'un appareil à un instant donné.</summary>
    public readonly struct DeviceState
    {
        public DeviceState(bool isOn, bool isRunning)
        {
            IsOn = isOn;
            IsRunning = isRunning;
        }

        /// <summary>Position de l'interrupteur.</summary>
        public bool IsOn { get; }

        /// <summary>Allumé ET alimenté.</summary>
        public bool IsRunning { get; }
    }
}
