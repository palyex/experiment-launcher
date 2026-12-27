using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Fait apparaître et disparaître ce qui est posé dans le local, d'après l'état de la partie.</summary>
    public sealed class RoomItemsView : HardwareInteractable
    {
        [SerializeField] private RoomItemView prefab;
        [SerializeField] private LayerMask surfaces = ~(1 << 2);

        // Un même objet change de clé quand il change d'état : un carton ouvert n'est plus le même objet.
        private readonly Dictionary<(int Id, ItemPlace Place), RoomItemView> _views = new Dictionary<(int, ItemPlace), RoomItemView>();

        public override bool IsAvailable => false;
        public override string ActionText => "";
        public override void Interact(IGameGateway gateway) { }

        public override void Refresh()
        {
            var wanted = new HashSet<(int, ItemPlace)>();
            bool changed = false;
            foreach (IReadOnlyHardwareItem item in Hardware.Items.Where(item => item.Place == ItemPlace.Boxed || item.Place == ItemPlace.Loose))
                changed |= Keep(wanted, (item.Id, item.Place), item, null);
            foreach (IReadOnlyEmptyBox box in Hardware.EmptyBoxes.Where(box => !box.IsCarried))
                changed |= Keep(wanted, (box.Id, ItemPlace.InTransit), null, box);
            foreach ((int, ItemPlace) key in _views.Keys.Where(key => !wanted.Contains(key)).ToArray())
            {
                _views[key].gameObject.SetActive(false);
                Destroy(_views[key].gameObject);
                _views.Remove(key);
                changed = true;
            }
            if (!changed) return;
            Physics.SyncTransforms();
            foreach (RoomItemView view in _views.Values.OrderBy(view => view.transform.position.y)) view.Settle(surfaces);
        }

        private bool Keep(HashSet<(int, ItemPlace)> wanted, (int, ItemPlace) key, IReadOnlyHardwareItem item, IReadOnlyEmptyBox box)
        {
            wanted.Add(key);
            if (_views.ContainsKey(key)) return false;
            RoomItemView view = Instantiate(prefab, transform, false);
            view.gameObject.SetActive(true);
            view.Bind(Context);
            view.Show(item, box);
            _views.Add(key, view);
            return true;
        }
    }
}
