using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Page de la boutique pour un PC de série limitée. Le nombre d'exemplaires restants vient du compteur en ligne :
    /// on réserve d'abord son numéro, puis la partie fait payer et livre.
    /// </summary>
    internal sealed class EditionPage
    {
        private readonly DesktopContext _context;
        private readonly EditionDefinition _edition;
        private readonly WorldCounter _counter;
        private WorldCounter.Stock? _stock;
        private bool _isAsking, _hasAsked;
        private string _problem;

        /// <param name="changed">La page doit être redessinée.</param>
        public EditionPage(DesktopContext context, EditionDefinition edition, Action changed)
        {
            _edition = edition;
            _context = context;
            _counter = new WorldCounter(() => context.Game.Preferences.FriendKey);
            Changed = changed;
        }

        private Action Changed { get; }
        private int Owned => _context.Profile.Editions.NumberOf(_edition);

        /// <summary>Numéro que le joueur aurait maintenant.</summary>
        private int Next => _stock is WorldCounter.Stock stock ? stock.Mine > 0 ? stock.Mine : stock.Taken + 1 : 0;

        /// <summary>Redemande le nombre d'exemplaires restants.</summary>
        public void Look()
        {
            if (Owned > 0 || _isAsking) return;
            _isAsking = true;
            _counter.Look(_edition.Id, stock =>
            {
                _isAsking = false;
                _hasAsked = true;
                _stock = stock;
                Changed();
            });
        }

        public void Show(VisualElement page)
        {
            string look = "edition--" + _edition.Id;
            VisualElement scene = page.Box("edition " + look);
            var stage = new ShopStage(_context, "edition__scene " + look, true);
            scene.Add(stage);
            stage.Show(_edition.Id, _edition.Parts);
            VisualElement words = scene.Box("edition__mots");
            words.pickingMode = PickingMode.Ignore;
            words.Text(EditionTexts.Title(_edition), "edition__nom");
            words.Text(EditionTexts.Pitch(_edition), "edition__pitch");

            VisualElement counter = page.Box("edition__compteur " + look);
            for (int i = 1; i <= _edition.Copies; i++)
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
            bool canTake = _stock.HasValue && Next <= _edition.Copies && _context.Profile.Editions.CanReceive(_edition, Next).IsAccepted;
            foot.Button(Next > _edition.FreeCopies ? $"Acheter pour {_edition.Price}" : "Prendre le mien, gratuit", "bouton bouton--grand edition__prendre " + look, Take).Named("edition-prendre").SetEnabled(canTake && !_isAsking);

            VisualElement parts = page.Box("edition__pieces");
            foreach (ProductDefinition part in _edition.Parts)
            {
                if (part.Category == ComponentCategory.Case || part.Category == ComponentCategory.Cables || ComputerBuild.IsCord(part.Category)) continue;
                VisualElement card = parts.Box("edition__piece");
                card.Photo(_context.Art, part, "edition__piece-photo");
                card.Text(part.Name, "edition__piece-nom");
            }
        }

        private string Situation()
        {
            if (Owned > 0) return $"Le numéro {Owned} sur {_edition.Copies} est chez vous. Il vous suit partout, même quand vous changez de région.";
            if (_problem != null) return _problem;
            if (!_hasAsked) return "On compte les exemplaires restants…";
            if (!(_stock is WorldCounter.Stock stock)) return "Pas de réponse du compteur mondial. Vérifiez votre connexion, puis réessayez.";
            if (stock.Mine > 0) return $"Le numéro {stock.Mine} vous est réservé. {Need()}";
            if (stock.Left == 0) return $"Les {_edition.Copies} exemplaires ont tous trouvé leur propriétaire.";
            return Next <= _edition.FreeCopies ? $"Vous auriez le numéro {Next}. Les {_edition.FreeCopies} premiers sont gratuits. {Need()}" : $"Il en reste {stock.Left}. Vous auriez le numéro {Next}. {Need()}";
        }

        private string Need()
        {
            RejectionReason reason = _context.Profile.Editions.CanReceive(_edition, Next).Reason;
            return reason == RejectionReason.None ? "Il arrive monté et branché." : reason == RejectionReason.TooManyComputers ? "Libérez d'abord une prise : il lui faut une place chez vous."
                : reason == RejectionReason.NotEnoughMoney ? $"Il vous manque {_edition.PriceOf(Next) - _context.Profile.Wallet.Balance}." : RejectionTexts.For(reason);
        }

        private void Take()
        {
            _isAsking = true;
            _problem = null;
            Changed();
            _counter.Claim(_edition.Id, (number, problem) =>
            {
                _isAsking = false;
                _problem = problem == WorldCounter.Problem.None ? null : problem == WorldCounter.Problem.Empty ? "Trop tard : le dernier vient de partir."
                    : problem == WorldCounter.Problem.Limit ? "Deux exemplaires ont déjà été pris depuis cette connexion. C'est le maximum." : "Le compteur mondial n'a pas répondu. Rien n'a été débité, vous pouvez réessayer.";
                if (number > 0)
                {
                    _stock = new WorldCounter.Stock(_edition.Copies, Math.Max(number, _stock?.Taken ?? 0), number);
                    _context.Send(new ReceiveEditionCommand(_edition.Id, number));
                }
                Changed();
            });
        }
    }
}
