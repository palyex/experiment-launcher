using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Boutique en ligne « Vis &amp; Puces » : accueil avec kits, rayons, fiche produit, panier et suivi des colis.</summary>
    internal sealed class ShopApp : DesktopApp
    {
        private readonly List<ProductDefinition> _cart = new List<ProductDefinition>();
        private readonly Dictionary<string, Button> _aisles = new Dictionary<string, Button>();
        private EditionPage _edition;
        private bool _isOnEdition;
        private TextField _search;
        private ScrollView _page;
        private Label _balance;
        private Label _wallet;
        private Label _cartCount;
        private VisualElement _cartItems;
        private VisualElement _cartFooter;
        private VisualElement _deliveries;
        private Label _deliveryText;
        private VisualElement _deliveryGauge;
        private Action _show;
        private Label _shortage;
        private Button _order;
        private VisualElement _buyers;
        private PlayerId? _friend; // ami pour qui l'on commande, ou null pour soi
        private Filter _filter;
        private bool _isBestFirst; // rayons triés du plus puissant au moins puissant, au lieu du moins cher au plus cher
        private string _state;

        private const string ServerAisle = "serveurs", MiniAisle = "minis";

        private enum Filter
        {
            All,
            Unlocked,
            Compatible
        }

        public override string Id => "boutique";
        public override string Title => "Vis & Puces";
        public override Vector2 Size => new Vector2(1560f, 900f);

        protected override void Build(VisualElement body)
        {
            _aisles.Clear();
            _state = null;
            body.AddToClassList("boutique");
            VisualElement header = body.Box("boutique__entete");
            Button brand = header.Button("", "boutique__marque", () => Open("accueil", ShowHome));
            brand.Box("boutique__logo app--boutique").pickingMode = PickingMode.Ignore;
            brand.Text("Vis & Puces", "boutique__nom");
            VisualElement field = header.Box("recherche");
            field.Icon("search", "recherche__ico");
            _search = new TextField { name = "boutique-recherche" };
            _search.textEdition.placeholder = "Rechercher une pièce";
            _search.RegisterValueChangedCallback(change =>
            {
                if (change.newValue.Trim().Length > 0) Open(null, ShowResults);
                else Open("accueil", ShowHome);
            });
            field.Add(_search);
            VisualElement wallet = header.Box("boutique__solde");
            _wallet = wallet.Text("", "boutique__solde-titre");
            _balance = wallet.Text("", "boutique__solde-valeur").Named("boutique-solde");

            VisualElement columns = body.Box("boutique__colonnes");
            ScrollView aisles = columns.Scroll("boutique__rayons");
            Aisle(aisles, "accueil", "house", "Accueil", ShowHome);
            _edition = new EditionPage(Context, () =>
            {
                if (_isOnEdition) _show();
            });
            Aisle(aisles, "edition", "star", "Série limitée", ShowEdition);
            _aisles["edition"].AddToClassList("rayon--edition");
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                Aisle(aisles, category.ToString(), ComputerSheetView.CategoryIcon(category), HardwareTexts.Name(category), () => ShowAisle(category));

            Aisle(aisles, ComponentCategory.PowerStrip.ToString(), ComputerSheetView.CategoryIcon(ComponentCategory.PowerStrip), "Multiprises", () => ShowAisle(ComponentCategory.PowerStrip));
            Aisle(aisles, ServerAisle, "server", "Serveurs", ShowServers);
            Aisle(aisles, MiniAisle, "package", "Mini PC", ShowMinis);

            _page = columns.Scroll("boutique__page").Named("boutique-page");

            VisualElement cart = columns.Box("panier");
            VisualElement title = cart.Box("panier__entete");
            title.Icon("shopping-cart", "panier__ico");
            title.Text("Panier", "panier__titre");
            _cartCount = title.Text("", "panier__nombre");
            _buyers = cart.Box("panier__pour");
            _cartItems = cart.Scroll("panier__liste").Named("panier");
            _cartFooter = cart.Box("panier__pied");
            _deliveries = cart.Box("panier__livraison");
            VisualElement line = _deliveries.Box("panier__livraison-ligne");
            line.Icon("truck", "panier__ico");
            _deliveryText = line.Text("", "panier__livraison-texte").Named("boutique-livraisons");
            _deliveryGauge = _deliveries.Gauge("jauge--fine");

            Open("accueil", ShowHome);
        }

        public override void Refresh()
        {
            ShowBuyers();
            _wallet.text = _friend.HasValue ? "Argent de " + FriendTexts.NameOf(_friend.Value) : "Votre solde";
            _balance.text = Buyer.Wallet.Balance.ToString();
            ShowCart();

            // La page n'est refaite que si le matériel ou le niveau change : une page refaite pendant un clic le perdrait.
            string state = Buyer.Id.Value + "/" + Buyer.Progress.Level + "/" + Profile.Editions.JojoNumber + "/" + string.Join(",", Buyer.Hardware.Items.Select(item => item.Product.Id + item.Place));
            if (state == _state) return;
            _state = state;
            Vector2 scroll = _page.scrollOffset;
            _show();
            _page.schedule.Execute(() => _page.scrollOffset = scroll);
        }

        public override void RefreshMoney()
        {
            _balance.text = Buyer.Wallet.Balance.ToString();
            if (_cart.Count > 0) ShowPayment();
        }

        public override void Tick()
        {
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

        private static string Count(int parcels) => parcels == 1 ? "1 colis" : $"{parcels} colis";

        // ---------- Pages ----------

        private void Aisle(VisualElement parent, string id, string icon, string name, Action show) =>
            _aisles.Add(id, parent.IconButton(icon, name, "rayon", () => Open(id, show)).Named($"categorie-{id}"));

        private void Open(string aisle, Action show)
        {
            _show = show;
            _isOnEdition = aisle == "edition";
            if (_isOnEdition) _edition.Look();
            foreach (KeyValuePair<string, Button> entry in _aisles) entry.Value.EnableInClassList("rayon--actif", entry.Key == aisle);
            show();
            _page.scrollOffset = Vector2.zero;
        }

        private void ShowHome()
        {
            _page.Clear();
            ProductKit[] kits = ProductKit.All.Where(kit => LockText(kit) == null).ToArray();
            ProductKit best = !Buyer.Hardware.HasBuiltComputer ? kits[0] : kits.LastOrDefault(kit => Local(kit.Price) <= Buyer.Wallet.Balance) ?? kits[0];

            VisualElement banner = _page.Box("vitrine");
            VisualElement texts = banner.Box("vitrine__textes");
            texts.Text(best.Name, "vitrine__titre");
            texts.Text($"{best.Pitch} {best.ProductIds.Count} pièces compatibles, prêtes à monter.", "vitrine__detail");
            VisualElement line = texts.Box("vitrine__ligne");
            line.Button($"Ajouter le kit, {Local(best.Price)}", "bouton bouton--clair bouton--grand", () => AddKit(best)).Named("vitrine-ajouter");
            ProductDefinition[] stars = best.Products.Where(product => product.Category == ComponentCategory.Case || product.Category == ComponentCategory.GraphicsCard || product.Category == ComponentCategory.Motherboard)
                .OrderBy(product => product.Category == ComponentCategory.Case ? 1 : 0).ToArray();
            VisualElement photos = banner.Box("vitrine__photos");
            foreach (ProductDefinition product in stars) photos.Photo(Context.Art, product, "vitrine__photo");

            Button limited = _page.Button("", "affiche", () => Open("edition", ShowEdition)).Named("boutique-edition");
            VisualElement words = limited.Box("affiche__mots");
            words.Text("PC jojolebg35120", "affiche__titre");
            words.Text("Géant, tout rouge, 50 exemplaires dans le monde. Les 5 premiers sont gratuits.", "affiche__detail");
            limited.Photo(Context.Art, EditionCatalog.Jojo.Part(ComponentCategory.Case), "affiche__photo");
            foreach (VisualElement child in limited.Children()) child.pickingMode = PickingMode.Ignore;

            _page.Text("Kits complets", "boutique__section");
            ShowKits(ProductKit.All);

            _page.Text("À votre portée", "boutique__section");
            ShowGrid(ProductCatalog.All.Where(product => Buyer.CheckUnlocked(product) == RejectionReason.None)
                .OrderByDescending(product => product.RequiredLevel).ThenByDescending(product => product.Compute).ThenByDescending(product => product.Price.Cents).Take(8));

            // Ce que les prochains niveaux débloqueront ici : un but à atteindre.
            ProductDefinition[] next = ProductCatalog.All.Where(product => Buyer.CheckUnlocked(product) == RejectionReason.LevelTooLow)
                .OrderBy(product => product.RequiredLevel).ThenByDescending(product => product.Price.Cents).Take(4).ToArray();
            if (next.Length == 0) return;
            _page.Text("Bientôt débloqués", "boutique__section").Named("boutique-bientot");
            ShowGrid(next);
        }

        private void ShowEdition()
        {
            _page.Clear();
            _edition.Show(_page);
        }

        private void ShowKits(IEnumerable<ProductKit> kits)
        {
            VisualElement row = _page.Box("kits");
            foreach (ProductKit kit in kits)
            {
                string locked = LockText(kit);
                VisualElement card = row.Box("kit");
                card.EnableInClassList("kit--verrouille", locked != null);
                card.Photo(Context.Art, kit.Products.First(product => product.Category == ComponentCategory.Case), "kit__photo");
                card.Text(kit.Name, "kit__nom");
                card.Text(kit.Pitch, "kit__detail");
                card.Text($"{HardwareTexts.Compute(kit.Products.Sum(product => product.Compute))}, {kit.ProductIds.Count} pièces", "kit__detail");
                VisualElement foot = card.Box("kit__pied");
                foot.Text(Local(kit.Price).ToString(), "prix");
                if (locked != null) Lock(foot, locked);
                else foot.IconButton("plus", null, "rond", () => AddKit(kit)).Named($"kit-{kit.Id}");
            }
        }

        /// <summary>Tout ce qui va dans une baie, dans l'ordre du montage.</summary>
        private void ShowServers()
        {
            _page.Clear();
            VisualElement title = _page.Box("boutique__titre-page");
            title.Text("Serveurs", "boutique__grand-titre");
            title.Text(PremisesCatalog.Get(Buyer.Progress.Premises).HasServers ? "La baie arrive sur votre quai, les pièces devant chez vous." : "Il faut un quai et un chariot élévateur : emménagez dans l'entrepôt.", "boutique__sous-titre");
            _page.Text("Serveurs complets", "boutique__section");
            ShowKits(ProductKit.Servers);
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                ProductDefinition[] parts = ProductCatalog.All.Where(product => product.IsServer && product.Category == category).OrderBy(product => product.Price.Cents).ToArray();
                if (parts.Length == 0) continue;
                _page.Text(HardwareTexts.Name(category, true), "boutique__section");
                ShowGrid(parts);
            }
        }

        /// <summary>Les mini PC ont leurs propres pièces, qui ne vont pas dans un grand boîtier : elles restent ensemble.</summary>
        private void ShowMinis()
        {
            _page.Clear();
            VisualElement title = _page.Box("boutique__titre-page");
            title.Text("Mini PC", "boutique__grand-titre");
            title.Text(RegionCatalog.Of(Buyer.Progress.Premises).HasSea ? "Trois fois plus petits qu'un PC, faciles à transporter, et leurs pièces ne vont qu'entre elles." : "Trois fois plus petits qu'un PC. Ils se vendent seulement aux îles.", "boutique__sous-titre");
            _page.Text("Mini PC complets", "boutique__section");
            ShowKits(ProductKit.Minis);
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                ProductDefinition[] parts = ProductCatalog.All.Where(product => product.IsMini && product.Category == category).OrderBy(product => product.Price.Cents).ToArray();
                if (parts.Length == 0) continue;
                _page.Text(HardwareTexts.Name(category), "boutique__section");
                ShowGrid(parts);
            }
        }

        private void ShowAisle(ComponentCategory category)
        {
            _page.Clear();
            ProductDefinition[] products = ProductCatalog.All.Where(product => product.Category == category && !product.IsServer && !product.IsMini).OrderBy(product => product.Price.Cents).ToArray();
            VisualElement title = _page.Box("boutique__titre-page");
            title.Text(HardwareTexts.Name(category), "boutique__grand-titre");
            ProductDefinition[] shown = products.Where(IsShown).ToArray();
            title.Text(shown.Length == products.Length ? $"{products.Length} modèles" : $"{shown.Length} sur {products.Length} modèles", "boutique__sous-titre");
            VisualElement filters = title.Box("filtres");
            AddFilter(filters, Filter.All, "Tout");
            AddFilter(filters, Filter.Unlocked, "Débloqués");
            if (category != ComponentCategory.PowerStrip && Buyer.Hardware.CurrentFor(false) != null) AddFilter(filters, Filter.Compatible, "Pour mon PC");
            if (shown.Length == 0) _page.Text("Rien ne correspond pour l'instant. Choisissez « Tout » pour voir ce qui vous attend.", "boutique__vide");
            if (products.Any(product => Strength(product) > 0))
            {
                VisualElement orders = title.Box("filtres filtres--tri");
                AddOrder(orders, false, "Prix");
                AddOrder(orders, true, "Puissance");
            }
            ShowGrid(_isBestFirst ? shown.OrderByDescending(Strength) : shown);
        }

        private void AddOrder(VisualElement parent, bool isBestFirst, string text)
        {
            Button button = parent.Button(text, "filtre", () =>
            {
                _isBestFirst = isBestFirst;
                _show();
            }).Named(isBestFirst ? "tri-puissance" : "tri-prix");
            button.EnableInClassList("filtre--actif", _isBestFirst == isBestFirst);
        }

        /// <summary>Ce qui fait la force d'une pièce dans son rayon : calcul, watts ou gigaoctets.</summary>
        private static double Strength(ProductDefinition product) =>
            product.Compute > 0 ? product.Compute : product.Category == ComponentCategory.Cooler || product.Category == ComponentCategory.PowerSupply ? product.Capacity : product.Gigabytes;

        private bool IsShown(ProductDefinition product) => _filter == Filter.All || LockText(product) == null && (_filter == Filter.Unlocked || ConflictText(product) == null);

        private void AddFilter(VisualElement parent, Filter filter, string text)
        {
            Button button = parent.Button(text, "filtre", () =>
            {
                _filter = filter;
                _show();
            }).Named($"filtre-{filter}");
            button.EnableInClassList("filtre--actif", _filter == filter);
        }

        private void ShowResults()
        {
            _page.Clear();
            string query = _search.value.Trim();
            ProductDefinition[] found = ProductCatalog.All.Where(product => Contains(product.Name, query) || Contains(HardwareTexts.Name(product.Category, product.IsServer), query) || product.IsServer && Contains("serveur", query) || Contains(HardwareTexts.Specs(product), query)).ToArray();
            VisualElement title = _page.Box("boutique__titre-page");
            title.Text($"Résultats pour « {query} »", "boutique__grand-titre");
            title.Text(found.Length == 0 ? "Aucune pièce trouvée. Essayez un nom, comme Nivor, ou un support, comme A4." : $"{found.Length} pièces", "boutique__sous-titre");
            ShowGrid(found);
        }

        private static bool Contains(string text, string query) => text.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;

        private void ShowGrid(IEnumerable<ProductDefinition> products)
        {
            VisualElement grid = _page.Box("grille");
            foreach (ProductDefinition product in products)
            {
                VisualElement card = grid.Button("", "article", () => Open(AisleOf(product), () => ShowProduct(product))).Named($"article-{product.Id}");
                VisualElement frame = card.Box("article__cadre");
                frame.pickingMode = PickingMode.Ignore;
                frame.Photo(Context.Art, product, "article__photo");
                string locked = LockText(product), conflict = ConflictText(product);
                card.EnableInClassList("article--verrouille", locked != null);
                if (locked == null && conflict != null) frame.Text("Incompatible", "article__alerte");
                if (product.Compute > 0) frame.Text(HardwareTexts.Compute(product.Compute), "article__calcul");
                int owned = Buyer.Hardware.Items.Count(item => item.Product == product);
                if (owned > 0) frame.Text(owned == 1 ? "Déjà chez vous" : $"{owned} chez vous", "article__possede");
                card.Text(product.Name, "article__nom");
                card.Text(HardwareTexts.Specs(product), "article__fiche");
                VisualElement foot = card.Box("article__pied");
                foot.pickingMode = PickingMode.Ignore;
                foot.Text(Local(product.Price).ToString(), "prix");
                if (locked != null) Lock(foot, locked);
                else foot.IconButton("plus", null, "rond", () => Add(product)).Named($"acheter-{product.Id}");
            }
        }

        private static string AisleOf(ProductDefinition product) => product.IsServer ? ServerAisle : product.Category.ToString();

        private void ShowProduct(ProductDefinition product)
        {
            _page.Clear();
            _page.IconButton("arrow-left", product.IsServer ? "Serveurs" : HardwareTexts.Name(product.Category), "lien", () =>
            {
                if (product.IsServer) Open(ServerAisle, ShowServers);
                else Open(product.Category.ToString(), () => ShowAisle(product.Category));
            }).Named("produit-retour");
            VisualElement sheet = _page.Box("produit");
            sheet.Box("produit__cadre").Photo(Context.Art, product, "produit__photo");
            VisualElement texts = sheet.Box("produit__textes");
            texts.Text(product.Name, "produit__nom");
            texts.Text(Local(product.Price).ToString(), "produit__prix");
            foreach ((string label, string value) in Details(product))
            {
                VisualElement row = texts.Box("produit__ligne");
                row.Text(label, "produit__libelle");
                row.Text(value, "produit__valeur");
            }
            ShowRank(texts, product);
            string locked = LockText(product), conflict = ConflictText(product);
            VisualElement verdict = texts.Box("produit__verdict");
            verdict.EnableInClassList("produit__verdict--alerte", locked != null || conflict != null);
            verdict.Icon(locked != null ? "lock" : conflict != null ? "triangle-alert" : "check", "produit__verdict-ico");
            verdict.Text(locked != null ? $"{locked} demandé" : conflict ?? (product.Category == ComponentCategory.PowerStrip ? "Se branche à une prise murale" : product.IsServer ? "Compatible avec votre serveur" : "Compatible avec votre PC"), "produit__verdict-texte").Named("produit-verdict");
            if (locked == null) texts.IconButton("shopping-cart", "Ajouter au panier", "bouton bouton--boutique bouton--grand", () => Add(product)).Named("produit-ajouter");

            ProductDefinition[] others = ProductCatalog.All.Where(other => other != product && other.Category == product.Category && other.IsServer == product.IsServer)
                .OrderBy(other => Math.Abs(other.Price.Cents - product.Price.Cents)).Take(4).OrderBy(other => other.Price.Cents).ToArray();
            if (others.Length == 0) return;
            _page.Text("Dans la même gamme de prix", "boutique__section");
            ShowGrid(others);
        }

        /// <summary>Situe la pièce entre la plus faible et la plus forte de son rayon, avec un repère sur celle déjà montée.</summary>
        private void ShowRank(VisualElement parent, ProductDefinition product)
        {
            double best = ProductCatalog.All.Where(other => other.Category == product.Category && other.IsServer == product.IsServer).Max(Strength), own = Strength(product);
            if (own <= 0 || best <= 0) return;
            ProductDefinition mounted = Buyer.Hardware.CurrentFor(product.IsServer)?.Build.Installed(product.Category)?.Product;
            VisualElement rank = parent.Box("rang").Named("produit-rang");
            VisualElement bar = rank.Box("rang__barre");
            bar.Box("rang__plein").style.width = Length.Percent(Part(own, best));
            if (mounted != null && mounted != product) bar.Box("rang__repere").style.left = Length.Percent(Part(Strength(mounted), best));
            string text = mounted == null ? "Comparé à la meilleure pièce du rayon" : mounted == product ? "C'est la pièce montée dans votre machine"
                : own > Strength(mounted) && Strength(mounted) > 0 ? $"{own / Strength(mounted):0.#} fois votre {mounted.Name}" : own < Strength(mounted) ? $"Moins forte que votre {mounted.Name}" : $"Aussi forte que votre {mounted.Name}";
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
            yield return ("Niveau", product.RequiredLevel.ToString());
        }

        private static void Lock(VisualElement parent, string text)
        {
            VisualElement chip = parent.Box("verrou");
            chip.pickingMode = PickingMode.Ignore;
            chip.Icon("lock", "verrou__ico");
            chip.Text(text, "verrou__texte");
        }

        private string LockText(ProductDefinition product)
        {
            switch (Buyer.CheckUnlocked(product))
            {
                case RejectionReason.RegionMissing: return RegionTexts.Lock(product.RequiredRegion);
                case RejectionReason.PremisesMissing: return HardwareTexts.Name(PlaceFor(product.RequiredPremises));
                case RejectionReason.LevelTooLow: return $"Niveau {product.RequiredLevel}";
                default: return null;
            }
        }

        /// <summary>Dans la région du joueur, le local assez grand pour ce composant.</summary>
        private Premises PlaceFor(Premises required) => PremisesCatalog.Equivalent(required, PremisesCatalog.Get(Buyer.Progress.Premises).Region);

        private string LockText(ProductKit kit) => kit.RequiredRegion > PremisesCatalog.Get(Buyer.Progress.Premises).Region ? RegionTexts.Lock(kit.RequiredRegion)
            : !PremisesCatalog.Reaches(Buyer.Progress.Premises, kit.RequiredPremises) ? HardwareTexts.Name(PlaceFor(kit.RequiredPremises))
            : Buyer.Progress.Level < kit.RequiredLevel ? $"Niveau {kit.RequiredLevel}" : null;

        /// <summary>Prévient avant l'achat si la pièce ne va pas avec ce qui est déjà monté.</summary>
        private string ConflictText(ProductDefinition product)
        {
            RejectionReason reason = Buyer.Hardware.CurrentFor(product.IsServer)?.Build.CheckFit(product) ?? RejectionReason.None;
            return reason == RejectionReason.None ? null : (product.IsServer ? "Avec votre serveur, " : "Avec votre PC, ") + RejectionTexts.Conflict(reason);
        }

        // ---------- Panier ----------

        private void AddKit(ProductKit kit)
        {
            // Les câbles déjà choisis restent : un kit n'en contient pas.
            _cart.RemoveAll(product => !ComputerBuild.IsCord(product.Category));
            _cart.InsertRange(0, kit.Products);
            ShowCart();
        }

        private void Add(ProductDefinition product)
        {
            if (_cart.Count >= PlayerHardware.ParcelSlots) Context.Game.Notifications.Post($"Une livraison contient {PlayerHardware.ParcelSlots} colis au plus.");
            else _cart.Add(product);
            ShowCart();
        }

        private void ShowCart()
        {
            _cartCount.text = _cart.Count > 0 ? _cart.Count.ToString() : "";
            _cartCount.Show(_cart.Count > 0);
            _cartItems.Clear();
            _cartFooter.Clear();
            _cartFooter.Show(_cart.Count > 0);
            if (_cart.Count == 0)
            {
                _cartItems.Text("Ajoutez des pièces, ou un kit complet pour aller vite.", "panier__vide");
                return;
            }
            foreach (IGrouping<ProductDefinition, ProductDefinition> same in _cart.GroupBy(item => item))
            {
                ProductDefinition product = same.Key;
                int count = same.Count();
                VisualElement row = _cartItems.Box("panier__article");
                row.Photo(Context.Art, product, "panier__photo");
                VisualElement texts = row.Box("panier__textes");
                texts.Text(product.Name, "panier__nom");
                texts.Text((count > 1 ? $"{count} × " : "") + Local(product.Price), "panier__prix");
                row.IconButton("plus", null, "panier__retirer", () => Add(product)).Named($"panier-plus-{product.Id}");
                row.IconButton("x", null, "panier__retirer", () =>
                {
                    _cart.Remove(product);
                    ShowCart();
                }).Named($"panier-moins-{product.Id}");
            }
            ProductDefinition[] cords = MissingCords();
            if (cords.Length > 0)
            {
                VisualElement tip = _cartFooter.Box("panier__conseil").Named("panier-cables");
                string machine = _cart.Any(product => product.IsServer) ? "brancher ce serveur" : "brancher ce PC";
                tip.Text(cords.Length == 2 ? $"Pour {machine}, il faut aussi un câble d'alimentation et un câble internet."
                    : $"Pour {machine}, il faut aussi {HardwareTexts.WithArticle(cords[0].Category).Replace("le ", "un ")}.", "panier__conseil-texte");
                tip.IconButton("plus", $"Ajouter, {cords.Aggregate(Money.Zero, (sum, product) => sum + Local(product.Price))}", "bouton bouton--clair", () =>
                {
                    foreach (ProductDefinition cord in cords) Add(cord);
                }).Named("panier-ajouter-cables");
            }
            VisualElement line = _cartFooter.Box("panier__total");
            line.Text("Total", "panier__total-titre");
            line.Text(Total.ToString(), "panier__total-valeur").Named("panier-total");
            _shortage = _cartFooter.Text("", "panier__manque");
            _order = _cartFooter.IconButton("truck", "Commander", "bouton bouton--boutique bouton--grand", Order).Named("panier-commander");
            ShowPayment();
        }

        private Money Local(Money price) => Buyer.Progress.Local(price);
        private Money Total => _cart.Aggregate(Money.Zero, (sum, product) => sum + Local(product.Price));

        private void ShowPayment()
        {
            bool canPay = Total <= Buyer.Wallet.Balance;
            _shortage.text = canPay ? "" : $"Il vous manque {Total - Buyer.Wallet.Balance}.";
            _shortage.Show(!canPay);
            _order.SetEnabled(canPay);
        }

        /// <summary>Le panier contient un boîtier : on rappelle les câbles que le joueur n'a ni commandés ni déjà chez lui.</summary>
        private ProductDefinition[] MissingCords()
        {
            if (_cart.All(product => product.Category != ComponentCategory.Case)) return Array.Empty<ProductDefinition>();
            return new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable }
                .Where(category => _cart.All(product => product.Category != category) && Buyer.Hardware.Items.All(item => item.Product.Category != category))
                .Select(category => ProductCatalog.All.Where(product => product.Category == category).OrderBy(product => product.Price.Cents).Skip(1).First()).ToArray(); // la longueur du milieu convient presque partout
        }

        private void Order()
        {
            var order = new OrderCommand(_cart.Select(product => product.Id).ToArray());
            Context.Send(_friend.HasValue ? new ActForCommand(_friend.Value, order) : (IGameCommand)order);
        }

        public override void OnOrdered() => _cart.Clear(); // seulement quand la partie a accepté la commande

        // ---------- Pour qui ----------

        /// <summary>Celui qui paie et qui reçoit les colis : le joueur, ou un ami qui l'y a autorisé.</summary>
        private IReadOnlyPlayerProfile Buyer => _friend.HasValue && Context.Game.Gateway.TryGetProfile(_friend.Value, out IReadOnlyPlayerProfile host) ? host : Profile;

        private PlayerId[] Hosts() => Multiplayer.Current == null ? Array.Empty<PlayerId>() : Multiplayer.Current.Game.Players.Where(id => id != Profile.Id
            && Context.Game.Gateway.TryGetProfile(id, out IReadOnlyPlayerProfile host) && host.Access.Allows(Profile.Id, AccessRight.Buy)).ToArray();

        /// <summary>Au-dessus du panier : « Pour moi », puis chaque ami qui nous confie ses achats.</summary>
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
            Button button = _buyers.Button(text, "panier__acheteur", () =>
            {
                _friend = friend;
                Refresh();
            }).Named("acheter-pour-" + name);
            button.EnableInClassList("panier__acheteur--choisi", _friend == friend);
        }
    }
}
