using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Carte : la région vue du ciel, avec le joueur, son véhicule, ses amis, les magasins et les clients à livrer.</summary>
    internal sealed class MapApp : DesktopApp
    {
        private const float ZoomStep = 1.35f, MaxZoom = 6f, FocusZoom = 2.6f;

        private readonly List<(VisualElement Marker, Transform Target)> _moving = new List<(VisualElement, Transform)>();
        private VisualElement _view;
        private VisualElement _plan;
        private VisualElement _markers;
        private VisualElement _me;
        private VisualElement _deliveries;
        private VisualElement _places;
        private VisualElement _travel;
        private Rect _area;
        /// <summary>Point de la région affiché au milieu, en x et z.</summary>
        private Vector2 _center;
        /// <summary>1 : la carte remplit juste la fenêtre.</summary>
        private float _zoom = 1.4f;
        private Vector2? _drag;

        public override string Id => "carte";
        public override string Title => "Carte";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(1420f, 880f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("carte");
            _area = Context.Game.Region.Map;
            _center = Flat(Context.Game.Player.transform.position);
            _view = body.Box("carte__vue").Named("carte-vue");
            _plan = _view.Box("carte__plan");
            _plan.pickingMode = PickingMode.Ignore;
            _plan.style.backgroundImage = Context.Art.Map(Context.Game.Region.Region);
            _markers = _plan.Box("carte__reperes");
            _markers.pickingMode = PickingMode.Ignore;
            _view.RegisterCallback<GeometryChangedEvent>(_ => Arrange());
            _view.RegisterCallback<WheelEvent>(evt => { Zoom(evt.delta.y < 0 ? 1.18f : 1 / 1.18f); evt.StopPropagation(); });
            _view.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target != _view) return;
                _drag = evt.localPosition;
                _view.CapturePointer(evt.pointerId);
            });
            _view.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_drag.HasValue) return;
                Vector2 moved = (Vector2)evt.localPosition - _drag.Value;
                _drag = evt.localPosition;
                _center += new Vector2(-moved.x, moved.y) / PixelsPerMeter;
                Arrange();
            });
            _view.RegisterCallback<PointerUpEvent>(evt =>
            {
                _drag = null;
                _view.ReleasePointer(evt.pointerId);
            });

            VisualElement tools = _view.Box("carte__outils");
            tools.IconButton("plus", "", "carte__outil", () => Zoom(ZoomStep)).Named("carte-plus").tooltip = "Zoomer";
            tools.IconButton("minus", "", "carte__outil", () => Zoom(1 / ZoomStep)).Named("carte-moins").tooltip = "Dézoomer";
            tools.IconButton("locate-fixed", "", "carte__outil carte__outil--moi", () => LookAt(Context.Game.Player.transform.position)).Named("carte-moi").tooltip = "Où suis-je ?";

            VisualElement side = body.Box("carte__cote");
            side.Text(RegionTexts.Name(Context.Game.Region.Region), "carte__region").Named("carte-region");
            side.Text("Cliquez sur un lieu pour le voir de près.", "carte__aide");
            ScrollView list = side.Scroll("carte__liste");
            _deliveries = list.Box("carte__groupe");
            _travel = list.Box("carte__groupe");
            _places = list.Box("carte__groupe");
        }

        public override void Refresh()
        {
            _markers.Clear();
            _moving.Clear();
            _deliveries.Clear();
            _places.Clear();
            _travel.Clear();
            LocalGame game = Context.Game;

            CustomerView[] waiting = game.Customers.Where(customer => customer.IsWaiting).ToArray();
            _deliveries.Show(waiting.Length > 0);
            if (waiting.Length > 0) _deliveries.Text("À livrer", "etiquette");
            _travel.Text("Voyage rapide", "etiquette");
            Region home = RegionCatalog.Of(Profile.Progress.Premises).Region;
            foreach (RegionDefinition region in RegionCatalog.All.Where(item => item.Region != game.Region.Region))
                Row(_travel, RegionTexts.Icon(region.Region), "Aller " + RegionTexts.To(region.Region), region.Region == home ? "Vous arrivez chez vous" : "Vous arrivez à pied", "voyage", () => game.TravelTo(region.Region)).Named("voyage-" + region.Region);
            _places.Text("Lieux", "etiquette");

            Place(_places, "house", "Chez vous", HardwareTexts.Name(Profile.Progress.Premises), "maison", game.Space.transform);
            foreach (RegionView.Place place in game.Region.Places) Place(_places, place.icon, place.name, null, "lieu", place.position);
            if (game.Vehicles.Mine != null) Place(_places, "car", "Votre véhicule", Profile.Garage.Out?.Definition.Name, "vehicule", game.Vehicles.Mine.transform);
            foreach (CustomerView customer in waiting)
            {
                IReadOnlyPcOrder order = Profile.Orders.Find(customer.CustomerId);
                Place(_deliveries, ClientText.IconOf(order.Customer), order.Customer.Name, order.Customer.Address, "client", customer.transform.position);
            }
            if (game.Friends != null)
                foreach (FriendView friend in game.Friends.Friends.Where(friend => friend.IsVisible))
                {
                    VisualElement marker = Marker("users", Multiplayer.Current.Game.NameOf(friend.Id), "ami");
                    _moving.Add((marker, friend.transform));
                }

            _me = _markers.Box("carte__moi").Named("carte-vous");
            _me.pickingMode = PickingMode.Ignore;
            _me.Icon("navigation", "carte__fleche");
            _moving.Add((_me, game.Player.transform));
            Tick();

            if (Context.MapTarget == null) return;
            CustomerView target = game.Customers.FirstOrDefault(customer => customer.CustomerId == Context.MapTarget);
            Context.MapTarget = null;
            if (target != null) LookAt(target.transform.position);
        }

        public override void Tick()
        {
            foreach ((VisualElement marker, Transform target) in _moving)
                if (target != null) Put(marker, target.position);
            _me.style.rotate = new Rotate(Context.Game.Player.transform.eulerAngles.y);
        }

        private void Place(VisualElement list, string icon, string name, string detail, string kind, Transform target)
        {
            VisualElement marker = Marker(icon, name, kind);
            _moving.Add((marker, target));
            Row(list, icon, name, detail, kind, () => LookAt(target.position));
        }

        private void Place(VisualElement list, string icon, string name, string detail, string kind, Vector3 position)
        {
            Put(Marker(icon, name, kind), position);
            Row(list, icon, name, detail, kind, () => LookAt(position));
        }

        private VisualElement Marker(string icon, string name, string kind)
        {
            VisualElement marker = _markers.Box("repere repere--" + kind);
            marker.pickingMode = PickingMode.Ignore;
            VisualElement badge = marker.Box("repere__pastille");
            badge.pickingMode = PickingMode.Ignore;
            badge.Icon(icon, "repere__ico");
            marker.Text(name.Split(',')[0], "repere__nom"); // le nom complet est dans la liste
            return marker;
        }

        private static Button Row(VisualElement list, string icon, string name, string detail, string kind, System.Action action)
        {
            Button row = list.Button("", "endroit repere--" + kind, action);
            VisualElement badge = row.Box("repere__pastille");
            badge.pickingMode = PickingMode.Ignore;
            badge.Icon(icon, "repere__ico");
            VisualElement texts = row.Box("endroit__textes");
            texts.pickingMode = PickingMode.Ignore;
            texts.Text(name, "endroit__nom");
            if (!string.IsNullOrEmpty(detail)) texts.Text(detail, "endroit__detail");
            return row;
        }

        // ---------- Vue ----------

        private static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);

        private float PixelsPerMeter => Mathf.Max(_view.layout.width / _area.width, _view.layout.height / _area.height) * _zoom;

        private void Zoom(float factor)
        {
            _zoom = Mathf.Clamp(_zoom * factor, 1f, MaxZoom);
            Arrange();
        }

        private void LookAt(Vector3 point)
        {
            _center = Flat(point);
            _zoom = Mathf.Max(_zoom, FocusZoom);
            Arrange();
        }

        private void Put(VisualElement marker, Vector3 point)
        {
            marker.style.left = Length.Percent(Mathf.InverseLerp(_area.xMin, _area.xMax, point.x) * 100f);
            marker.style.top = Length.Percent(Mathf.InverseLerp(_area.yMax, _area.yMin, point.z) * 100f);
        }

        /// <summary>Place le plan pour que le point choisi soit au milieu, sans jamais montrer le vide autour.</summary>
        private void Arrange()
        {
            float width = _view.layout.width, height = _view.layout.height;
            if (float.IsNaN(width) || width <= 0f) return;
            float scale = PixelsPerMeter;
            Vector2 half = new Vector2(width, height) / (2f * scale);
            _center = new Vector2(Mathf.Clamp(_center.x, _area.xMin + half.x, _area.xMax - half.x), Mathf.Clamp(_center.y, _area.yMin + half.y, _area.yMax - half.y));
            _plan.style.width = _area.width * scale;
            _plan.style.height = _area.height * scale;
            _plan.style.left = width / 2f - (_center.x - _area.xMin) * scale;
            _plan.style.top = height / 2f - (_area.yMax - _center.y) * scale;
        }
    }
}
