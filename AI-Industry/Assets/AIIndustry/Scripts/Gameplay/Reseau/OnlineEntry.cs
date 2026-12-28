using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Pourquoi on n'est pas entré dans une partie en ligne.</summary>
    public enum OnlineProblem { None, NotInThisVersion, NoService, UnknownCode, OtherVersion, Full, CannotEnter, CannotOpen, Kicked, BadSave }

    /// <summary>
    /// Chemin du menu jusqu'à une partie en ligne : se connecter, chercher, entrer, ou ouvrir la sienne si personne ne joue.
    /// Une seule démarche à la fois.
    /// </summary>
    public sealed class OnlineEntry
    {
        private const int MaxTries = 3;

        private readonly GameBootstrap _bootstrap;
        private Action<OnlineProblem> _failed;

        public OnlineEntry(GameBootstrap bootstrap) => _bootstrap = bootstrap;

        public bool IsBusy { get; private set; }

        /// <summary>Partie que l'on essaie de rejoindre, ou null.</summary>
        public OnlineGame Trying { get; private set; }

        /// <summary>Parties ouvertes à tous. Null si le service ne répond pas.</summary>
        public void Find(Action<IReadOnlyList<OnlineGame>> done) => Connect(isReady =>
        {
            if (isReady) Online.Service.Find(done);
            else done(null);
        });

        /// <summary>Rejoint une partie où il reste de la place. S'il n'y en a pas, ouvre la sienne à tous.</summary>
        public void PlayNow(Action<OnlineProblem> failed) => Start(failed, () => Online.Service.Find(games =>
            Try((games ?? Array.Empty<OnlineGame>()).Where(game => game.HasRoom).Take(MaxTries).ToList(), 0)));

        public void Enter(OnlineGame game, Action<OnlineProblem> failed) => Start(failed, () => TryEnter(game, Finish));

        public void EnterCode(string code, Action<OnlineProblem> failed) => Start(failed, () => Online.Service.FindCode(code, game =>
        {
            if (game == null) Finish(OnlineProblem.UnknownCode);
            else if (game.Version != Application.version) Finish(OnlineProblem.OtherVersion);
            else if (!game.HasRoom) Finish(OnlineProblem.Full);
            else TryEnter(game, Finish);
        }));

        /// <param name="isPublic">Vrai : tout le monde peut entrer. Faux : seulement avec le code.</param>
        public void Open(bool isPublic, Action<OnlineProblem> failed) => Start(failed, () => Open(isPublic));

        private void Start(Action<OnlineProblem> failed, Action next)
        {
            if (IsBusy || Multiplayer.Current != null) return;
            IsBusy = true;
            _failed = failed;
            if (Online.Service == null) Finish(OnlineProblem.NotInThisVersion);
            else Connect(isReady =>
            {
                if (_bootstrap == null) return;
                if (isReady) next();
                else Finish(OnlineProblem.NoService);
            });
        }

        private void Connect(Action<bool> done)
        {
            if (Online.Service == null) done(false);
            else Online.Service.Connect(_bootstrap.Game.Preferences.PlayerName, done);
        }

        private void Try(IReadOnlyList<OnlineGame> games, int index)
        {
            if (index >= games.Count) Open(true);
            else TryEnter(games[index], problem =>
            {
                if (problem == OnlineProblem.None || problem == OnlineProblem.BadSave) Finish(problem);
                else Try(games, index + 1);
            });
        }

        private void TryEnter(OnlineGame game, Action<OnlineProblem> done)
        {
            Trying = game;
            Online.Service.Enter(game, room =>
            {
                if (room == null) done(OnlineProblem.CannotEnter);
                else if (_bootstrap == null) room.Dispose(); // la scène a changé entre-temps
                else _bootstrap.JoinRoom(room, () => done(OnlineProblem.None), reason =>
                {
                    room.Dispose();
                    done(reason == FarewellReason.Full ? OnlineProblem.Full : reason == FarewellReason.OtherVersion ? OnlineProblem.OtherVersion
                        : reason == FarewellReason.Kicked ? OnlineProblem.Kicked : reason == FarewellReason.BadSave ? OnlineProblem.BadSave : OnlineProblem.CannotEnter);
                });
            });
        }

        private void Open(bool isPublic)
        {
            Trying = null;
            Online.Service.Open(_bootstrap.Game.Preferences.PlayerName, isPublic, SharedGame.MaxPlayers, room =>
            {
                if (room == null) Finish(OnlineProblem.CannotOpen);
                else if (_bootstrap == null) room.Dispose();
                else
                {
                    _bootstrap.OpenRoom(room);
                    Finish(OnlineProblem.None);
                }
            });
        }

        private void Finish(OnlineProblem problem)
        {
            IsBusy = false;
            Trying = null;
            if (problem != OnlineProblem.None) _failed?.Invoke(problem);
        }
    }
}
