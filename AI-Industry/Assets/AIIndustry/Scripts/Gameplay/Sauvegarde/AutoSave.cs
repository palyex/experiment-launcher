using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Enregistre la partie peu après chaque changement, et à la fermeture du jeu.</summary>
    public sealed class AutoSave : MonoBehaviour
    {
        private const float DelaySeconds = 2f;

        private SaveStore _store;
        private Func<PlayerSave> _createSave;
        private IGameGateway _gateway;
        private NotificationChannel _notifications;
        private float _remaining;
        private bool _pending;
        private bool _failureShown;

        public void Initialize(SaveStore store, Func<PlayerSave> createSave, IGameGateway gateway, NotificationChannel notifications)
        {
            _store = store;
            _createSave = createSave;
            _gateway = gateway;
            _notifications = notifications;
            _gateway.MoneyChanged += OnMoneyChanged;
            _gateway.DeviceChanged += OnDeviceChanged;
            _gateway.HardwareChanged += OnHardwareChanged;
            _gateway.WeatherChanged += OnWeatherChanged;
            _gateway.ClientsChanged += OnClientsChanged;
            _gateway.MarketChanged += OnMarketChanged;
            _gateway.StaffChanged += OnStaffChanged;
            _gateway.ShowcaseChanged += OnShowcaseChanged;
            _gateway.StyleChanged += OnStyleChanged;
            _gateway.LookChanged += OnLookChanged;
        }

        /// <summary>Efface la partie enregistrée. Rien ne sera réécrit avant le prochain démarrage.</summary>
        public void Erase()
        {
            _store.Delete();
            enabled = _pending = false;
            Unsubscribe();
        }

        /// <summary>Enregistre tout de suite, avant de changer de local.</summary>
        public void SaveNow() => Save();

        private void Update()
        {
            if (!_pending) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) Save();
        }

        private void OnApplicationQuit() => OnDestroy();

        private void OnDestroy()
        {
            if (_pending) Save();
            Unsubscribe();
        }

        private void OnMoneyChanged(MoneyChanged change) => Schedule();
        private void OnDeviceChanged(DeviceChanged change) => Schedule();
        private void OnHardwareChanged(HardwareChanged change) => Schedule();
        private void OnWeatherChanged(Weather weather) => Schedule();
        private void OnClientsChanged(ClientsChanged change) => Schedule();
        private void OnMarketChanged(MarketChanged change) => Schedule();
        private void OnStaffChanged(StaffChanged change) => Schedule();
        private void OnShowcaseChanged(ShowcaseChanged change) => Schedule();
        private void OnStyleChanged(StyleChanged change) => Schedule();
        private void OnLookChanged(LookChanged change) => Schedule();

        // Le délai ne repart pas à chaque changement : une activité continue n'empêche jamais d'enregistrer.
        private void Schedule()
        {
            if (_pending) return;
            _pending = true;
            _remaining = DelaySeconds;
        }

        private void Save()
        {
            _pending = false;
            if (_store.Write(_createSave()) || _failureShown) return;
            _failureShown = true;
            _notifications.Post(_store.CanWrite
                ? "La partie n'a pas pu être enregistrée. Vérifiez l'espace libre sur votre disque."
                : "Cette partie vient d'une version plus récente du jeu. Rien ne sera enregistré : mettez le jeu à jour.");
        }

        private void Unsubscribe()
        {
            if (_gateway == null) return;
            _gateway.MoneyChanged -= OnMoneyChanged;
            _gateway.DeviceChanged -= OnDeviceChanged;
            _gateway.HardwareChanged -= OnHardwareChanged;
            _gateway.WeatherChanged -= OnWeatherChanged;
            _gateway.ClientsChanged -= OnClientsChanged;
            _gateway.MarketChanged -= OnMarketChanged;
            _gateway.StaffChanged -= OnStaffChanged;
            _gateway.ShowcaseChanged -= OnShowcaseChanged;
            _gateway.StyleChanged -= OnStyleChanged;
            _gateway.LookChanged -= OnLookChanged;
            _gateway = null;
        }
    }
}
