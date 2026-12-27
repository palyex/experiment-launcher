using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Nom de chaque ami au-dessus de sa tête. Il disparaît derrière un mur.</summary>
    internal sealed class FriendNamesView
    {
        private const float MaxDistance = 28f;

        private readonly LocalGame _game;
        private readonly VisualElement _container;
        private readonly Dictionary<FriendView, Label> _names = new Dictionary<FriendView, Label>();

        public FriendNamesView(VisualElement root, LocalGame game)
        {
            _game = game;
            _container = root.Q("noms");
        }

        public void Refresh()
        {
            if (_game.Friends == null || Multiplayer.Current == null) return;
            foreach (FriendView gone in _names.Keys.Where(friend => !_game.Friends.Friends.Contains(friend)).ToArray())
            {
                _names[gone].RemoveFromHierarchy();
                _names.Remove(gone);
            }
            Camera camera = _game.Player.ViewCamera;
            foreach (FriendView friend in _game.Friends.Friends)
            {
                if (!_names.TryGetValue(friend, out Label name))
                    _names[friend] = name = _container.Text(Multiplayer.Current.Game.NameOf(friend.Id), "nom-ami joueur--" + friend.Rank);
                Vector3 point = friend.NamePoint, seen = camera.WorldToViewportPoint(point);
                bool visible = friend.IsVisible && seen.z > 0.3f && seen.z < MaxDistance && !Physics.Linecast(camera.transform.position, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                name.Show(visible);
                if (!visible) continue;
                Vector2 place = RuntimePanelUtils.CameraTransformWorldToPanel(_container.panel, point, camera);
                name.style.left = place.x;
                name.style.top = place.y;
            }
        }
    }
}
