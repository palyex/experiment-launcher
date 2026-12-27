using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Personnages des amis : chacun n'est visible que s'il se trouve dans la même rue que le joueur.</summary>
    public sealed class FriendsView : MonoBehaviour
    {
        [SerializeField] private FriendView prefab;

        private readonly List<FriendView> _friends = new List<FriendView>();
        private Multiplayer _shared;
        private IGameGateway _gateway;

        public IReadOnlyList<FriendView> Friends => _friends;

        public void Initialize(Multiplayer shared, IGameGateway gateway)
        {
            _shared = shared;
            _gateway = gateway;
            shared.PlayersChanged += Refresh;
            Refresh();
        }

        public FriendView Find(PlayerId id) => _friends.Find(friend => friend.Id == id);

        private void OnDestroy()
        {
            if (_shared != null) _shared.PlayersChanged -= Refresh;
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
            foreach (FriendView friend in _friends)
            {
                bool isHere = _shared.TryGetPose(friend.Id, out PlayerPose pose) && pose.Street == _shared.Street;
                if (isHere) friend.MoveTo(pose);
                friend.SetVisible(isHere);
            }
        }
    }
}
