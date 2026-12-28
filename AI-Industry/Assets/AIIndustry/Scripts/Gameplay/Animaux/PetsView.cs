using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Animaux sortis avec leur maître. Chacun repasse là où son maître est passé : il ne traverse donc pas les murs.</summary>
    public sealed class PetsView : MonoBehaviour
    {
        private const float Follow = 1.25f, Lost = 14f, Step = 0.22f;

        private sealed class Companion
        {
            public PetView View;
            public readonly List<Vector3> Trail = new List<Vector3>();
            public float Speed;
        }

        [SerializeField] private PetLibrary library;

        private readonly Dictionary<PlayerId, Companion> _pets = new Dictionary<PlayerId, Companion>();
        private IGameGateway _gateway;
        private LocalGame _game;
        private Multiplayer _shared;

        public PetView Find(PlayerId id) => _pets.TryGetValue(id, out Companion pet) ? pet.View : null;

        public void Initialize(LocalGame game, Multiplayer shared)
        {
            _game = game;
            _gateway = game.Gateway;
            _shared = shared;
            _gateway.LookChanged += OnLookChanged;
            if (shared != null) shared.PlayersChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.LookChanged -= OnLookChanged;
            if (_shared != null) _shared.PlayersChanged -= Refresh;
        }

        private void OnLookChanged(LookChanged change)
        {
            if (change.Part == LookPart.Pet) Refresh();
        }

        private void Refresh()
        {
            PlayerId[] players = _shared != null ? _shared.Game.Players.ToArray() : new[] { _gateway.LocalPlayer };
            foreach (PlayerId id in _pets.Keys.ToArray())
                if (!players.Contains(id) || !_gateway.TryGetProfile(id, out IReadOnlyPlayerProfile profile) || profile.Pets.Current?.Id != _pets[id].View.PetId)
                {
                    Destroy(_pets[id].View.gameObject);
                    _pets.Remove(id);
                }
            foreach (PlayerId id in players)
            {
                if (_pets.ContainsKey(id) || !_gateway.TryGetProfile(id, out IReadOnlyPlayerProfile profile) || profile.Pets.Current == null) continue;
                PetView view = Instantiate(library.Find(profile.Pets.Current.Id), transform);
                view.name = $"Animal {id.Value}";
                view.gameObject.SetActive(false);
                view.Cheer();
                _pets[id] = new Companion { View = view };
            }
        }

        /// <summary>Là où marche le maître, ou null s'il conduit, ou si l'on ne sait pas où il est.</summary>
        private Transform Master(PlayerId id)
        {
            if (id == _gateway.LocalPlayer) return _game.IsAtTitle || _game.Player.Driver.Vehicle != null ? null : _game.Player.transform;
            FriendView friend = _game.Friends != null ? _game.Friends.Find(id) : null;
            return friend != null && friend.IsVisible && friend.Vehicle == null ? friend.transform : null;
        }

        private void LateUpdate()
        {
            if (_game == null || Time.deltaTime <= 0f) return;
            foreach (KeyValuePair<PlayerId, Companion> entry in _pets) Lead(entry.Value, Master(entry.Key), Mathf.Min(Time.deltaTime, 0.1f));
        }

        private static void Lead(Companion pet, Transform master, float seconds)
        {
            Transform view = pet.View.transform;
            if (master == null)
            {
                view.gameObject.SetActive(false);
                pet.Trail.Clear();
                return;
            }
            Vector3 at = master.position;
            if (!view.gameObject.activeSelf || (view.position - at).sqrMagnitude > Lost * Lost)
            {
                pet.Trail.Clear();
                view.gameObject.SetActive(true);
                view.SetPositionAndRotation(at + master.right * 0.7f, master.rotation);
                pet.Speed = 0f;
            }
            if (pet.Trail.Count == 0 || (pet.Trail[pet.Trail.Count - 1] - at).sqrMagnitude > Step * Step) pet.Trail.Add(at);

            // Ce qu'il lui reste à parcourir jusqu'à son maître, en suivant ses pas
            float left = 0f;
            Vector3 from = view.position;
            foreach (Vector3 point in pet.Trail)
            {
                left += Vector3.Distance(from, point);
                from = point;
            }
            float wanted = left < Follow ? 0f : Mathf.Min(7f, (left - Follow) * 2.6f + 0.35f);
            pet.Speed = Mathf.MoveTowards(pet.Speed, wanted, seconds * (wanted < pet.Speed ? 16f : 9f));
            float moved = pet.Speed * seconds;
            Vector3 position = view.position, start = position;
            while (moved > 0f && pet.Trail.Count > 0)
            {
                Vector3 next = pet.Trail[0];
                float gap = Vector3.Distance(position, next);
                if (gap > moved)
                {
                    position = Vector3.MoveTowards(position, next, moved);
                    break;
                }
                moved -= gap;
                position = next;
                pet.Trail.RemoveAt(0);
            }
            Vector3 heading = position - start;
            heading.y = 0f;
            Vector3 towards = at - position;
            towards.y = 0f;
            if (heading.sqrMagnitude < 1e-7f) heading = towards;
            view.position = position;
            if (heading.sqrMagnitude > 1e-7f) view.rotation = Quaternion.Slerp(view.rotation, Quaternion.LookRotation(heading), 1f - Mathf.Exp(-7f * seconds));
            pet.View.Animate(Vector3.Distance(start, position) / seconds, seconds);
        }
    }
}
