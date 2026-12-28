using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Ce que l'ordinateur du jeu met à la disposition de ses applications.</summary>
    internal sealed class DesktopContext
    {
        public DesktopContext(LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action<string> openApp, Action showWallpaper)
        {
            Game = game;
            Profile = profile;
            Art = art;
            OpenApp = openApp;
            ShowWallpaper = showWallpaper;
        }

        public LocalGame Game { get; }
        public IReadOnlyPlayerProfile Profile { get; }
        public InterfaceArt Art { get; }
        public Action<string> OpenApp { get; }
        public Action ShowWallpaper { get; }

        /// <summary>Client à montrer dès que la carte s'ouvre, ou null.</summary>
        public string MapTarget { get; set; }

        public void ShowOnMap(string customerId)
        {
            MapTarget = customerId;
            OpenApp("carte");
        }

        public void Send(IGameCommand command) => Game.Gateway.Send(command);
    }

    /// <summary>Application de l'ordinateur du jeu. Elle remplit sa fenêtre et se met à jour quand la partie change.</summary>
    internal abstract class DesktopApp
    {
        protected DesktopContext Context { get; private set; }
        protected IReadOnlyPlayerProfile Profile => Context.Profile;

        /// <summary>Nom court, sans accent : sert aux éléments de l'interface et à la commande « ouvrir » du terminal.</summary>
        public abstract string Id { get; }
        public abstract string Title { get; }
        public virtual Vector2 Size => new Vector2(980f, 660f);
        public virtual bool IsDark => false;

        /// <summary>Vrai pour ce qui sert en déplacement. Le reste demande l'ordinateur du bureau.</summary>
        public virtual bool IsOnTablet => false;

        public void Start(DesktopContext context, VisualElement body)
        {
            Context = context;
            Build(body);
            Refresh();
        }

        protected abstract void Build(VisualElement body);

        /// <summary>La partie a changé, ou la fenêtre vient d'être rouverte.</summary>
        public virtual void Refresh() { }

        /// <summary>La partie vient d'accepter une commande passée par ce joueur.</summary>
        public virtual void OnOrdered() { }

        /// <summary>Seul le solde a changé. Cela arrive chaque seconde : ne refaire que les montants.</summary>
        public virtual void RefreshMoney() { }

        /// <summary>Appelé quatre fois par seconde tant que la fenêtre est visible.</summary>
        public virtual void Tick() { }

        /// <summary>La fenêtre est fermée ou réduite, ou le joueur quitte l'ordinateur.</summary>
        public virtual void Hide() { }

        /// <summary>La fenêtre passe au premier plan.</summary>
        public virtual void Focus() { }
    }
}
