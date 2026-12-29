using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Région : partir s'installer sur une autre carte. C'est une renaissance, alors tout ce que l'on garde ou laisse est écrit avant de choisir.</summary>
    internal sealed class RegionApp : DesktopApp
    {
        private VisualElement _photo;
        private Label _name;
        private Label _pitch;
        private VisualElement _columns;
        private VisualElement _foot;
        private bool _isConfirming;

        public override string Id => "region";
        public override string Title => "Région";
        public override Vector2 Size => new Vector2(1240f, 860f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("region");
            _photo = body.Box("region__photo");
            VisualElement titles = _photo.Box("region__titres");
            _name = titles.Text("", "region__nom").Named("region-nom");
            _pitch = titles.Text("", "region__pitch");
            _columns = body.Box("region__colonnes");
            _foot = body.Box("region__pied");
        }

        private RegionDefinition Here => RegionCatalog.Of(Profile.Progress.Premises);
        private RegionDefinition Next => RegionCatalog.Next(Here.Region);

        public override void RefreshMoney() => ShowFoot();

        public override void Refresh()
        {
            RegionDefinition shown = Next ?? Here;
            _name.text = RegionTexts.Name(shown.Region);
            _pitch.text = RegionTexts.Pitch(shown.Region);
            _photo.style.backgroundImage = Context.Art.Landscape(shown.Region);
            _columns.Clear();
            if (Next != null)
            {
                VisualElement kept = Column("Vous emportez");
                Line(kept, "wallet", "Tout votre argent");
                Line(kept, "car", "Vos véhicules");
                Line(kept, "shirt", "Votre avatar et ses tenues");
                Line(kept, "paw-print", "Vos animaux");
                VisualElement left = Column("Vous recommencez");
                Line(left, "sparkles", "Votre IA, depuis la version 1");
                Line(left, "monitor", "Vos PC, serveurs et composants");
                Line(left, "star", "Votre niveau et vos bonus");
                Line(left, "house", "Votre local et sa décoration");
            }
            VisualElement life = Column("Là-bas");
            if (shown.IsCompany)
            {
                Line(life, "users", "Une entreprise : monteurs, livreurs, commerciaux et ingénieurs");
                Line(life, "warehouse", "Des bâtiments gigantesques, avec leur atelier dès le premier");
                Line(life, "sun", "Un climat doux, mais tant de machines chauffent : prévoyez l'air frais");
            }
            else if (shown.HasSea)
            {
                Line(life, "ship", "Des bateaux, pour livrer d'île en île");
                Line(life, "package", "Les mini PC : tout petits, très puissants, très chers");
                Line(life, "sun", "Il fait chaud : vos PC ont de nouveau besoin d'air frais");
            }
            else
            {
                Line(life, "snowflake", "Le froid refroidit vos PC : plus de climatiseur");
                Line(life, "truck", "Les habitants commandent des PC, à livrer chez eux");
            }
            Line(life, "trending-up", $"Votre IA rapporte {shown.IncomeFactor / (Next != null ? Here.IncomeFactor : 1):0} fois plus{(Next != null ? "" : " qu'en ville")}");
            Line(life, "banknote", $"Les composants coûtent {shown.PriceFactor / (Next != null ? Here.PriceFactor : 1)} fois plus cher{(Next != null ? "" : " qu'en ville")}");
            ShowFoot();
        }

        private VisualElement Column(string title)
        {
            VisualElement column = _columns.Box("region__colonne");
            column.Text(title, "region__colonne-titre");
            return column;
        }

        private static void Line(VisualElement column, string icon, string text)
        {
            VisualElement line = column.Box("region__ligne");
            line.Icon(icon, "region__ico");
            line.Text(text, "region__texte");
        }

        private void ShowFoot()
        {
            _foot.Clear();
            RegionDefinition next = Next;
            if (next == null)
            {
                _foot.Text("Vous vivez ici, au bout du voyage. Pour vous promener ailleurs, ouvrez la Carte.", "region__situation").Named("region-situation");
                return;
            }
            if (_isConfirming)
            {
                _foot.Text("Votre maison sera là-bas pour de bon. Vous pourrez toujours revenir vous promener en ville.", "region__situation region__situation--alerte");
                _foot.Button("Rester ici", "bouton bouton--discret bouton--grand", () => Confirm(false)).Named("region-annuler");
                _foot.IconButton(RegionTexts.Icon(next.Region), "Partir pour de bon", "bouton bouton--principal bouton--grand region__partir", () => Context.Send(new ChangeRegionCommand())).Named("region-confirmer");
                return;
            }
            int version = Profile.Lab.Model?.Version ?? 0;
            VisualElement conditions = _foot.Box("region__conditions");
            Condition(conditions, next.RequiredPremises == Premises.Observatory ? "Habiter l'observatoire" : $"Habiter le {HardwareTexts.Name(next.RequiredPremises).ToLowerInvariant()}", Profile.Progress.Premises == next.RequiredPremises, null);
            Condition(conditions, $"Une IA en version {next.RequiredVersion}", version >= next.RequiredVersion, version > 0 ? $"la vôtre : {version}" : null);
            Money missing = next.Price - Profile.Wallet.Balance;
            Condition(conditions, $"{next.Price} pour le terrain et {(next.IsCompany ? "la grande maison" : next.HasSea ? "la petite villa" : "le petit chalet")}", !missing.IsPositive, missing.IsPositive ? $"il manque {missing}" : null);
            _foot.IconButton(RegionTexts.Icon(next.Region), "Partir " + RegionTexts.To(next.Region), "bouton bouton--principal bouton--grand region__partir", () => Confirm(true)).Named("region-partir").SetEnabled(Profile.CanChangeRegion().IsAccepted);
        }

        private static void Condition(VisualElement parent, string text, bool isMet, string detail)
        {
            VisualElement condition = parent.Box("condition");
            condition.EnableInClassList("condition--remplie", isMet);
            condition.Box("condition__marque").Icon(isMet ? "check" : "lock", "condition__ico");
            VisualElement texts = condition.Box("condition__textes");
            texts.Text(text, "condition__texte");
            if (detail != null) texts.Text(detail, "condition__detail");
        }

        private void Confirm(bool confirming)
        {
            _isConfirming = confirming;
            ShowFoot();
        }
    }
}
