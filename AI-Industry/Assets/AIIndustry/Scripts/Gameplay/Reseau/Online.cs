using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Service en ligne du jeu, gardé d'une scène à l'autre. Il n'est créé qu'au premier besoin :
    /// tant qu'on joue en solo, rien ne se connecte.
    /// </summary>
    public sealed class Online : MonoBehaviour
    {
        private static Online s_instance;
        private IOnlineService _service;

        /// <summary>Fourni par le module Epic au lancement. Null si cette version du jeu ne l'a pas.</summary>
        public static Func<IOnlineService> Factory { get; set; }

        /// <summary>Null si le jeu en ligne n'existe pas dans cette version.</summary>
        public static IOnlineService Service
        {
            get
            {
                if (s_instance != null) return s_instance._service;
                IOnlineService service = Factory?.Invoke();
                if (service == null) return null;
                s_instance = new GameObject("Service en ligne").AddComponent<Online>();
                DontDestroyOnLoad(s_instance.gameObject);
                s_instance._service = service;
                return service;
            }
        }

        /// <summary>Ferme le service : le prochain appel en crée un neuf.</summary>
        public static void Stop()
        {
            if (s_instance == null) return;
            s_instance._service.Dispose();
            Destroy(s_instance.gameObject);
            s_instance = null;
        }

        private void Update() => _service.Tick();

        private void OnApplicationQuit()
        {
            if (Multiplayer.Current != null) Multiplayer.Current.Close(); // les adieux d'abord
            Stop();
        }
    }
}
