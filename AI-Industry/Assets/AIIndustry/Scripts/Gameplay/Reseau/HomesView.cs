using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Les bases des joueurs dans la rue commune : trois terrains de chaque côté, qui se font face.
    /// Seul ou à plusieurs, déménager remplace le bâtiment du joueur sur son terrain ; les autres terrains ont une maison du quartier.
    /// </summary>
    public sealed class HomesView : MonoBehaviour
    {
        private const float Side = 14f, Across = -26.8f;

        /// <summary>Là où attend la base d'un joueur parti dans une autre région : ses machines y tournent toujours, mais personne ne la voit.</summary>
        private static readonly Vector3 Elsewhere = new Vector3(0f, 0f, -3000f);

        [Tooltip("Prefabs des bâtiments, du plus petit au plus grand.")]
        [SerializeField] private PlayerSpaceView[] prefabs = Array.Empty<PlayerSpaceView>();

        private readonly Dictionary<PlayerId, PlayerSpaceView> _homes = new Dictionary<PlayerId, PlayerSpaceView>();
        private Multiplayer _shared;
        private RegionView _region;
        private Action<PlayerId, PlayerSpaceView> _bind;
        private SkyView _sky;

        /// <summary>Terrain n° « plot » : 0 et 1 au milieu de la rue, face à face, puis à gauche, puis à droite.</summary>
        public static Vector3 PlotPosition(int plot) => new Vector3(plot < 2 ? 0f : plot < 4 ? -Side : Side, 0f, plot % 2 == 0 ? 0f : Across);
        public static float PlotYaw(int plot) => plot % 2 == 0 ? 0f : 180f;

        /// <summary>Choisit la carte. Les bases d'une autre région ne sont pas montrées.</summary>
        public void Settle(RegionView region) => _region = region;

        private bool IsHere(Premises premises) => RegionCatalog.Of(premises).Region == _region.Region;

        /// <summary>En solo, de passage dans une autre région : le local du joueur l'attend chez lui. Celui de la scène est figé sur son terrain, on en prend donc un autre.</summary>
        public PlayerSpaceView BuildAway(IReadOnlyPlayerProfile profile)
        {
            foreach (GameObject house in _region.FreeHouses) house.SetActive(true);
            return Raise(profile.Progress.Premises, Elsewhere, 0f);
        }

        /// <summary>En solo : le local du joueur sur le premier terrain, des voisins sur les autres.</summary>
        public void ShowAlone(PlayerSpaceView home)
        {
            home.PlaceOn(PlotPosition(0), PlotYaw(0));
            home.SetOccupied(true);
            for (int i = 0; i < _region.FreeHouses.Length; i++) _region.FreeHouses[i].SetActive(i != 0);
        }

        /// <summary>Construit la base du joueur sur son terrain, sans la relier : c'est GameBootstrap qui s'en charge.</summary>
        public PlayerSpaceView BuildOwn(Multiplayer shared, IReadOnlyPlayerProfile profile)
        {
            _shared = shared;
            if (IsHere(profile.Progress.Premises)) return Build(shared.LocalPlayer, profile.Progress.Premises);
            ShowFreeHouses();
            return Raise(profile.Progress.Premises, Elsewhere, 0f);
        }

        /// <summary>Ajoute les bases des autres joueurs, puis suit les arrivées et les départs.</summary>
        /// <param name="bind">Relie la base d'un autre joueur à la partie.</param>
        public void ShowOthers(SkyView sky, Action<PlayerId, PlayerSpaceView> bind)
        {
            _sky = sky;
            _bind = bind;
            _shared.PlayersChanged += Refresh;
            Refresh();
        }

        public PlayerSpaceView Find(PlayerId id) => _homes.TryGetValue(id, out PlayerSpaceView home) ? home : null;

        /// <summary>Joueur dont la base contient ce point.</summary>
        public bool TryFindAt(Vector3 point, out PlayerId owner)
        {
            foreach (KeyValuePair<PlayerId, PlayerSpaceView> entry in _homes)
                if (entry.Value.Contains(point))
                {
                    owner = entry.Key;
                    return true;
                }
            owner = default;
            return false;
        }

        /// <summary>Un voisin a déménagé : son nouveau bâtiment remplace l'ancien.</summary>
        public void Rebuild(PlayerId id)
        {
            Remove(id);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_shared != null) _shared.PlayersChanged -= Refresh;
        }

        private void Refresh()
        {
            foreach (PlayerId gone in _homes.Keys.Where(id => !_shared.Game.Has(id)).ToArray()) Remove(gone);
            foreach (PlayerId id in _shared.Game.Players)
            {
                if (_homes.ContainsKey(id) || !_shared.Game.Session.TryGetPlayer(id, out PlayerProfile profile) || !IsHere(profile.Progress.Premises)) continue;
                PlayerSpaceView home = Build(id, profile.Progress.Premises);
                _bind(id, home);
                _sky.Adopt(home);
            }
            ShowFreeHouses();
        }

        private PlayerSpaceView Build(PlayerId id, Premises premises)
        {
            int plot = _shared.Game.PlotOf(id);
            PlayerSpaceView home = Raise(premises, PlotPosition(plot), PlotYaw(plot));
            home.name = "Base " + id.Value;
            _homes[id] = home;
            ShowFreeHouses();
            return home;
        }

        private PlayerSpaceView Raise(Premises premises, Vector3 place, float yaw)
        {
            PlayerSpaceView home = Instantiate(prefabs.First(item => item.Premises == premises), transform);
            home.PlaceOn(place, yaw);
            home.SetOccupied(true);
            home.CreateSite(); // mesure ses prises et ses limites
            return home;
        }

        private void Remove(PlayerId id)
        {
            if (!_homes.TryGetValue(id, out PlayerSpaceView home)) return;
            _homes.Remove(id);
            _sky.Forget(home);
            home.gameObject.SetActive(false); // Destroy n'agit qu'à la fin de l'image
            Destroy(home.gameObject);
        }

        private void ShowFreeHouses()
        {
            for (int i = 0; i < _region.FreeHouses.Length; i++) _region.FreeHouses[i].SetActive(!_homes.Keys.Any(id => _shared.Game.PlotOf(id) == i));
        }
    }
}
