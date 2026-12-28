using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Personnages des autres joueurs.</summary>
    public sealed class FriendsView : MonoBehaviour
    {
        [SerializeField] private FriendView prefab;

        private readonly List<FriendView> _friends = new List<FriendView>();
        private Multiplayer _shared;
        private VehiclesView _vehicles;
        private IGameGateway _gateway;

        public IReadOnlyList<FriendView> Friends => _friends;

        public void Initialize(Multiplayer shared, IGameGateway gateway, VehiclesView vehicles)
        {
            _vehicles = vehicles;
            gateway.LookChanged += OnLookChanged;
            _shared = shared;
            _gateway = gateway;
            shared.PlayersChanged += Refresh;
            Refresh();
        }

        public FriendView Find(PlayerId id) => _friends.Find(friend => friend.Id == id);

        private void OnDestroy()
        {
            if (_shared != null) _shared.PlayersChanged -= Refresh;
            if (_gateway != null) _gateway.LookChanged -= OnLookChanged;
        }

        private void OnLookChanged(LookChanged change)
        {
            if (change.Part == LookPart.Avatar && Find(change.Owner) is FriendView friend) friend.Dress();
        }

        private void Refresh()
        {
            foreach (FriendView gone in _friends.Where(friend => !_shared.Game.Has(friend.Id)).ToArray())
            {
                _friends.Remove(gone);
                Destroy(gone.gameObject);
            }
            foreach (PlayerId id in _shared.Game.Players)
            {
                if (id == _shared.LocalPlayer || Find(id) != null) continue;
                FriendView friend = Instantiate(prefab, transform);
                friend.name = "Ami " + id.Value;
                friend.Initialize(id, _gateway);
                _friends.Add(friend);
            }
        }

        private void Update()
        {
            if (_shared == null) return;
            if (!_gateway.TryGetProfile(_shared.LocalPlayer, out IReadOnlyPlayerProfile me)) return;
            foreach (FriendView friend in _friends)
            {
                bool isHere = _shared.TryGetPose(friend.Id, out PlayerPose pose) && _gateway.TryGetProfile(friend.Id, out IReadOnlyPlayerProfile profile) && HomesView.AreNeighbours(me, profile);
                if (isHere) friend.MoveTo(pose);
                friend.SetVisible(isHere);
                friend.Ride(isHere && pose.Vehicle is VehiclePose vehicle && vehicle.IsDriven ? _vehicles.Find(friend.Id) : null);
            }
        }
    }
}
