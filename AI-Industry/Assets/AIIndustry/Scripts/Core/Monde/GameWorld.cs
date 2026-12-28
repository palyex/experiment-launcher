using System;

namespace AIIndustry.Core
{
    public enum Weather { Clear, Cloudy, Overcast, Rain, Storm, Fog }

    /// <summary>L'heure et le temps qu'il fait, les mêmes pour tous les joueurs de la partie.</summary>
    public interface IReadOnlyWorld
    {
        /// <summary>Jour de la partie, à partir de 1.</summary>
        int Day { get; }

        /// <summary>Heure du jour, de 0 à 24 : 14,5 veut dire 14 h 30.</summary>
        double Hour { get; }
        bool IsNight { get; }
        Weather Weather { get; }

        /// <summary>Température dehors. Elle n'a pas d'effet sur vos locaux.</summary>
        double Temperature { get; }
    }

    /// <summary>
    /// Fait passer les heures et changer le temps. La suite des temps dépend d'une graine enregistrée avec la partie :
    /// en réseau, l'hôte n'aura que quelques nombres à envoyer.
    /// </summary>
    public sealed class GameWorld : IReadOnlyWorld
    {
        public const double Sunrise = 6, Sunset = 21;

        /// <summary>Durées réelles, en secondes. La nuit passe plus vite.</summary>
        public const double DaySeconds = 18 * 60, NightSeconds = 6 * 60;

        private const double FirstHour = 8, FirstWeatherHours = 5;

        private uint _random;
        private double _hoursLeft = FirstWeatherHours;

        public GameWorld(int seed) => _random = seed == 0 ? 1u : unchecked((uint)seed);

        public event Action<Weather> WeatherChanged;

        public int Day { get; private set; } = 1;
        public double Hour { get; private set; } = FirstHour;
        public Weather Weather { get; private set; }
        public bool IsNight => Hour < Sunrise || Hour >= Sunset;

        public double Temperature
        {
            get
            {
                double sun = Math.Cos((Hour - 15.5) / 24 * 2 * Math.PI);
                double drop = Weather == Weather.Clear ? 0 : Weather == Weather.Cloudy ? 1 : Weather == Weather.Storm ? 5 : 3.5;
                return 16.5 + sun * 6 - drop;
            }
        }

        internal void Advance(double seconds)
        {
            // Par petits pas : la vitesse change au lever et au coucher du soleil.
            while (seconds > 0)
            {
                double speed = IsNight ? (24 - Sunset + Sunrise) / NightSeconds : (Sunset - Sunrise) / DaySeconds;
                double next = Hour < Sunrise ? Sunrise : Hour < Sunset ? Sunset : 24;
                double step = Math.Min(seconds, (next - Hour) / speed);
                seconds -= step;
                bool reached = step * speed >= next - Hour - 1e-9;
                PassWeather(step * speed);
                Hour = reached ? next : Hour + step * speed;
                if (Hour < 24) continue;
                Hour = 0;
                Day++;
            }
        }

        /// <summary>Outil de test : avance de quelques heures d'un coup.</summary>
        internal void Skip(double hours)
        {
            PassWeather(hours);
            Hour += hours;
            while (Hour >= 24)
            {
                Hour -= 24;
                Day++;
            }
        }

        internal void SetWeather(Weather weather, double hours)
        {
            _hoursLeft = hours;
            if (Weather == weather) return;
            Weather = weather;
            WeatherChanged?.Invoke(weather);
        }

        private void PassWeather(double hours)
        {
            _hoursLeft -= hours;
            while (_hoursLeft <= 0)
            {
                double left = _hoursLeft;
                Weather next = Next();
                SetWeather(next, left + (next == Weather.Clear ? 5 : next == Weather.Storm || next == Weather.Fog ? 2 : 3) * (0.8 + 0.6 * Random()));
            }
        }

        /// <summary>Un ciel se couvre avant la pluie, et l'orage ne vient qu'après la pluie.</summary>
        private Weather Next()
        {
            double dice = Random();
            switch (Weather)
            {
                case Weather.Clear: return Hour >= 3 && Hour < 8 && dice < 0.35 ? Weather.Fog : dice < 0.85 ? Weather.Cloudy : Weather.Overcast;
                case Weather.Cloudy: return dice < 0.5 ? Weather.Clear : Weather.Overcast;
                case Weather.Overcast: return dice < 0.65 ? Weather.Rain : Weather.Cloudy;
                case Weather.Rain: return dice < 0.35 ? Weather.Storm : dice < 0.7 ? Weather.Cloudy : Weather.Overcast;
                case Weather.Storm: return Weather.Rain;
                default: return Weather.Clear;
            }
        }

        /// <summary>Suite de nombres identique sur toutes les machines, entre 0 et 1.</summary>
        private double Random()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / (uint.MaxValue + 1.0);
        }

        internal WorldSave CreateSave() => new WorldSave { day = Day, hour = Hour, weather = (int)Weather, weatherHoursLeft = _hoursLeft, random = _random };

        internal void Restore(WorldSave save)
        {
            if (save == null || save.day < 1) return; // partie d'avant la version 0.8.0
            Day = save.day;
            Hour = save.hour >= 0 && save.hour < 24 ? save.hour : FirstHour;
            Weather = Enum.IsDefined(typeof(Weather), save.weather) ? (Weather)save.weather : Weather.Clear;
            // Une valeur abîmée, très négative, ferait changer le temps sans fin.
            _hoursLeft = save.weatherHoursLeft >= 0 && save.weatherHoursLeft <= 24 ? save.weatherHoursLeft : FirstWeatherHours;
            _random = save.random == 0 ? 1u : unchecked((uint)save.random);
        }
    }
}
