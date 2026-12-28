using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Page de la boutique pour le PC jojolebg35120. Le nombre d'exemplaires restants vient du compteur en ligne :
    /// on réserve d'abord son numéro, puis la partie fait payer et livre.
    /// </summary>
    internal sealed class EditionPage
    {
        private static readonly EditionDefinition Edition = EditionCatalog.Jojo;

        private readonly DesktopContext _context;
        private readonly WorldCounter _counter;
        private WorldCounter.Stock? _stock;
        private bool _isAsking, _hasAsked;
        private string _problem;

        /// <param name="changed">La page doit être redessinée.</param>
        public EditionPage(DesktopContext context, Action changed)
        {
            _context = context;
            _counter = new WorldCounter(() => context.Game.Preferences.FriendKey);
            Changed = changed;
        }

        private Action Changed { get; }
        private int Owned => _context.Profile.Editions.JojoNumber;

        /// <summary>Numéro que le joueur aurait maintenant.</summary>
        private int Next => _stock is WorldCounter.Stock stock ? stock.Mine > 0 ? stock.Mine : stock.Taken + 1 : 0;

        /// <summary>Redemande le nombre d'exemplaires restants.</summary>
        public void Look()
        {
            if (Owned > 0 || _isAsking) return;
            _isAsking = true;
            _counter.Look(Edition.Id, stock =>
            {
                _isAsking = false;
                _hasAsked = true;
                _stock = stock;
                Changed();
            });
        }

        public void Show(VisualElement page)
        {
            VisualElement scene = page.Box("edition");
            VisualElement words = scene.Box("edition__mots");
            words.Text("jojolebg35120", "edition__nom");
            words.Text("Une tour géante, rouge jusqu'au dernier câble. 50 exemplaires numérotés dans le monde, tous joueurs confondus.", "edition__pitch");
            scene.Photo(_context.Art, Edition.Part(ComponentCategory.Case), "edition__photo");

            VisualElement counter = page.Box("edition__compteur");
            for (int i = 1; i <= Edition.Copies; i++)
            {
                VisualElement mark = counter.Box("edition__case");
                mark.EnableInClassList("edition__case--prise", _stock is WorldCounter.Stock stock && i <= stock.Taken);
                mark.EnableInClassList("edition__case--mienne", i == Owned);
            }

            VisualElement foot = page.Box("edition__pied");
            foot.Text(Situation(), "edition__situation").Named("edition-situation");
            if (Owned > 0) return;
            if (_hasAsked && !_stock.HasValue)
            {
                foot.Button("Réessayer", "bouton bouton--discret bouton--grand", Look).Named("edition-reessayer");
                return;
            }
            bool canTake = _stock.HasValue && Next <= Edition.Copies && _context.Profile.Editions.CanReceive(Next).IsAccepted;
            foot.Button(Next > Edition.FreeCopies ? $"Acheter pour {Edition.Price}" : "Prendre le mien, gratuit", "bouton bouton--grand edition__prendre", Take).Named("edition-prendre").SetEnabled(canTake && !_isAsking);

            VisualElement parts = page.Box("edition__pieces");
            foreach (ProductDefinition part in Edition.Parts)
            {
                if (part.Category == ComponentCategory.Case || part.Category == ComponentCategory.Cables || ComputerBuild.IsCord(part.Category)) continue;
                VisualElement card = parts.Box("edition__piece");
                card.Photo(_context.Art, part, "edition__piece-photo");
                card.Text(part.Name, "edition__piece-nom");
            }
        }

        private string Situation()
        {
            if (Owned > 0) return $"Le numéro {Owned} sur {Edition.Copies} est chez vous. Il vous suit partout, même quand vous changez de région.";
            if (_problem != null) return _problem;
            if (!_hasAsked) return "On compte les exemplaires restants…";
            if (!(_stock is WorldCounter.Stock stock)) return "Pas de réponse du compteur mondial. Vérifiez votre connexion, puis réessayez.";
            if (stock.Mine > 0) return $"Le numéro {stock.Mine} vous est réservé. {Need()}";
            if (stock.Left == 0) return "Les 50 exemplaires ont tous trouvé leur propriétaire.";
            return stock.Taken < Edition.FreeCopies ? $"Vous auriez le numéro {Next}. Les {Edition.FreeCopies} premiers sont gratuits. {Need()}" : $"Il en reste {stock.Left}. Vous auriez le numéro {Next}. {Need()}";
        }

        private string Need()
        {
            RejectionReason reason = _context.Profile.Editions.CanReceive(Next).Reason;
            return reason == RejectionReason.None ? "Il arrive monté et branché." : reason == RejectionReason.TooManyComputers ? "Libérez d'abord une prise : il lui faut une place chez vous."
                : reason == RejectionReason.NotEnoughMoney ? $"Il vous manque {Edition.PriceOf(Next) - _context.Profile.Wallet.Balance}." : RejectionTexts.For(reason);
        }

        private void Take()
        {
            _isAsking = true;
            _problem = null;
            Changed();
            _counter.Claim(Edition.Id, (number, problem) =>
            {
                _isAsking = false;
                _problem = problem == WorldCounter.Problem.None ? null : problem == WorldCounter.Problem.Empty ? "Trop tard : le dernier vient de partir."
                    : problem == WorldCounter.Problem.Limit ? "Deux exemplaires ont déjà été pris depuis cette connexion. C'est le maximum." : "Le compteur mondial n'a pas répondu. Rien n'a été débité, vous pouvez réessayer.";
                if (number > 0)
                {
                    _stock = new WorldCounter.Stock(Edition.Copies, Math.Max(number, _stock?.Taken ?? 0), number);
                    _context.Send(new ReceiveEditionCommand(number));
                }
                Changed();
            });
        }
    }
}
