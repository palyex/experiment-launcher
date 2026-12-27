using System;

namespace AIIndustry.Core
{
    /// <summary>
    /// Moyen d'échanger des messages avec d'autres ordinateurs : réseau local aujourd'hui, Epic Online Services ensuite.
    /// Le reste du jeu ne sait pas lequel est utilisé.
    /// </summary>
    public interface ITransport : IDisposable
    {
        /// <summary>Un correspondant vient d'arriver. Chez un invité, l'hôte est le seul correspondant.</summary>
        event Action<int> Connected;
        event Action<int> Disconnected;

        /// <summary>Message entier, dans l'ordre d'envoi.</summary>
        event Action<int, byte[]> Received;

        void Send(int peer, byte[] message);
        void Disconnect(int peer);

        /// <summary>Déclenche les événements en attente, dans le fil du jeu.</summary>
        void Poll();
    }
}
