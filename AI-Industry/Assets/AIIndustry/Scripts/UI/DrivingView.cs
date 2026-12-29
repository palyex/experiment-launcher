using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Au volant : compteur de vitesse et touches. Sur le chariot élévateur, ce que ses fourches peuvent faire.</summary>
    internal sealed class DrivingView
    {
        private readonly VehicleDriver _driver;
        private readonly VisualElement _hud;
        private readonly VisualElement _dial;
        private readonly Label _speed;
        private readonly VisualElement _keys;
        private readonly PlayerInputReader _input;
        private int _shown = -1;
        private string _act;

        public DrivingView(VisualElement root, LocalGame game)
        {
            _driver = game.Player.Driver;
            _hud = root.Q("hud");
            VisualElement panel = root.Q("conduite");
            VisualElement dial = panel.Box("conduite__compteur");
            dial.pickingMode = PickingMode.Ignore;
            _speed = dial.Text("0", "conduite__vitesse").Named("conduite-vitesse");
            dial.Text("km/h", "conduite__unite");
            _dial = dial;
            _keys = panel.Box("conduite__touches");
            _keys.pickingMode = PickingMode.Ignore;
            _input = game.Player.Input;
            _driver.Changed += Refresh;
            _speed.schedule.Execute(ShowSpeed).Every(80);
            Refresh();
        }

        public void Dispose() => _driver.Changed -= Refresh;

        private void Refresh()
        {
            _hud.EnableInClassList("hud--conduite", _driver.IsDriving);
            _dial.Show(_driver.Vehicle != null && !_driver.IsInside); // de l'intérieur, on lit le tableau de bord ; la vitesse d'un chariot élévateur n'intéresse personne
            _act = null;
            ShowKeys();
        }

        private void ShowKeys()
        {
            _keys.Clear();
            if (_driver.IsPassenger)
            {
                if (_driver.CanLookInside) Key(_input.ViewKeyName, _driver.IsInside ? "vue extérieure" : "vue du passager");
                Key(_input.InteractKeyName, "descendre");
                return;
            }
            Key(_input.MoveKeyNames, "conduire");
            if (_driver.Ride is ForkliftView)
            {
                if (_act != null) Key(_input.InteractKeyName, _act);
                Key(_input.SecondaryKeyName, "descendre");
                return;
            }
            Key("Espace", _driver.Vehicle != null && _driver.Vehicle.IsBoat ? "ralentir" : "frein à main");
            Key(_input.SecondaryKeyName, "klaxon");
            if (_driver.CanLookInside) Key(_input.ViewKeyName, _driver.IsInside ? "vue extérieure" : "vue du conducteur");
            Key(_input.InteractKeyName, "descendre");
        }

        private void Key(string key, string action)
        {
            _keys.Text(key, "touche");
            _keys.Text(action, "conduite__action");
        }

        private void ShowSpeed()
        {
            if (!_driver.IsDriving) return;
            if (_driver.Ride is ForkliftView forklift && forklift.ActText != _act)
            {
                _act = forklift.ActText;
                ShowKeys();
            }
            int speed = Mathf.RoundToInt(Mathf.Abs(_driver.Ride.Speed) * 3.6f);
            if (speed == _shown) return;
            _shown = speed;
            _speed.text = speed.ToString();
        }
    }
}
