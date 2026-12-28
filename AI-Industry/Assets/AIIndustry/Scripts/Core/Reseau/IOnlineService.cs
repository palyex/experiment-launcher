using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    public enum OnlineState
    {
        /// <summary>Pas encore demandé.</summary>
        Off,
        Connecting,
        Ready,
        /// <summary>Pas d'internet, ou service absent de cette version du jeu.</summary>
        Failed
    }

    /// <summary>Partie en ligne trouvée par une recherche.</summary>
    public sealed class OnlineGame
    {
        /// <summary>Repère propre au service, à lui rendre pour entrer.</summary>
        public string Id;
        public string Code;
        public string Name;
        public string Version;
        public int Players, MaxPlayers;

        public bool HasRoom => Players < MaxPlayers;
    }

    /// <summary>
    /// Salon en ligne où l'on se trouve. Il survit au départ de celui qui fait tourner la partie : le service désigne quelqu'un d'autre.
    /// </summary>
    public interface IOnlineRoom : IDisposable
    {
        string Code { get; }

        /// <summary>Vrai si c'est à cet ordinateur de faire tourner la partie.</summary>
        bool IsMine { get; }

        /// <summary>Faux une fois le salon fermé, ou si l'on en a été exclu.</summary>
        bool IsOpen { get; }

        /// <summary>Vrai si celui qui fait tourner la partie nous a exclus.</summary>
        bool WasExpelled { get; }

        /// <summary>Change à chaque fois qu'un autre ordinateur prend le relais.</summary>
        int Relay { get; }

        /// <summary>Nouvelle liaison avec les autres joueurs : vers tous si IsMine, sinon vers celui qui fait tourner la partie.</summary>
        ITransport CreateTransport();

        /// <summary>Exclut définitivement un correspondant de la liaison en cours.</summary>
        void Expel(int peer);
    }

    /// <summary>
    /// Service qui met les joueurs en relation par internet. Le jeu ne connaît que cette interface :
    /// Epic Online Services se trouve derrière, et peut manquer sans gêner le solo.
    /// </summary>
    public interface IOnlineService : IDisposable
    {
        OnlineState State { get; }

        /// <summary>Se connecte sans compte ni mot de passe. « done » reçoit vrai si le service répond.</summary>
        void Connect(string playerName, Action<bool> done);

        /// <summary>Parties ouvertes à tous, dans la même version du jeu. La liste est null si la recherche échoue.</summary>
        void Find(Action<IReadOnlyList<OnlineGame>> done);

        /// <summary>Partie portant ce code, ou null.</summary>
        void FindCode(string code, Action<OnlineGame> done);

        /// <summary>Ouvre un salon. « done » reçoit null en cas d'échec.</summary>
        void Open(string name, bool isPublic, int maxPlayers, Action<IOnlineRoom> done);

        /// <summary>Entre dans un salon. « done » reçoit null en cas d'échec.</summary>
        void Enter(OnlineGame game, Action<IOnlineRoom> done);

        /// <summary>À appeler à chaque image.</summary>
        void Tick();
    }
}
