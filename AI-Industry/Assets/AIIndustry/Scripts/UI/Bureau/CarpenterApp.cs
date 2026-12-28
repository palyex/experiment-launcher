using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Menuisier : on compose sa vitrine sur le vrai mur, filmé en direct, puis Émile vient la poser. Une vitrine posée se change gratuitement.</summary>
    internal sealed class CarpenterApp : DesktopApp
    {
        private static readonly (string Name, Color32 Color)[] Finishes =
        {
            ("Noyer", new Color32(122, 82, 56, 255)), ("Chêne clair", new Color32(212, 176, 130, 255)), ("Noir laqué", new Color32(26, 27, 32, 255)),
            ("Blanc laqué", new Color32(240, 239, 235, 255)), ("Bleu nuit", new Color32(30, 48, 90, 255)), ("Laiton", new Color32(200, 160, 92, 255))
        };
        private static readonly string[] Lights = { "Blanc chaud", "Blanc pur", "Bleu", "Violet", "Rose", "Rouge", "Vert", "Arc-en-ciel", "Éteinte" };
        private static readonly string[] Backs = { "Lattes de bois", "Feutre", "Miroir", "Alvéoles" };

        private readonly List<Button> _spots = new List<Button>();
        private string _spot;
        private ShowcaseFinish _finish;
        private ShowcaseLight _light;
        private ShowcaseBack _back;
        private VisualElement _menu;
        private VisualElement _screen;
        private VisualElement _choices;
        private VisualElement _foot;
        private Label _hint;
        private VisualElement _progress;
        private Label _left;

        public override string Id => "menuisier";
        public override string Title => "Menuisier";
        public override Vector2 Size => new Vector2(1240f, 860f);

        private ShowcaseView View => Context.Game.Space.Showcases.FirstOrDefault(view => view.SpotId == _spot);

        protected override void Build(VisualElement body)
        {
            _spot = null;
            body.AddToClassList("perso");
            _menu = body.Box("perso__menu");
            VisualElement page = body.Box("perso__page");
            _screen = page.Box("perso__apercu menuisier__apercu");
            _hint = _screen.Text("", "perso__indication");
            _choices = page.Box("menuisier__choix");
            _foot = page.Box("perso__pied");
        }

        private void Select(string spotId)
        {
            View?.StopTrying();
            _spot = spotId;
            IReadOnlyShowcase known = Profile.Showcases.Find(spotId) ?? (Profile.Showcases.Job?.Spot.Id == spotId ? Profile.Showcases.Job : null);
            if (known != null) (_finish, _light, _back) = (known.Finish, known.Light, known.Back);
        }

        public override void Refresh()
        {
            IReadOnlyList<ShowcaseSpot> spots = Profile.Showcases.Spots;
            if (spots.All(spot => spot.Id != _spot)) Select((spots.FirstOrDefault(spot => Profile.Showcases.Find(spot.Id) == null) ?? spots.FirstOrDefault())?.Id); // après un déménagement aussi
            _menu.Clear();
            _spots.Clear();
            _menu.Text("Vos murs", "perso__groupe");
            foreach (ShowcaseSpot spot in spots)
            {
                string id = spot.Id;
                bool isInstalled = Profile.Showcases.Find(id) != null, isJob = Profile.Showcases.Job?.Spot.Id == id;
                Button tab = _menu.Button("", "mur", () =>
                {
                    Select(id);
                    Refresh();
                }).Named($"mur-{id}");
                tab.EnableInClassList("mur--actif", id == _spot);
                tab.Icon(isInstalled ? "check" : isJob ? "hourglass" : "plus", "mur__ico");
                VisualElement texts = tab.Box("mur__textes");
                texts.pickingMode = PickingMode.Ignore;
                texts.Text(NameOf(spot, spots), "mur__nom");
                texts.Text(isInstalled ? "Vitrine posée" : isJob ? "Émile s'en occupe" : spot.Slots > 1 ? $"Place pour {spot.Slots} PC" : "Place pour 1 PC", "mur__detail");
                _spots.Add(tab);
            }
            _choices.Clear();
            if (_spot == null)
            {
                _hint.text = "Aucun mur libre ici";
                ShowFoot();
                return;
            }
            Row("Bois", Finishes.Length, index => Finishes[index].Name, (swatch, index) => swatch.style.backgroundColor = (Color)Finishes[index].Color, (int)_finish, index => _finish = (ShowcaseFinish)index, "bois");
            Row("Lumière", Lights.Length, index => Lights[index], PaintLight, (int)_light, index => _light = (ShowcaseLight)index, "lumiere");
            Row("Fond", Backs.Length, index => Backs[index], PaintBack, (int)_back, index => _back = (ShowcaseBack)index, "fond");
            Film();
            ShowFoot();
        }

        private void Row(string title, int count, Func<int, string> name, Action<VisualElement, int> paint, int chosen, Action<int> choose, string id)
        {
            VisualElement row = _choices.Box("menuisier__rangee");
            VisualElement head = row.Box("menuisier__tete");
            head.Text(title, "menuisier__titre");
            head.Text(name(chosen), "menuisier__valeur");
            for (int i = 0; i < count; i++)
            {
                int index = i;
                Button swatch = row.Button("", "teinte", () =>
                {
                    choose(index);
                    if (Profile.Showcases.Find(_spot) != null) Context.Send(new CustomizeShowcaseCommand(_spot, _finish, _light, _back));
                    Refresh();
                }).Named($"vitrine-{id}-{i}");
                swatch.tooltip = name(i);
                swatch.EnableInClassList("teinte--choisie", i == chosen);
                VisualElement color = swatch.Box("teinte__couleur");
                color.pickingMode = PickingMode.Ignore;
                paint(color, i);
            }
        }

        private static void PaintLight(VisualElement swatch, int index)
        {
            if ((ShowcaseLight)index == ShowcaseLight.Rainbow)
            {
                swatch.style.backgroundColor = new Color(0.1f, 0.12f, 0.2f);
                swatch.Icon("rainbow", "teinte__ico");
            }
            else swatch.style.backgroundColor = ShowcaseView.ColorOf((ShowcaseLight)index);
        }

        private static void PaintBack(VisualElement swatch, int index)
        {
            swatch.style.backgroundColor = new Color(0.2f, 0.24f, 0.36f);
            swatch.Icon(new[] { "layers", "square", "sparkles", "box" }[index], "teinte__ico");
        }

        /// <summary>« À l'étage, mur nord ». Un numéro départage deux vitrines du même mur.</summary>
        private string NameOf(ShowcaseSpot spot, IReadOnlyList<ShowcaseSpot> spots)
        {
            string name = WallOf(spot);
            ShowcaseSpot[] same = spots.Where(other => WallOf(other) == name).ToArray();
            return same.Length == 1 ? name : $"{name}, {Array.IndexOf(same, spot) + 1}";
        }

        private string WallOf(ShowcaseSpot spot)
        {
            string wall = new[] { "Mur nord", "Mur est", "Mur sud", "Mur ouest" }[Mathf.RoundToInt(Mathf.Repeat((float)spot.Placement.Yaw, 360f) / 90f) % 4];
            SpaceLayout layout = Context.Game.Space.Layout;
            bool hasFloors = Profile.Showcases.Spots.Any(other => layout.Storey(other.Placement.Y) != layout.Storey(spot.Placement.Y));
            int storey = layout.Storey(spot.Placement.Y);
            return !hasFloors ? wall : $"{wall}, {(storey == 0 ? "en bas" : storey == 1 ? "1er étage" : "2e étage")}";
        }

        private void Film()
        {
            ShowcaseView view = View;
            if (view == null) return;
            if (Profile.Showcases.Job?.Spot.Id == _spot) view.StopTrying(); // on regarde Émile travailler
            else view.Try(_finish, _light, _back);
            _hint.text = Profile.Showcases.Find(_spot) != null ? "Votre vitrine, en direct" : Profile.Showcases.Job?.Spot.Id == _spot ? "Le chantier, en direct" : "À l'essai sur votre mur, en direct";
            (Vector3 position, Quaternion rotation) = view.Viewpoint;
            _screen.style.backgroundImage = Background.FromRenderTexture(Context.Game.Space.Preview.Show(position, rotation));
        }

        public override void RefreshMoney() => ShowFoot();

        public override void Tick()
        {
            ShowcaseView view = View;
            if (view != null) Context.Game.Space.Preview.Show(view.Viewpoint.Position, view.Viewpoint.Rotation);
            if (_progress == null || Profile.Showcases.Job == null) return;
            double left = Profile.Showcases.JobSecondsLeft;
            _progress.Fill(1 - left / ShowcaseCatalog.CarpenterSeconds);
            _left.text = left > ShowcaseCatalog.WorkSeconds ? "Émile est en route avec sa camionnette." : "Émile pose votre vitrine. Allez le voir travailler !";
        }

        public override void Hide()
        {
            View?.StopTrying();
            Context.Game.Space.Preview.Hide();
        }

        private void ShowFoot()
        {
            _foot.Clear();
            _progress = null;
            ShowcaseSpot spot = Profile.Showcases.Spots.FirstOrDefault(item => item.Id == _spot);
            if (spot == null)
            {
                _foot.Text("Ce logement n'a pas de mur assez dégagé pour une vitrine.", "perso__note");
                return;
            }
            if (Profile.Showcases.Find(_spot) != null)
            {
                _foot.Text("Elle est à vous. Changez le bois, la lumière ou le fond quand vous voulez, c'est offert. Pour exposer un PC, prenez-le dans vos bras et visez la vitrine.", "perso__note");
                return;
            }
            if (Profile.Showcases.Job?.Spot.Id == _spot)
            {
                VisualElement work = _foot.Box("menuisier__chantier");
                _left = work.Text("", "menuisier__avancee").Named("menuisier-avancee");
                _progress = work.Gauge("menuisier__jauge");
                Tick();
                return;
            }
            CommandResult result = Profile.Showcases.CanOrder(_spot);
            Money price = Profile.Showcases.PriceOf(spot);
            _foot.Text(result.IsAccepted ? "Livrée et posée par Émile. La vitrine est fixée au mur : elle reste ici si vous déménagez."
                : result.Reason == RejectionReason.NotEnoughMoney ? $"Il vous manque {price - Profile.Wallet.Balance}." : RejectionTexts.For(result.Reason), "perso__note");
            _foot.Text(price.ToString(), "perso__prix");
            _foot.Button("Faire venir Émile", "bouton bouton--principal bouton--grand", () => Context.Send(new OrderShowcaseCommand(_spot, _finish, _light, _back))).Named("menuisier-commander").SetEnabled(result.IsAccepted);
        }
    }
}
