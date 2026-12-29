using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Immobilier : les quatre locaux du quartier, et le déménagement vers le suivant.</summary>
    internal sealed class PropertyApp : DesktopApp
    {
        private const int ShownProducts = 6;

        private VisualElement _list;
        private VisualElement _photo;
        private Label _name;
        private Label _pitch;
        private VisualElement _figures;
        private Label _productsTitle;
        private VisualElement _products;
        private VisualElement _foot;
        private Premises _shown;
        private bool _isChosen;
        private bool _isConfirming;

        public override string Id => "immobilier";
        public override string Title => "Immobilier";
        public override Vector2 Size => new Vector2(1240f, 800f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("immobilier");
            VisualElement left = body.Box("immobilier__liste");
            left.Text("À vendre", "titre-app");
            _list = left.Box("immobilier__locaux");
            left.Text("Vous déménagez d'un local au suivant. Vos PC, vos pièces et votre IA viennent avec vous.", "note");

            VisualElement sheet = body.Box("immobilier__annonce");
            _photo = sheet.Box("immobilier__photo");
            VisualElement text = sheet.Box("immobilier__texte");
            _name = text.Text("", "immobilier__nom").Named("immobilier-nom");
            _pitch = text.Text("", "immobilier__pitch");
            _figures = text.Box("immobilier__chiffres");
            _productsTitle = text.Text("", "etiquette");
            _products = text.Box("immobilier__pieces");
            _foot = sheet.Box("immobilier__pied");
        }

        public override void RefreshMoney() => ShowFoot();

        public override void Refresh()
        {
            if (!_isChosen) _shown = PremisesCatalog.Next(Profile.Progress.Premises)?.Premises ?? Profile.Progress.Premises;
            _list.Clear();
            foreach (PremisesDefinition site in PremisesCatalog.In(Here.Region)) ShowTile(site);
            ShowSheet();
        }

        private PremisesDefinition Here => PremisesCatalog.Get(Profile.Progress.Premises);

        private void ShowTile(PremisesDefinition site)
        {
            Premises current = Profile.Progress.Premises;
            Button tile = _list.Button("", "local", () => Choose(site.Premises)).Named($"local-{(int)site.Premises}");
            tile.EnableInClassList("local--choisi", site.Premises == _shown);
            tile.Box("local__photo").style.backgroundImage = Context.Art.Premises(site.Premises);
            tile.ElementAt(0).pickingMode = PickingMode.Ignore;
            VisualElement texts = tile.Box("local__textes");
            texts.pickingMode = PickingMode.Ignore;
            texts.Text(HardwareTexts.Name(site.Premises), "local__nom");
            texts.Text(site.Premises == current ? "Vous êtes ici" : site.Tier < Here.Tier ? "Ancien local" : site.Price.ToString(), site.Premises == current ? "local__etat local__etat--ici" : "local__etat");
        }

        private void Choose(Premises premises)
        {
            _isChosen = true;
            _isConfirming = false;
            _shown = premises;
            Refresh();
        }

        private void ShowSheet()
        {
            PremisesDefinition site = PremisesCatalog.Get(_shown);
            PlayerSpaceView space = Context.Game.Spaces.First(item => item.Premises == _shown);
            _photo.style.backgroundImage = Context.Art.Premises(_shown);
            _name.text = HardwareTexts.Name(_shown);
            _pitch.text = Pitch(_shown);

            int sockets = space.Layout.Sockets.Count(socket => socket.Kind == SocketKind.Power && socket.ExtraRank == 0);
            _figures.Clear();
            Figure("Surface", $"{space.Area}\u00A0m²");
            Figure("Prises", $"{sockets}, jusqu'à {sockets + space.Layout.MaxExtraSockets}");
            Figure("Puissance", $"jusqu'à {EnergyTexts.Watts(site.Capacities[site.Capacities.Count - 1])}");
            if (site.RequiredVersion > 0) Figure("Il faut une IA", $"version {site.RequiredVersion}");
            else if (site.AirConditioners >= 0) Figure("Climatiseurs", site.AirConditioners.ToString());
            else Figure("Refroidissement", "inutile");

            ProductDefinition[] unlocked = ProductCatalog.All.Where(product => product.RequiredRegion <= site.Region && PremisesCatalog.Get(product.RequiredPremises).Tier == site.Tier).OrderByDescending(product => product.Price.Cents).ToArray();
            bool hasNews = site.Tier > 0 && unlocked.Length > 0;
            _productsTitle.text = $"{unlocked.Length} composants débloqués";
            _productsTitle.Show(hasNews);
            _products.Clear();
            if (hasNews)
                foreach (ProductDefinition product in unlocked.Take(ShownProducts))
                {
                    VisualElement card = _products.Box("immobilier__piece");
                    card.Photo(Context.Art, product, "immobilier__piece-photo");
                    card.Text(product.Name, "immobilier__piece-nom");
                }
            ShowFoot();
        }

        private void Figure(string label, string value)
        {
            VisualElement box = _figures.Box("devis__case");
            box.Text(label, "devis__titre");
            box.Text(value, "devis__valeur immobilier__valeur");
        }

        private void ShowFoot()
        {
            _foot.Clear();
            Premises current = Profile.Progress.Premises;
            PremisesDefinition site = PremisesCatalog.Get(_shown);
            if (site.Tier <= Here.Tier)
            {
                _foot.Text(_shown == current ? "Vous habitez ici." : "Vous avez quitté ce local.", "immobilier__situation");
                return;
            }
            if (site.Tier > Here.Tier + 1)
            {
                _foot.Icon("lock", "immobilier__verrou");
                _foot.Text($"Emménagez d'abord ici : {HardwareTexts.Name((Premises)((int)_shown - 1)).ToLowerInvariant()}.", "immobilier__situation");
                return;
            }
            if (_isConfirming)
            {
                _foot.Text($"L'installation électrique, les prises ajoutées{(Here.AirConditioners < 0 ? " " : ", le ventilateur et les climatiseurs ")}restent dans l'ancien local.", "immobilier__situation");
                _foot.Button("Annuler", "bouton bouton--discret bouton--grand", () => Confirm(false)).Named("immobilier-annuler");
                _foot.IconButton("truck", "Déménager", "bouton bouton--principal bouton--grand immobilier__acheter", () => Context.Send(new MoveCommand())).Named("immobilier-confirmer");
                return;
            }
            CommandResult canMove = Profile.CanMove();
            Money missing = site.Price - Profile.Wallet.Balance;
            _foot.Text(site.Price.ToString(), "immobilier__prix");
            _foot.Text(canMove.IsAccepted ? "Payé en une fois" : canMove.Reason == RejectionReason.NotEnoughMoney ? $"Il vous manque {missing}" : RejectionTexts.For(canMove.Reason), "immobilier__situation");
            _foot.Button("Acheter et emménager", "bouton bouton--principal bouton--grand immobilier__acheter", () => Confirm(true)).Named("immobilier-acheter").SetEnabled(canMove.IsAccepted);
        }

        private void Confirm(bool confirming)
        {
            _isConfirming = confirming;
            ShowFoot();
        }

        private static string Pitch(Premises premises)
        {
            switch (premises)
            {
                case Premises.Garage: return "Un vrai atelier, avec un portail, un établi et des étagères. De la place pour aligner vos premiers PC.";
                case Premises.Warehouse: return "Deux niveaux sous une charpente en acier : les serveurs et leur quai en bas, vos PC à l'étage. Un chariot élévateur est fourni.";
                case Premises.DataCenter: return "Une rangée de huit serveurs, un étage pour vos PC et une façade vitrée. Le lieu fait pour les plus grandes IA.";
                case Premises.SmallChalet: return "Un mazot de mélèze aux volets rouges : le feu en bas, la chambre en haut et un balcon face aux sommets.";
                case Premises.LargeChalet: return "Pierre et colombages, une verrière sur deux étages, une grande cheminée, et un bain nordique fumant sur le balcon.";
                case Premises.Refuge: return "Le quai et les serveurs en bas, vos PC à l'étage. Le chariot élévateur connaît déjà le chemin.";
                case Premises.Observatory: return "Trois étages et un ascenseur : huit serveurs en bas, un atelier et son équipe au premier, votre chambre sous une coupole étoilée.";
                case Premises.SmallVilla: return "Un séjour ouvert sur la terrasse et la piscine. En haut, votre chambre et son balcon sur le lagon : la baie vitrée coulisse.";
                case Premises.LargeVilla: return "Un séjour haut de deux étages, une piscine à débordement et, en haut, l'aquarium, la suite et son grand balcon.";
                case Premises.Marina: return "Les serveurs et leur quai en bas, vos PC à l'étage, et une place au ponton pour le plus gros des bateaux.";
                case Premises.LagoonPalace: return "Trois étages et un ascenseur : huit serveurs en bas, un atelier et son équipe au premier, votre chambre face à l'océan.";
                case Premises.GreatHouse: return "Une demeure de bois sombre grande comme trois villas : vos PC autour du jardin sec, l'atelier de l'entreprise, et votre chambre en haut.";
                case Premises.CastleOffice: return "Un vrai château aux toits recourbés. Six postes d'atelier et de livraison, deux ingénieurs, et une salle où aligner vos tours.";
                case Premises.RobotFactory: return "Une nef d'acier et de verre : les serveurs et leur quai en bas, une longue ligne de montage, et les bureaux au-dessus.";
                case Premises.SkyTower: return "Le siège de votre empire, au pied d'une tour de quarante étages. Une équipe de vingt et une personnes, et la ville entière sous vos fenêtres.";
                default: return "Là où tout commence : un lit, un bureau, un vieil ordinateur et trop peu de prises.";
            }
        }
    }
}
