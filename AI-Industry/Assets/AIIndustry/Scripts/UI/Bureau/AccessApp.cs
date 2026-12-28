using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Accès : un tableau, une ligne par joueur de la rue et une colonne par droit. On autorise un ami à conduire son véhicule,
    /// à monter ses PC, à commander avec son argent ou à livrer ses clients ; tout peut se reprendre à l'instant.
    /// </summary>
    internal sealed class AccessApp : DesktopApp
    {
        private static readonly (AccessRight Right, string Icon, string Name, string Detail, string Allowed)[] Rights =
        {
            (AccessRight.Ride, "users", "Passager", "Monter à côté de vous", "monter à bord"),
            (AccessRight.Drive, "car", "Conduire", "Prendre votre volant", "conduire"),
            (AccessRight.Build, "wrench", "Construire", "Monter et brancher vos PC", "construire"),
            (AccessRight.Buy, "shopping-cart", "Acheter", "Avec votre argent", "acheter"),
            (AccessRight.Deliver, "package-check", "Livrer", "Porter vos PC à vos clients", "livrer")
        };

        private readonly List<(PlayerId Friend, AccessRight Right, Button Switch)> _switches = new List<(PlayerId, AccessRight, Button)>();
        private readonly List<(PlayerId Friend, Label Text, Button All)> _rows = new List<(PlayerId, Label, Button)>();
        private VisualElement _page;
        private string _shown;

        public override string Id => "acces";
        public override string Title => "Accès";
        public override Vector2 Size => new Vector2(1240f, 760f);
        public override bool IsOnTablet => true;

        /// <summary>« conduire, livrer » : ce que ces droits permettent.</summary>
        public static string Describe(AccessRight rights) => string.Join(", ", Rights.Where(right => (rights & right.Right) != 0).Select(right => right.Allowed));

        private static PlayerId[] Friends => Multiplayer.Current == null ? new PlayerId[0] : Multiplayer.Current.Game.Players.Where(id => id != Multiplayer.Current.LocalPlayer).ToArray();

        protected override void Build(VisualElement body)
        {
            _shown = null;
            _page = body.Box("acces");
        }

        public override void Refresh()
        {
            PlayerId[] friends = Friends;
            string state = Multiplayer.Current == null ? "solo" : "rue" + string.Join("/", friends.Select(id => id.Value));
            if (state != _shown)
            {
                _shown = state;
                BuildPage(friends);
            }
            foreach ((PlayerId friend, AccessRight right, Button button) in _switches)
            {
                bool isOn = Profile.Access.Allows(friend, right);
                button.EnableInClassList("droit--actif", isOn);
                button.tooltip = isOn ? "Autorisé" : "Refusé";
            }
            foreach ((PlayerId friend, Label text, Button all) in _rows)
            {
                string allowed = Context.Game.Gateway.TryGetProfile(friend, out IReadOnlyPlayerProfile host) ? Describe(host.Access.Of(Profile.Id)) : "";
                text.text = allowed.Length > 0 ? $"Vous permet de {allowed}" : "Ne vous a rien permis";
                all.Q<Label>().text = Profile.Access.Of(friend) == PlayerAccess.All ? "Tout refuser" : "Tout autoriser";
            }
        }

        /// <summary>Quelqu'un arrive ou s'en va pendant que la fenêtre est ouverte.</summary>
        public override void Tick() => Refresh();

        private void BuildPage(PlayerId[] friends)
        {
            _page.Clear();
            _switches.Clear();
            _rows.Clear();
            if (friends.Length == 0)
            {
                VisualElement empty = _page.Box("clients__vide");
                empty.Icon("users", "clients__vide-ico acces__vide-ico");
                empty.Text(Multiplayer.Current == null ? "Vous jouez seul" : "Personne d'autre dans la rue", "clients__vide-titre").Named("acces-vide");
                empty.Text(Multiplayer.Current == null ? "En ligne, vos amis peuvent monter vos PC, livrer vos clients et conduire votre voiture. Vous choisissez qui, et quoi."
                    : "Dès qu'un joueur arrive, vous choisissez ici ce qu'il peut faire chez vous.", "clients__vide-detail acces__vide-detail");
                return;
            }
            _page.Text("Qui peut faire quoi chez vous", "acces__titre");
            _page.Text("Un accès repris s'arrête aussitôt : ce que votre ami tenait est rangé dans votre armoire.", "acces__detail");
            VisualElement head = _page.Box("acces__ligne acces__ligne--tete");
            head.Box("acces__joueur");
            foreach ((AccessRight _, string icon, string name, string detail, string _) in Rights)
            {
                VisualElement column = head.Box("acces__colonne");
                column.Icon(icon, "acces__ico");
                column.Text(name, "acces__droit");
                column.Text(detail, "acces__explication");
            }
            head.Box("acces__fin");
            ScrollView list = _page.Scroll("acces__liste");
            foreach (PlayerId friend in friends)
            {
                string name = FriendTexts.NameOf(friend);
                VisualElement line = list.Box("acces__ligne").Named("acces-" + friend.Value);
                VisualElement who = line.Box("acces__joueur");
                who.Text(name.Substring(0, 1).ToUpperInvariant(), "joueur__pastille joueur--" + FriendView.RankOf(friend));
                VisualElement texts = who.Box("acces__textes");
                texts.Text(name, "acces__nom");
                Label given = texts.Text("", "acces__recu");
                foreach ((AccessRight right, string _, string _, string _, string _) in Rights)
                {
                    Button button = line.Box("acces__colonne").Button("", "droit", () => Set(friend, Profile.Access.Of(friend) ^ right)).Named($"acces-{right}-{friend.Value}");
                    button.Box("droit__bouton").pickingMode = PickingMode.Ignore;
                    _switches.Add((friend, right, button));
                }
                Button all = line.Box("acces__fin").IconButton("check", "Tout autoriser", "bouton bouton--discret", () =>
                    Set(friend, Profile.Access.Of(friend) == PlayerAccess.All ? AccessRight.None : PlayerAccess.All)).Named("acces-tout-" + friend.Value);
                _rows.Add((friend, given, all));
            }
        }

        private void Set(PlayerId friend, AccessRight rights) => Context.Send(new SetAccessCommand(friend, rights));
    }
}
