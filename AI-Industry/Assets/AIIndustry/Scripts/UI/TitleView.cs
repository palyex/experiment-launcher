using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Menu d'accueil, devant la maison du joueur. La même partie se continue seul, sans connexion, ou en ligne.
    /// </summary>
    internal sealed class TitleView
    {
        private const long FadeMs = 420;

        private readonly GameBootstrap _bootstrap;
        private readonly VisualElement _panel;
        private readonly VisualElement _menu;
        private readonly VisualElement _curtain;
        private readonly Button _together;
        private readonly Label _togetherDetail;
        private bool _isLeaving;

        public TitleView(VisualElement root, GameBootstrap bootstrap, IReadOnlyPlayerProfile profile, Action play, Action openFriends, Action openSettings)
        {
            _bootstrap = bootstrap;
            _panel = root.Q("accueil");
            _panel.Clear();
            _panel.Box("accueil__ombre").pickingMode = PickingMode.Ignore;
            _menu = _panel.Box("accueil__menu");
            _menu.Text("AI Industry", "accueil__nom");
            _menu.Text("Construisez vos PC, faites grandir votre IA.", "accueil__phrase");

            bool isNew = !bootstrap.HasSave;
            string where = $"Niveau {profile.Progress.Level}, {bootstrap.Game.Space.DisplayName.ToLowerInvariant()}, {profile.Wallet.Balance}";
            Entry("play", isNew ? "Commencer" : "Continuer en solo", isNew ? "Une chambre, un vieil ordinateur et 500\u00A0€" : where, "accueil-solo", "accueil__choix--principal", () => Leave(play), out _);
            _together = Entry("users", "Jouer en ligne", "", "accueil-amis", "", openFriends, out _togetherDetail);
            VisualElement others = _menu.Box("accueil__autres");
            others.IconButton("settings", "Réglages", "accueil__petit", openSettings).Named("accueil-reglages");
            others.IconButton("log-out", "Quitter", "accueil__petit", GameExit.Quit).Named("accueil-quitter");
            _panel.Text($"Version {Application.version}", "accueil__version");
            _curtain = _panel.Box("accueil__rideau");
            _curtain.pickingMode = PickingMode.Ignore;

            ShowConnection();
            _panel.schedule.Execute(ShowConnection).Every(1000);
        }

        public void SetOpen(bool open)
        {
            _panel.Show(open || _isLeaving);
            if (open) _menu.schedule.Execute(() => _menu.AddToClassList("accueil__menu--visible")).ExecuteLater(60);
        }

        private Button Entry(string icon, string title, string detail, string name, string extra, Action action, out Label detailLabel)
        {
            Button entry = _menu.Button("", "accueil__choix", action).Named(name);
            if (extra.Length > 0) entry.AddToClassList(extra);
            entry.Icon(icon, "accueil__ico");
            VisualElement texts = entry.Box("accueil__textes");
            texts.pickingMode = PickingMode.Ignore;
            texts.Text(title, "accueil__titre");
            detailLabel = texts.Text(detail, "accueil__detail");
            return entry;
        }

        /// <summary>Seul, on joue sans connexion. À plusieurs, il en faut une.</summary>
        private void ShowConnection()
        {
            if (!_bootstrap.IsAtTitle) return;
            bool isOnline = Application.internetReachability != NetworkReachability.NotReachable;
            _together.SetEnabled(isOnline);
            _togetherDetail.text = isOnline ? $"La même partie, dans une rue de {SharedGame.MaxPlayers} joueurs" : "Connectez-vous à internet pour jouer en ligne";
        }

        /// <summary>Fondu au noir, puis on ouvre les yeux dans la pièce.</summary>
        private void Leave(Action play)
        {
            if (_isLeaving) return;
            _isLeaving = true;
            _curtain.AddToClassList("accueil__rideau--ferme");
            _panel.schedule.Execute(() =>
            {
                play();
                _menu.Show(false);
                _curtain.RemoveFromClassList("accueil__rideau--ferme");
                _panel.pickingMode = PickingMode.Ignore;
                _panel.schedule.Execute(() =>
                {
                    _isLeaving = false;
                    _panel.Show(false);
                }).ExecuteLater(FadeMs);
            }).ExecuteLater(FadeMs);
        }
    }
}
