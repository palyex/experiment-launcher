using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>La Bonne Puce : vente d'occasion. À gauche les PC du joueur, à droite l'annonce choisie et les messages des acheteurs.</summary>
    internal sealed class MarketApp : DesktopApp
    {
        private readonly List<(Label Label, IReadOnlyOffer Offer)> _times = new List<(Label, IReadOnlyOffer)>();
        private ScrollView _list;
        private ScrollView _page;
        private Label _sold;
        private Label _views;
        private int _chosen;
        private AskingPrice _asking = AskingPrice.Fair;

        public override string Id => "occasion";
        public override string Title => "La Bonne Puce";
        public override Vector2 Size => new Vector2(1240f, 800f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("occasion");
            VisualElement side = body.Box("occasion__cote");
            side.Text("La Bonne Puce", "titre-app");
            _sold = side.Text("", "occasion__ventes").Named("occasion-ventes");
            _list = side.Scroll("occasion__liste");
            _page = body.Scroll("occasion__page");
        }

        private IReadOnlyComputer Chosen
        {
            get
            {
                IReadOnlyList<IReadOnlyComputer> computers = Profile.Hardware.Computers;
                // Sans choix : d'abord un PC pour lequel quelqu'un a écrit.
                return Profile.Hardware.FindComputer(_chosen) ?? computers.FirstOrDefault(item => Profile.Market.Find(item.Id)?.Offers.Count > 0) ?? computers.FirstOrDefault();
            }
        }

        public override void Refresh()
        {
            IReadOnlyPlayerMarket market = Profile.Market;
            IReadOnlyComputer chosen = Chosen;
            if (chosen != null) _chosen = chosen.Id;
            _sold.text = market.Sold == 0 ? "Revendez les PC dont vous ne voulez plus." : market.Sold == 1 ? "1 PC vendu" : $"{market.Sold} PC vendus";
            _times.Clear();
            _views = null;
            _list.Clear();
            foreach (IReadOnlyComputer item in Profile.Hardware.Computers) AddTile(item, item == chosen);
            Vector2 place = _page.scrollOffset;
            _page.Clear();
            if (chosen == null) ShowEmpty();
            else ShowListing(chosen, market.Find(chosen.Id));
            _page.scrollOffset = place;
            Tick();
        }

        public override void Tick()
        {
            foreach ((Label label, IReadOnlyOffer offer) in _times) label.text = $"Attend encore {Ui.Duration(offer.SecondsLeft)}";
            IReadOnlyListing listing = Profile.Market.Find(_chosen);
            if (_views != null && listing != null) _views.text = listing.Views < 2 ? $"{listing.Views} vue" : $"{listing.Views} vues";
        }

        private void AddTile(IReadOnlyComputer item, bool isChosen)
        {
            IReadOnlyListing listing = Profile.Market.Find(item.Id);
            Button tile = _list.Button("", "lot", () =>
            {
                _chosen = item.Id;
                _asking = AskingPrice.Fair;
                Refresh();
            }).Named($"occasion-pc-{item.Id}");
            tile.EnableInClassList("lot--choisi", isChosen);
            tile.Photo(Context.Art, item.Build.Installed(ComponentCategory.Case).Product, "lot__photo");
            VisualElement texts = tile.Box("lot__textes");
            texts.pickingMode = PickingMode.Ignore;
            texts.Text(HardwareTexts.Name(Profile.Hardware, item), "lot__nom");
            texts.Text(listing == null ? "Pas en vente" : $"En ligne à {listing.Price}", "lot__etat").EnableInClassList("lot__etat--enligne", listing != null);
            if (listing != null && listing.Offers.Count > 0) tile.Text(listing.Offers.Count.ToString(), "lot__offres");
        }

        private void ShowEmpty()
        {
            VisualElement empty = _page.Box("clients__vide occasion__vide");
            empty.Icon("monitor", "clients__vide-ico occasion__vide-ico");
            empty.Text("Aucun PC à vendre", "clients__vide-titre");
            empty.Text("Montez un PC complet : il apparaîtra ici.", "clients__vide-detail");
            empty.Button("Ouvrir la boutique", "bouton bouton--grand occasion__bouton", () => Context.OpenApp("boutique"));
        }

        private void ShowListing(IReadOnlyComputer computer, IReadOnlyListing listing)
        {
            VisualElement card = _page.Box("annonce");
            VisualElement stage = card.Box("annonce__scene");
            stage.Photo(Context.Art, computer.Build.Installed(ComponentCategory.Case).Product, "annonce__photo");
            if (listing != null)
            {
                VisualElement seen = stage.Box("annonce__vues");
                _views = seen.Text("", "annonce__vues-texte");
            }
            VisualElement text = card.Box("annonce__textes");
            text.Text(HardwareTexts.Name(Profile.Hardware, computer), "annonce__nom");
            VisualElement specs = text.Box("annonce__fiche");
            foreach (ComponentCategory category in new[] { ComponentCategory.Processor, ComponentCategory.GraphicsCard, ComponentCategory.Memory, ComponentCategory.Storage })
                if (computer.Build.Installed(category) is IReadOnlyHardwareItem part)
                {
                    VisualElement line = specs.Box("annonce__ligne");
                    line.Text(HardwareTexts.Name(category, computer.Build.IsServer), "annonce__libelle");
                    line.Text(part.Product.Name, "annonce__piece");
                }
            RejectionReason reason = Profile.Market.Check(computer);
            if (listing != null) ShowOnline(text, listing);
            else if (reason != RejectionReason.None) text.Text($"Pas encore vendable. {RejectionTexts.For(reason)}", "annonce__refus").Named("occasion-refus");
            else ShowPrices(text, computer);
            if (listing != null) ShowOffers(listing);
            else if (reason == RejectionReason.None) _page.Text("L'acheteur emporte le PC et ses pièces. Vos câbles muraux restent chez vous.", "annonce__aide");
        }

        private void ShowOnline(VisualElement parent, IReadOnlyListing listing)
        {
            VisualElement row = parent.Box("annonce__pied");
            row.Text(listing.Price.ToString(), "annonce__prix").Named("occasion-prix");
            row.Button("Retirer l'annonce", "bouton bouton--discret", () => Context.Send(new WithdrawListingCommand(listing.ComputerId))).Named("occasion-retirer");
        }

        private void ShowPrices(VisualElement parent, IReadOnlyComputer computer)
        {
            VisualElement choices = parent.Box("tarifs");
            foreach (AskingPrice asking in (AskingPrice[])Enum.GetValues(typeof(AskingPrice)))
            {
                Button choice = choices.Button("", "tarif", () =>
                {
                    _asking = asking;
                    Refresh();
                }).Named("occasion-tarif-" + (int)asking);
                choice.EnableInClassList("tarif--choisi", asking == _asking);
                choice.Text(BuyerText.NameOf(asking), "tarif__nom");
                choice.Text(Profile.Market.PriceOf(computer, asking).ToString(), "tarif__prix");
                choice.Text(BuyerText.DetailOf(asking), "tarif__detail");
            }
            parent.Button("Mettre en vente", "bouton bouton--grand occasion__bouton", () => Context.Send(new ListComputerCommand(computer.Id, _asking))).Named("occasion-publier");
        }

        private void ShowOffers(IReadOnlyListing listing)
        {
            _page.Text(listing.Offers.Count == 0 ? "Messages" : $"Messages ({listing.Offers.Count})", "occasion__section");
            if (listing.Offers.Count == 0) _page.Text("Personne n'a encore écrit. Vous serez prévenu, même si l'ordinateur est fermé.", "annonce__aide").Named("occasion-attente");
            foreach (IReadOnlyOffer offer in listing.Offers) AddOffer(listing, offer);
        }

        private void AddOffer(IReadOnlyListing listing, IReadOnlyOffer offer)
        {
            BuyerText buyer = BuyerText.Of(offer.Buyer);
            VisualElement row = _page.Box("offre").Named($"occasion-offre-{offer.Id}");
            Label face = row.Text(buyer.Name.Substring(0, 1), "offre__visage");
            face.style.backgroundColor = BuyerText.TintOf(offer.Buyer);
            VisualElement middle = row.Box("offre__milieu");
            VisualElement head = middle.Box("offre__tete");
            head.Text(buyer.Name, "offre__nom");
            _times.Add((head.Text("", "offre__temps"), offer));
            middle.Text(BuyerText.Message(offer, listing.Price), "offre__bulle");
            VisualElement answers = middle.Box("offre__reponses");
            answers.Button($"Vendre à {offer.Amount}", "bouton occasion__bouton", () => Context.Send(new AcceptOfferCommand(offer.Id))).Named($"occasion-vendre-{offer.Id}");
            if (!offer.IsFinal && offer.Amount < listing.Price)
                answers.Button("Demander plus", "bouton bouton--discret", () => Context.Send(new NegotiateOfferCommand(offer.Id))).Named($"occasion-negocier-{offer.Id}");
            answers.Button("Refuser", "bouton bouton--discret", () => Context.Send(new DeclineOfferCommand(offer.Id))).Named($"occasion-refuser-{offer.Id}");
        }
    }
}
