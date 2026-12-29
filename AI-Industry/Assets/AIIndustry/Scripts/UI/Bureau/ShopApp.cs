using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Magasin en ligne « Vis &amp; Puces ». À gauche les rayons, rangés comme on monte un PC, avec une coche sur ce que l'on a déjà.
    /// Au milieu la vitrine 3D, les étagères et la fiche des pièces. En bas la caisse.
    /// </summary>
    internal sealed class ShopApp : DesktopApp
    {
        private const string HomeAisle = "accueil", ServerAisle = "serveurs", MiniAisle = "minis", LimitedAisle = "edition";
        private const int KitChoices = 6, NextShown = ShopShelves.PerShelf;

        private static readonly ComponentCategory[] InsidePc =
        {
            ComponentCategory.Case, ComponentCategory.PowerSupply, ComponentCategory.Motherboard, ComponentCategory.Processor,
            ComponentCategory.Cooler, ComponentCategory.Memory, ComponentCategory.Storage, ComponentCategory.GraphicsCard
        };
        private static readonly ComponentCategory[] Wires = { ComponentCategory.PowerCord, ComponentCategory.NetworkCable, ComponentCategory.PowerStrip, ComponentCategory.Cables };

        private readonly Dictionary<string, Button> _aisles = new Dictionary<string, Button>();
        private readonly Dictionary<string, EditionPage> _editions = new Dictionary<string, EditionPage>();
        private ShopAdvisor _advisor;
        private ShopShelves _shelves;
        private ShopCart _cart;
        private TextField _search;
        private string _searched = ""; // la recherche d'où vient la fiche ouverte, pour pouvoir y revenir
        private ScrollView _page;
        private Label _balance, _wallet, _deliveryText;
        private VisualElement _deliveries, _deliveryGauge, _buyers;
        private Action _show;
        private string _aisle, _shownEdition, _shownKit, _state;
        private PlayerId? _friend; // ami pour qui l'on commande, ou null pour soi
        private bool _isBestFirst; // rayons triés du plus puissant au moins puissant, au lieu du moins cher au plus cher

        public override string Id => "boutique";
        public override string Title => "Vis & Puces";
        public override Vector2 Size => new Vector2(1640f, 920f);

        private ShopStudio Studio => Context.Game.ShopStudio;

        protected override void Build(VisualElement body)
        {
            _aisles.Clear();
            _editions.Clear();
            _state = null;
            _advisor = new ShopAdvisor(() => Buyer);
            _shelves = new ShopShelves(Context, _advisor, () => Buyer, Look, product => _cart.Add(product));
            body.AddToClassList("boutique");

            VisualElement header = body.Box("boutique__entete");
            Button brand = header.Button("", "boutique__marque", () => Open(HomeAisle, ShowHome));
            brand.Box("boutique__logo app--boutique").pickingMode = PickingMode.Ignore;
            brand.Text("Vis & Puces", "boutique__nom");
            VisualElement field = header.Box("recherche");
            field.Icon("search", "recherche__ico");
            _search = new TextField { name = "boutique-recherche" };
            _search.textEdition.placeholder = "Un nom, une marque, un support";
            _search.RegisterValueChangedCallback(change =>
            {
                if (change.newValue.Trim().Length > 0) Open(null, ShowResults);
                else Open(HomeAisle, ShowHome);
            });
            field.Add(_search);
            _deliveries = header.Box("boutique__livraison");
            _deliveries.Icon("truck", "boutique__livraison-ico");
            VisualElement coming = _deliveries.Box("boutique__livraison-mots");
            _deliveryText = coming.Text("", "boutique__livraison-texte").Named("boutique-livraisons");
            _deliveryGauge = coming.Gauge("jauge--fine");
            VisualElement wallet = header.Box("boutique__solde");
            _wallet = wallet.Text("", "boutique__solde-titre");
            _balance = wallet.Text("", "boutique__solde-valeur").Named("boutique-solde");

            VisualElement columns = body.Box("boutique__colonnes");
            ScrollView aisles = columns.Scroll("boutique__rayons");
            Aisle(aisles, HomeAisle, "house", "Accueil", ShowHome);
            aisles.Text("Dans le PC", "rayons__groupe");
            foreach (ComponentCategory category in InsidePc) Aisle(aisles, category);
            aisles.Text("Câbles", "rayons__groupe");
            foreach (ComponentCategory category in Wires) Aisle(aisles, category);
            aisles.Text("Autres machines", "rayons__groupe");
            Aisle(aisles, MiniAisle, "package", "Mini PC", ShowMinis);
            Aisle(aisles, ServerAisle, "server", "Serveurs", ShowServers);
            aisles.Text("Pour le style", "rayons__groupe");
            Aisle(aisles, ComponentCategory.Charm.ToString(), ComputerSheetView.CategoryIcon(ComponentCategory.Charm), "Charms", ShowCharms);
            Aisle(aisles, LimitedAisle, "star", "Séries limitées", ShowEdition);
            foreach (EditionDefinition edition in EditionCatalog.All)
                _editions.Add(edition.Id, new EditionPage(Context, edition, () =>
                {
                    if (_aisle == LimitedAisle && _shownEdition == edition.Id) _show();
                }));
            _shownEdition ??= EditionCatalog.All[EditionCatalog.All.Count - 1].Id;

            _page = columns.Scroll("boutique__page").Named("boutique-page");
            _buyers = body.Box("caisse__pour");
            _cart = new ShopCart(body, Context, () => Buyer, Look, Order);
            Open(HomeAisle, ShowHome);
        }

        public override void Refresh()
        {
            ShowBuyers();
            _wallet.text = _friend.HasValue ? "Argent de " + FriendTexts.NameOf(_friend.Value) : "Votre solde";
            _balance.text = Buyer.Wallet.Balance.ToString();
            _cart.Show();
            ShowProgress();

            // La page n'est refaite que si le matériel ou le niveau change : une page refaite pendant un clic le perdrait.
            string state = Buyer.Id.Value + "/" + Buyer.Progress.Level + "/" + string.Join(",", EditionCatalog.All.Select(edition => Profile.Editions.NumberOf(edition))) + "/" + string.Join(",", Buyer.Hardware.Items.Select(item => item.Product.Id + item.Place));
            if (state == _state) return;
            bool isFirst = _state == null;
            _state = state;
            if (isFirst) return; // la page vient d'être faite
            Vector2 scroll = _page.scrollOffset;
            _shelves.Forget();
            _show();
            _page.schedule.Execute(() => _page.scrollOffset = scroll);
        }

        public override void RefreshMoney()
        {
            _balance.text = Buyer.Wallet.Balance.ToString();
            _cart.ShowPayment();
        }

        public override void Tick()
        {
            _page.Q<ShopStage>()?.Show(); // la caméra s'éteint quand la fenêtre est cachée
            if (_friend.HasValue) RefreshMoney(); // son argent bouge sans que l'on soit prévenu
            IReadOnlyHardwareItem[] coming = Buyer.Hardware.Items.Where(item => item.Place == ItemPlace.InTransit).ToArray();
            int waiting = Buyer.Hardware.Items.Count(item => item.Place == ItemPlace.Parcel);
            _deliveries.Show(coming.Length + waiting > 0);
            double left = coming.Length > 0 ? coming.Max(item => item.SecondsLeft) : 0;
            _deliveryText.text = coming.Length > 0
                ? $"{Count(coming.Length)} en route, encore {Math.Ceiling(left)} s"
                : $"{Count(waiting)} sur le parking";
            _deliveryGauge.Fill(1 - left / PlayerHardware.DeliverySeconds);
        }

        public override void Hide()
        {
            _shelves.Forget();
            Studio.Hide();
        }

        private static string Count(int parcels) => parcels == 1 ? "1 colis" : $"{parcels} colis";

        // ---------- Rayons ----------

        private void Aisle(VisualElement parent, ComponentCategory category) =>
            Aisle(parent, category.ToString(), ComputerSheetView.CategoryIcon(category), category == ComponentCategory.PowerStrip ? "Multiprises" : category == ComponentCategory.PowerCord ? "Câble secteur" : HardwareTexts.Name(category), () => ShowAisle(category));

        private void Aisle(VisualElement parent, string id, string icon, string name, Action show)
        {
            Button aisle = parent.IconButton(icon, name, "rayon", () => Open(id, show)).Named($"categorie-{id}");
            aisle.Icon("check", "rayon__coche");
            _aisles.Add(id, aisle);
        }

        /// <summary>Coche les rayons dont la pièce est déjà dans le PC, et marque d'un point ceux où il manque quelque chose.</summary>
        private void ShowProgress()
        {
            IReadOnlyComputerBuild build = _advisor.Machine?.Build;
            ComponentCategory[] missing = _advisor.Missing();
            foreach (ComponentCategory category in InsidePc.Concat(Wires))
            {
                Button aisle = _aisles[category.ToString()];
                aisle.EnableInClassList("rayon--complet", build != null && build.Installed(category) != null);
                aisle.EnableInClassList("rayon--manque", missing.Contains(category));
            }
        }

        private void Open(string aisle, Action show)
        {
            _show = show;
            _aisle = aisle;
            if (aisle != null) _search?.SetValueWithoutNotify(""); // changer de rayon termine la recherche
            if (aisle == LimitedAisle) _editions[_shownEdition].Look();
            foreach (KeyValuePair<string, Button> entry in _aisles) entry.Value.EnableInClassList("rayon--actif", entry.Key == aisle);
            _shelves.Forget();
            show();
            if (_page.Q<ShopStage>() == null) Studio.ClearStage();
            _page.scrollOffset = Vector2.zero;
        }

        private void OpenEdition(string id)
        {
            _shownEdition = id;
            Open(LimitedAisle, ShowEdition);
        }

        private void Look(ProductDefinition product)
        {
            _searched = _search.value.Trim();
            Open(AisleOf(product), () => ShowProduct(product));
        }

        private static string AisleOf(ProductDefinition product) => product.IsServer ? ServerAisle : product.IsMini ? MiniAisle : product.Category.ToString();

        // ---------- Accueil ----------

        private void ShowHome()
        {
            _page.Clear();
            ShowWindow();
            ShowMissing();

            VisualElement posters = _page.Box("affiches");
            foreach (EditionDefinition edition in EditionCatalog.All.Reverse()) ShowPoster(posters, edition);

            Section("PC complets, à monter vous-même");
            ShowKits(ProductKit.All);

            Section("Charms", "Un petit porte-clés qui se balance en haut du PC. On en change quand on veut.");
            _shelves.Show(_page, Charms().Where(product => _advisor.LockText(product) == null).Reverse().Take(ShopShelves.PerShelf), true);

            // Ce que les prochains niveaux débloqueront ici : un but à atteindre.
            ProductDefinition[] next = ProductCatalog.All.Where(product => product.Category != ComponentCategory.Charm && Buyer.CheckUnlocked(product) == RejectionReason.LevelTooLow)
                .OrderBy(product => product.RequiredLevel).ThenByDescending(product => product.Price.Cents).Take(NextShown).ToArray();
            if (next.Length == 0) return;
            Section("Bientôt débloqués").Named("boutique-bientot");
            _shelves.Show(_page, next);
        }

        /// <summary>La vitrine : un PC complet et monté qui tourne. Les petites photos en changent.</summary>
        private void ShowWindow()
        {
            ProductKit[] kits = ProductKit.All.Where(kit => _advisor.LockText(kit) == null).ToArray();
            ProductKit shown = kits.FirstOrDefault(kit => kit.Id == _shownKit)
                ?? (!Buyer.Hardware.HasBuiltComputer ? kits[0] : kits.LastOrDefault(kit => Local(kit.Price) <= Buyer.Wallet.Balance) ?? kits[0]);
            VisualElement window = _page.Box("vitrine");
            var stage = new ShopStage(Context, "vitrine__scene", false);
            window.Add(stage);
            stage.Show("kit-" + shown.Id, shown.Products);
            VisualElement texts = window.Box("vitrine__textes");
            texts.pickingMode = PickingMode.Ignore;
            texts.Text(shown.Name, "vitrine__titre");
            texts.Text($"{shown.Pitch} {shown.ProductIds.Count} pièces qui vont ensemble.", "vitrine__detail");
            texts.Text(Local(shown.Price).ToString(), "vitrine__prix");
            VisualElement line = texts.Box("vitrine__ligne");
            line.IconButton("shopping-cart", "Prendre tout le kit", "bouton bouton--boutique bouton--grand", () => _cart.AddKit(shown)).Named("vitrine-ajouter");
            line.Button("Voir les pièces", "bouton bouton--discret bouton--grand vitrine__pieces", () => OpenKit(shown)).Named("vitrine-voir");
            if (kits.Length < 2) return;
            VisualElement choices = window.Box("vitrine__choix");
            foreach (ProductKit kit in kits.Skip(Math.Max(0, kits.Length - KitChoices)))
            {
                Button choice = choices.Button("", "vitrine__vignette", () =>
                {
                    _shownKit = kit.Id;
                    Vector2 scroll = _page.scrollOffset;
                    ShowHome();
                    _page.schedule.Execute(() => _page.scrollOffset = scroll);
                }).Named($"vitrine-choix-{kit.Id}");
                choice.tooltip = kit.Name;
                choice.EnableInClassList("vitrine__vignette--choisie", kit == shown);
                choice.Photo(Context.Art, CaseOf(kit), "vitrine__vignette-photo");
            }
        }

        /// <summary>Un PC est en chantier : on montre directement une pièce qui convient pour chaque trou.</summary>
        private void ShowMissing()
        {
            ComponentCategory[] missing = _advisor.Missing();
            if (missing.Length == 0) return;
            Money budget = Money.FromEuros(Math.Max(1, Buyer.Wallet.Balance.Cents / 100 / missing.Length));
            ProductDefinition[] advised = missing.Select(category => _advisor.Suggest(category, budget)).Where(product => product != null).ToArray();
            if (advised.Length == 0) return;
            string name = HardwareTexts.Name(Buyer.Hardware, _advisor.Machine);
            Section($"Il manque à {(name.StartsWith("Votre") ? "votre" + name.Substring(5) : name)}", "Des pièces qui vont avec, dans vos moyens.").Named("boutique-manque");
            _shelves.Show(_page, advised);
        }

        private void ShowPoster(VisualElement parent, EditionDefinition edition)
        {
            Button poster = parent.Button("", "affiche edition--" + edition.Id, () => OpenEdition(edition.Id)).Named(edition == EditionCatalog.Jojo ? "boutique-edition" : "boutique-edition-" + edition.Id);
            VisualElement words = poster.Box("affiche__mots");
            words.Text(edition.Name, "affiche__titre");
            words.Text(EditionTexts.Teaser(edition), "affiche__detail");
            poster.Photo(Context.Art, edition.Part(ComponentCategory.Case), "affiche__photo");
            foreach (VisualElement child in poster.Children()) child.pickingMode = PickingMode.Ignore;
        }

        // ---------- Étagères ----------

        private Label Section(string title, string detail = null)
        {
            VisualElement line = _page.Box("boutique__section");
            Label label = line.Text(title, "boutique__section-titre");
            if (detail != null) line.Text(detail, "boutique__section-detail");
            return label;
        }

        private VisualElement PageTitle(string title, string detail)
        {
            VisualElement line = _page.Box("boutique__titre-page");
            line.Text(title, "boutique__grand-titre");
            line.Text(detail, "boutique__sous-titre");
            return line;
        }

        private void ShowEdition()
        {
            _page.Clear();
            if (EditionCatalog.All.Count > 1)
            {
                VisualElement tabs = _page.Box("filtres edition__onglets");
                foreach (EditionDefinition edition in EditionCatalog.All.Reverse())
                    tabs.Button(EditionTexts.Title(edition), "filtre", () => OpenEdition(edition.Id)).Named("edition-onglet-" + edition.Id).EnableInClassList("filtre--actif", edition.Id == _shownEdition);
            }
            _editions[_shownEdition].Show(_page);
        }

        private static ProductDefinition CaseOf(ProductKit kit) => kit.Products.First(product => product.Category == ComponentCategory.Case);

        private void ShowKits(IEnumerable<ProductKit> kits)
        {
            VisualElement row = _page.Box("kits");
            foreach (ProductKit kit in kits)
            {
                string locked = _advisor.LockText(kit);
                Button card = row.Button("", "kit", () => OpenKit(kit)).Named($"voir-kit-{kit.Id}");
                card.EnableInClassList("kit--verrouille", locked != null);
                card.Photo(Context.Art, CaseOf(kit), "kit__photo");
                VisualElement words = card.Box("kit__mots");
                words.pickingMode = PickingMode.Ignore;
                words.Text(kit.Name, "kit__nom");
                words.Text(HardwareTexts.Compute(kit.Products.Sum(product => product.Compute)), "kit__detail");
                VisualElement foot = words.Box("kit__pied");
                foot.pickingMode = PickingMode.Ignore;
                foot.Text(Local(kit.Price).ToString(), "prix");
                if (locked != null) ShopShelves.Lock(foot, locked);
                else foot.IconButton("plus", null, "rond", () => _cart.AddKit(kit)).Named($"kit-{kit.Id}");
            }
        }

        private void OpenKit(ProductKit kit) => Open(ProductKit.Servers.Contains(kit) ? ServerAisle : ProductKit.Minis.Contains(kit) ? MiniAisle : HomeAisle, () => ShowKit(kit));

        /// <summary>Un kit de près : la machine montée, puis chacune de ses pièces.</summary>
        private void ShowKit(ProductKit kit)
        {
            _page.Clear();
            string aisle = _aisle;
            Back(aisle == ServerAisle ? "Serveurs" : aisle == MiniAisle ? "Mini PC" : "Accueil", () => Open(aisle, aisle == ServerAisle ? ShowServers : aisle == MiniAisle ? (Action)ShowMinis : ShowHome));
            VisualElement sheet = _page.Box("produit");
            var stage = new ShopStage(Context, "produit__scene", true);
            sheet.Add(stage);
            if (aisle == ServerAisle) stage.Show(CaseOf(kit), Buyer);
            else stage.Show("kit-" + kit.Id, kit.Products);
            VisualElement texts = sheet.Box("produit__textes");
            texts.Text(kit.Name, "produit__nom");
            texts.Text(kit.Pitch, "produit__accroche");
            texts.Text(Local(kit.Price).ToString(), "produit__prix");
            Detail(texts, "Puissance de calcul", HardwareTexts.Compute(kit.Products.Sum(product => product.Compute)));
int memory = kit.Products.Where(product => product.Category == ComponentCategory.GraphicsCard).Sum(product => product.Gigabytes);
            if (memory > 0) Detail(texts, "Mémoire IA", $"{memory}\u00A0Go");
            Detail(texts, "Pièces", kit.ProductIds.Count.ToString());
            string locked = _advisor.LockText(kit);
            Verdict(texts, locked != null ? $"{locked} demandé" : "Toutes les pièces vont ensemble", locked != null ? "lock" : "check", locked != null);
            if (locked == null) texts.IconButton("shopping-cart", "Prendre tout le kit", "bouton bouton--boutique bouton--grand", () => _cart.AddKit(kit)).Named("produit-ajouter");
            Section("Ce qu'il contient");
            _shelves.Show(_page, kit.Products);
        }

        /// <summary>Tout ce qui va dans une baie, dans l'ordre du montage.</summary>
        private void ShowServers()
        {
            _page.Clear();
            PageTitle("Serveurs", PremisesCatalog.Get(Buyer.Progress.Premises).HasServers ? "La baie arrive sur votre quai, les pièces devant chez vous." : "Il faut un quai et un chariot élévateur : emménagez dans l'entrepôt.");
            ShowKits(ProductKit.Servers);
            ShowByCategory(product => product.IsServer, true);
        }

        /// <summary>Les mini PC ont leurs propres pièces, qui ne vont pas dans un grand boîtier : elles restent ensemble.</summary>
        private void ShowMinis()
        {
            _page.Clear();
            PageTitle("Mini PC", RegionCatalog.Of(Buyer.Progress.Premises).HasSea ? "Trois fois plus petits qu'un PC, faciles à transporter, et leurs pièces ne vont qu'entre elles." : "Trois fois plus petits qu'un PC. Ils se vendent seulement aux îles.");
            ShowKits(ProductKit.Minis);
            ShowByCategory(product => product.IsMini, false);
        }

        private void ShowByCategory(Func<ProductDefinition, bool> isHere, bool isServer)
        {
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                ProductDefinition[] parts = ProductCatalog.All.Where(product => isHere(product) && product.Category == category).OrderBy(product => product.Price.Cents).ToArray();
                if (parts.Length == 0) continue;
                Section(HardwareTexts.Name(category, isServer));
                _shelves.Show(_page, parts);
            }
        }

        private static IEnumerable<ProductDefinition> Charms() => ProductCatalog.All.Where(product => product.Category == ComponentCategory.Charm).OrderBy(product => product.Price.Cents);

        private void ShowCharms()
        {
            _page.Clear();
            PageTitle("Charms", "Prenez-en un en main et visez un PC pour l'accrocher. Il se balance quand vous portez la machine.");
            _shelves.Show(_page, Charms(), true);
        }

        /// <summary>Un rayon : d'abord ce qui va avec le PC du joueur, puis le reste, puis ce qui se débloquera.</summary>
        private void ShowAisle(ComponentCategory category)
        {
            _page.Clear();
            ProductDefinition[] products = ProductCatalog.All.Where(product => product.Category == category && !product.IsServer && !product.IsMini).OrderBy(product => product.Price.Cents).ToArray();
            VisualElement title = PageTitle(category == ComponentCategory.PowerStrip ? "Multiprises" : HardwareTexts.Name(category), $"{products.Length} modèles");
            title.AddToClassList("boutique__titre-page--suivi");
            if (products.Any(product => ShopAdvisor.Strength(product) > 0))
            {
                VisualElement orders = title.Box("filtres");
                AddOrder(orders, false, "Par prix");
                AddOrder(orders, true, "Par puissance");
            }
            if (_isBestFirst) products = products.OrderByDescending(ShopAdvisor.Strength).ToArray();
            ProductDefinition[] open = products.Where(product => _advisor.LockText(product) == null).ToArray();
            ProductDefinition[] fitting = open.Where(product => _advisor.ConflictText(product) == null).ToArray();
            bool hasPc = category != ComponentCategory.PowerStrip && _advisor.Machine != null;
            ShowGroup(hasPc && fitting.Length < open.Length ? "Vont avec votre PC" : "En rayon", fitting);
            ShowGroup("Ne vont pas avec votre PC actuel", open.Except(fitting));
            ShowGroup("À débloquer", products.Except(open));
        }

        private void ShowGroup(string title, IEnumerable<ProductDefinition> products)
        {
            ProductDefinition[] group = products.ToArray();
            if (group.Length == 0) return;
            Section(title);
            _shelves.Show(_page, group);
        }

        private void AddOrder(VisualElement parent, bool isBestFirst, string text)
        {
            Button button = parent.Button(text, "filtre", () =>
            {
                _isBestFirst = isBestFirst;
                Open(_aisle, _show);
            }).Named(isBestFirst ? "tri-puissance" : "tri-prix");
            button.EnableInClassList("filtre--actif", _isBestFirst == isBestFirst);
        }

        private void ShowResults()
        {
            _page.Clear();
            string[] words = _search.value.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            // Chaque mot peut venir du nom, du rayon ou de la fiche : « nivor a4 », « carte rose ».
            ProductDefinition[] found = ProductCatalog.All.Where(product =>
            {
                string about = $"{product.Name} {HardwareTexts.Name(product.Category, product.IsServer)} {HardwareTexts.Specs(product)} {(product.IsServer ? "serveur" : product.IsMini ? "mini" : "")}";
                return words.All(word => Contains(about, word));
            }).OrderBy(product => _advisor.LockText(product) != null).ToArray();
            PageTitle($"« {_search.value.Trim()} »", found.Length == 0 ? "Aucune pièce trouvée. Essayez un nom, comme Nivor, ou un support, comme A4." : found.Length == 1 ? "1 pièce" : $"{found.Length} pièces");
            if (found.Length > 0) _shelves.Show(_page, found);
        }

        private static bool Contains(string text, string word) => CultureCompare.IndexOf(text, word, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
        private static readonly System.Globalization.CompareInfo CultureCompare = System.Globalization.CultureInfo.InvariantCulture.CompareInfo;

        // ---------- Fiche ----------

        private void Back(string text, Action back) => _page.IconButton("arrow-left", text, "lien", back).Named("produit-retour");

        private void ShowProduct(ProductDefinition product)
        {
            _page.Clear();
            if (_searched.Length > 0) Back($"« {_searched} »", () => _search.value = _searched);
            else if (product.IsServer) Back("Serveurs", () => Open(ServerAisle, ShowServers));
            else if (product.IsMini) Back("Mini PC", () => Open(MiniAisle, ShowMinis));
            else if (product.Category == ComponentCategory.Charm) Back("Charms", () => Open(product.Category.ToString(), ShowCharms));
            else Back(product.Category == ComponentCategory.PowerStrip ? "Multiprises" : HardwareTexts.Name(product.Category), () => Open(product.Category.ToString(), () => ShowAisle(product.Category)));
            VisualElement sheet = _page.Box("produit");
            var stage = new ShopStage(Context, "produit__scene", true);
            sheet.Add(stage);
            stage.Show(product, Buyer);
            VisualElement texts = sheet.Box("produit__textes");
            texts.Text(product.Name, "produit__nom");
            texts.Text(Local(product.Price).ToString(), "produit__prix");
            foreach ((string label, string value) in Details(product)) Detail(texts, label, value);
            ShowRank(texts, product);
            string locked = _advisor.LockText(product), conflict = _advisor.ConflictText(product);
            Verdict(texts, locked != null ? $"{locked} demandé" : conflict ?? (product.Category == ComponentCategory.PowerStrip ? "Se branche à une prise murale" : product.Category == ComponentCategory.Charm ? "S'accroche à tous vos PC" : product.IsServer ? "Compatible avec votre serveur" : "Compatible avec votre PC"),
                locked != null ? "lock" : conflict != null ? "triangle-alert" : "check", locked != null || conflict != null);
            if (locked == null) texts.IconButton("shopping-cart", "Ajouter au panier", "bouton bouton--boutique bouton--grand", () => _cart.Add(product)).Named("produit-ajouter");

            ProductDefinition[] others = ProductCatalog.All.Where(other => other != product && other.Category == product.Category && other.IsServer == product.IsServer && other.IsMini == product.IsMini)
                .OrderBy(other => Math.Abs(other.Price.Cents - product.Price.Cents)).Take(ShopShelves.PerShelf).OrderBy(other => other.Price.Cents).ToArray();
            if (others.Length == 0) return;
            Section("Dans les mêmes prix");
            _shelves.Show(_page, others, product.Category == ComponentCategory.Charm);
        }

        private static void Detail(VisualElement parent, string label, string value)
        {
            VisualElement row = parent.Box("produit__ligne");
            row.Text(label, "produit__libelle");
            row.Text(value, "produit__valeur");
        }

        private static void Verdict(VisualElement parent, string text, string icon, bool isAlert)
        {
            VisualElement verdict = parent.Box("produit__verdict");
            verdict.EnableInClassList("produit__verdict--alerte", isAlert);
            verdict.Icon(icon, "produit__verdict-ico");
            verdict.Text(text, "produit__verdict-texte").Named("produit-verdict");
        }

        /// <summary>Situe la pièce entre la plus faible et la plus forte de son rayon, avec un repère sur celle déjà montée.</summary>
        private void ShowRank(VisualElement parent, ProductDefinition product)
        {
            double best = ProductCatalog.All.Where(other => other.Category == product.Category && other.IsServer == product.IsServer).Max(ShopAdvisor.Strength), own = ShopAdvisor.Strength(product);
            if (own <= 0 || best <= 0) return;
            ProductDefinition mounted = Buyer.Hardware.CurrentFor(product.IsServer)?.Build.Installed(product.Category)?.Product;
            VisualElement rank = parent.Box("rang").Named("produit-rang");
            VisualElement bar = rank.Box("rang__barre");
            bar.Box("rang__plein").style.width = Length.Percent(Part(own, best));
            if (mounted != null && mounted != product) bar.Box("rang__repere").style.left = Length.Percent(Part(ShopAdvisor.Strength(mounted), best));
            string text = mounted == null ? "Comparé à la meilleure pièce du rayon" : mounted == product ? "C'est la pièce montée dans votre machine"
                : own > ShopAdvisor.Strength(mounted) && ShopAdvisor.Strength(mounted) > 0 ? $"{own / ShopAdvisor.Strength(mounted):0.#} fois votre {mounted.Name}" : own < ShopAdvisor.Strength(mounted) ? $"Moins forte que votre {mounted.Name}" : $"Aussi forte que votre {mounted.Name}";
            rank.Text(text, "rang__texte");
        }

        /// <summary>D'une gamme à l'autre la puissance est multipliée par mille : la racine garde les petites pièces visibles.</summary>
        private static float Part(double value, double best) => Mathf.Clamp((float)Math.Pow(value / best, 0.3) * 100f, 2f, 100f);

        private static IEnumerable<(string, string)> Details(ProductDefinition product)
        {
            if (ComputerBuild.IsCord(product.Category)) yield return ("Longueur", $"{product.LengthMm / 1000}\u00A0m");
            if (product.Category == ComponentCategory.PowerStrip)
            {
                yield return ("Prises", product.Outlets.ToString());
                yield return ("Câble", $"{product.LengthMm / 1000}\u00A0m");
            }
            if (product.Compute > 0) yield return ("Puissance de calcul", HardwareTexts.Compute(product.Compute));
            if (product.Socket != null) yield return ("Support", product.Socket);
            if (product.MemoryType != null) yield return ("Mémoire", product.MemoryType);
            if (product.Gigabytes > 0) yield return ("Capacité", $"{product.Gigabytes}\u00A0Go");
            if (product.WattsUsed > 0) yield return ("Consommation", $"{product.WattsUsed}\u00A0W");
            if (product.Category == ComponentCategory.Cooler) yield return ("Refroidit jusqu'à", $"{product.Capacity}\u00A0W");
            if (product.Category == ComponentCategory.PowerSupply) yield return ("Fournit", $"{product.Capacity}\u00A0W");
            if (!product.IsServer && (product.Category == ComponentCategory.Case || product.Category == ComponentCategory.Motherboard)) yield return ("Format", product.Format == BoardFormat.Compact ? "Compact" : "Standard");
            if (!product.IsServer && product.Category == ComponentCategory.Case) yield return ("Carte graphique", $"{product.LengthMm}\u00A0mm au plus");
            if (!product.IsServer && product.Category == ComponentCategory.GraphicsCard) yield return ("Longueur", $"{product.LengthMm}\u00A0mm");
            if (!product.IsServer && product.Category == ComponentCategory.Processor) yield return ("Affichage intégré", product.HasGraphics ? "Oui" : "Non, carte graphique obligatoire");
            if (product.Category == ComponentCategory.Charm)
            {
                yield return ("Se pose sur", "Tous les PC, même allumés");
                yield return ("Puissance", "Aucun effet, c'est pour le style");
            }
            if (product.RequiredLevel > 1) yield return ("Niveau", product.RequiredLevel.ToString());
        }

        // ---------- Caisse ----------

        private Money Local(Money price) => Buyer.Progress.Local(price);

        private void Order(IGameCommand order) => Context.Send(_friend.HasValue ? new ActForCommand(_friend.Value, order) : order);

        public override void OnOrdered() => _cart.Clear(); // seulement quand la partie a accepté la commande

        // ---------- Pour qui ----------

        /// <summary>Celui qui paie et qui reçoit les colis : le joueur, ou un ami qui l'y a autorisé.</summary>
        private IReadOnlyPlayerProfile Buyer => _friend.HasValue && Context.Game.Gateway.TryGetProfile(_friend.Value, out IReadOnlyPlayerProfile host) ? host : Profile;

        private PlayerId[] Hosts() => Multiplayer.Current == null ? Array.Empty<PlayerId>() : Multiplayer.Current.Game.Players.Where(id => id != Profile.Id
            && Context.Game.Gateway.TryGetProfile(id, out IReadOnlyPlayerProfile host) && host.Access.Allows(Profile.Id, AccessRight.Buy)).ToArray();

        /// <summary>Au-dessus de la caisse : « Pour moi », puis chaque ami qui nous confie ses achats.</summary>
        private void ShowBuyers()
        {
            PlayerId[] hosts = Hosts();
            if (_friend.HasValue && !hosts.Contains(_friend.Value)) _friend = null;
            _buyers.Clear();
            _buyers.Show(hosts.Length > 0);
            if (hosts.Length > 0) AddBuyer(null, "Pour moi", "moi");
            foreach (PlayerId host in hosts) AddBuyer(host, "Pour " + FriendTexts.NameOf(host), host.Value.ToString());
        }

        private void AddBuyer(PlayerId? friend, string text, string name)
        {
            Button button = _buyers.Button(text, "caisse__acheteur", () =>
            {
                _friend = friend;
                Refresh();
            }).Named("acheter-pour-" + name);
            button.EnableInClassList("caisse__acheteur--choisi", _friend == friend);
        }
    }
}
