using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Compteur de vitesse et touches de conduite, affichés au volant.</summary>
    internal sealed class DrivingView
    {
        private readonly VehicleDriver _driver;
        private readonly VisualElement _hud;
        private readonly Label _speed;
        private int _shown = -1;

        public DrivingView(VisualElement root, LocalGame game)
        {
            _driver = game.Player.Driver;
            _hud = root.Q("hud");
            VisualElement panel = root.Q("conduite");
            VisualElement dial = panel.Box("conduite__compteur");
            dial.pickingMode = PickingMode.Ignore;
            _speed = dial.Text("0", "conduite__vitesse").Named("conduite-vitesse");
            dial.Text("km/h", "conduite__unite");
            VisualElement keys = panel.Box("conduite__touches");
            keys.pickingMode = PickingMode.Ignore;
            PlayerInputReader input = game.Player.Input;
            foreach ((string key, string action) in new[] { (input.MoveKeyNames, "conduire"), (input.JumpKeyName, "frein à main"), (input.SecondaryKeyName, "klaxon"), (input.InteractKeyName, "descendre") })
            {
                keys.Text(key, "touche");
                keys.Text(action, "conduite__action");
            }
            _driver.Changed += Refresh;
            _speed.schedule.Execute(ShowSpeed).Every(80);
            Refresh();
        }

        public void Dispose() => _driver.Changed -= Refresh;

        private void Refresh() => _hud.EnableInClassList("hud--conduite", _driver.IsDriving);

        private void ShowSpeed()
        {
            if (!_driver.IsDriving) return;
            int speed = Mathf.RoundToInt(Mathf.Abs(_driver.Vehicle.Speed) * 3.6f);
            if (speed == _shown) return;
            _shown = speed;
            _speed.text = speed.ToString();
        }
    }
}
