using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Bonus : la caisse du jour, les codes et l'entraînement accéléré.</summary>
    internal sealed class BonusApp : DesktopApp
    {
        private const float OpenSeconds = 5f;

        private VisualElement _crate;
        private Label _title;
        private Label _detail;
        private Button _open;
        private VisualElement _wait;
        private Label _boost;
        private TextField _code;
        private Label _status;
        private VisualElement _used;
        private BonusGift? _gift;
        private float _openUntil;

        public override string Id => "bonus";
        public override string Title => "Bonus";
        public override Vector2 Size => new Vector2(1060f, 680f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("bonus");
            VisualElement stage = body.Box("bonus__scene");
            _crate = stage.Box("bonus__caisse");
            _title = stage.Text("", "bonus__titre").Named("bonus-titre");
            _detail = stage.Text("", "bonus__detail").Named("bonus-detail");
            _wait = stage.Gauge("bonus__jauge");
            _open = stage.Button("Ouvrir la caisse", "bouton bouton--grand bonus__ouvrir", () => Context.Send(new OpenCrateCommand())).Named("bonus-ouvrir");

            VisualElement side = body.Box("bonus__cote");
            side.Text("Entraînement accéléré", "titre-app");
            _boost = side.Text("", "bonus__turbo").Named("bonus-turbo");
            side.Text("Vous avez un code ?", "titre-app bonus__codes");
            VisualElement row = side.Box("bonus__saisie");
            _code = new TextField { name = "bonus-code", maxLength = 24 }.With("champ");
            _code.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                Use();
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
            row.Add(_code);
            row.Button("Utiliser", "bouton bouton--principal bonus__valider", Use).Named("bonus-valider");
            _status = side.Text("", "bonus__reponse").Named("bonus-reponse");
            side.Text("Les codes sont annoncés avec les nouveautés du jeu, dans VYRA. Chacun marche une fois.", "note");
            _used = side.Box("bonus__utilises");
            Context.Game.Gateway.BonusReceived += OnReceived;
            body.RegisterCallback<DetachFromPanelEvent>(_ => Context.Game.Gateway.BonusReceived -= OnReceived);
        }

        private void Use()
        {
            string code = BonusCatalog.Clean(_code.value);
            if (code.Length == 0) return;
            _code.value = "";
            if (BonusCatalog.TryFind(code, out _) || Profile.IsAdmin) Context.Send(new UseCodeCommand(code));
            else AskCounter(code);
        }

        /// <summary>Code que le jeu ne connaît pas : il est peut-être en nombre limité, et c'est le compteur en ligne qui répond.</summary>
        private void AskCounter(string code)
        {
            _status.text = "On vérifie ce code…";
            new WorldCounter(() => Context.Game.Preferences.FriendKey).Claim(WorldCounter.CodeItem(code), (number, problem) =>
            {
                _status.text = problem == WorldCounter.Problem.Offline ? "Pas de réponse. Vérifiez votre connexion, puis réessayez." : problem == WorldCounter.Problem.Empty ? "Ce code a déjà servi deux fois." : "";
                if (number > 0) Context.Send(new UnlockAdminCommand());
                else if (_status.text.Length == 0) Context.Send(new UseCodeCommand(code)); // inconnu : la partie le refuse avec ses mots
            });
        }

        private void OnReceived(BonusReceived received)
        {
            if (received.Owner != Profile.Id) return;
            _gift = received.Gift;
            _openUntil = Time.unscaledTime + OpenSeconds;
            Refresh();
        }

        public override void Refresh()
        {
            _used.Clear();
            foreach (string code in Profile.Bonus.UsedCodes)
            {
                VisualElement chip = _used.Box("bonus__puce");
                chip.Icon("check", "bonus__puce-ico");
                chip.Text(code, "bonus__puce-texte");
            }
            Tick();
        }

        public override void Tick()
        {
            IReadOnlyPlayerBonus bonus = Profile.Bonus;
            bool isShowing = _gift.HasValue && Time.unscaledTime < _openUntil, isReady = bonus.SecondsToCrate <= 0;
            _crate.EnableInClassList("bonus__caisse--ouverte", isShowing);
            _crate.EnableInClassList("bonus__caisse--prete", isReady && !isShowing);
            _title.text = isShowing ? BonusTexts.Name(_gift.Value) : isReady ? "Votre caisse du jour est là" : $"Prochaine caisse dans {Ui.Duration(bonus.SecondsToCrate)}";
            _detail.text = isShowing ? BonusTexts.Detail(_gift.Value) : isReady ? "Argent ou entraînement deux fois plus rapide. Plus votre niveau est haut, plus elle vaut." : "Une caisse par journée du jeu, à compter de la dernière ouverture.";
            _open.Show(isReady && !isShowing);
            _wait.parent.Show(!isReady && !isShowing);
            _wait.Fill(1 - bonus.SecondsToCrate / BonusCatalog.CrateSeconds);
            _boost.text = bonus.BoostSeconds <= 0 ? "Pas de turbo en réserve. Les caisses et les codes en donnent."
                : Profile.Lab.IsTraining ? $"Votre IA apprend deux fois plus vite pendant encore {Ui.Duration(bonus.BoostSeconds)}."
                : $"{Ui.Duration(bonus.BoostSeconds)} en réserve. Le turbo part avec le prochain entraînement.";
            _boost.EnableInClassList("bonus__turbo--actif", bonus.BoostSeconds > 0);
        }
    }

    /// <summary>Mots qui présentent un cadeau, dans l'application et dans les messages.</summary>
    internal static class BonusTexts
    {
        public static string Name(BonusGift gift)
        {
            switch (gift.Kind)
            {
                case BonusKind.Money: return $"{gift.Money} pour vous";
                case BonusKind.Boost: return $"{Math.Round(gift.Seconds / 60)} minutes de turbo";
                case BonusKind.Admin: return "Panneau admin débloqué";
                case BonusKind.Statue: return "Une statue à votre image";
                default: return AvatarCatalog.Find(gift.Item)?.Name ?? "Un vêtement";
            }
        }

        public static string Detail(BonusGift gift)
        {
            switch (gift.Kind)
            {
                case BonusKind.Money: return "La somme est déjà sur votre compte.";
                case BonusKind.Boost: return "Votre IA s'entraîne deux fois plus vite.";
                case BonusKind.Admin: return "Ouvrez-le quand vous voulez avec la touche F1.";
                case BonusKind.Statue: return "Elle est dorée et se dresse devant chez vous.";
                default: return "C'est dans votre armoire. Portez-le au magasin Fil Rouge.";
            }
        }
    }
}
