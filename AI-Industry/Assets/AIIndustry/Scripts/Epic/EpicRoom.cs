using System;
using AIIndustry.Core;
using Epic.OnlineServices;
using Epic.OnlineServices.Lobby;

namespace AIIndustry.Epic
{
    /// <summary>Salon Epic où se trouve le joueur. Epic désigne lui-même un nouveau responsable quand le précédent s'en va.</summary>
    public sealed class EpicRoom : IOnlineRoom
    {
        private readonly EpicService _service;
        private readonly string _playerName;
        private ProductUserId _owner;
        private EpicTransport _transport;

        internal EpicRoom(EpicService service, string lobby, string code, string playerName)
        {
            _service = service;
            _playerName = playerName;
            LobbyId = lobby;
            Code = code;
            _owner = service.OwnerOf(lobby);
            IsOpen = _owner != null;
        }

        internal string LobbyId { get; }
        public string Code { get; }
        public bool IsOpen { get; private set; }
        public bool WasExpelled { get; private set; }
        public bool IsMine => _owner != null && Same(_owner, _service.Me);
        public int Relay { get; private set; }

        public ITransport CreateTransport()
        {
            _transport?.Dispose();
            string owner = _owner.ToString();
            string socket = "AII" + owner.Substring(Math.Max(0, owner.Length - 24));
            _transport = _service.CreateTransport(IsMine ? null : _owner, socket, user => _service.IsMember(LobbyId, user));
            return _transport;
        }

        public void Expel(int peer)
        {
            ProductUserId user = _transport?.UserOf(peer);
            if (user != null && IsMine) _service.Kick(LobbyId, user);
        }

        public void Dispose()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _transport?.Dispose();
            _service.Leave(this);
        }

        internal void OnMember(ProductUserId user, LobbyMemberStatus status)
        {
            switch (status)
            {
                case LobbyMemberStatus.Closed:
                    IsOpen = false;
                    break;
                case LobbyMemberStatus.Promoted:
                    SetOwner(user);
                    break;
                case LobbyMemberStatus.Left:
                case LobbyMemberStatus.Disconnected:
                    if (Same(user, _service.Me)) IsOpen = false;
                    else _transport?.OnMemberGone(user);
                    break;
                case LobbyMemberStatus.Kicked: // les autres reçoivent un adieu par la liaison
                    if (!Same(user, _service.Me)) break;
                    IsOpen = false;
                    WasExpelled = true;
                    break;
            }
        }

        /// <summary>Le salon a changé : l'annonce du nouveau responsable a pu se perdre.</summary>
        internal void Refresh() => SetOwner(_service.OwnerOf(LobbyId));

        private void SetOwner(ProductUserId owner)
        {
            if (owner == null || Same(owner, _owner)) return;
            _owner = owner;
            Relay++;
            if (IsMine) _service.Rename(LobbyId, _playerName);
        }

        private static bool Same(ProductUserId a, ProductUserId b) => a != null && b != null && a.ToString() == b.ToString();
    }
}
