using System.IO;
using AIIndustry.Gameplay;
using UnityEngine;

namespace AIIndustry.Epic
{
    /// <summary>Propose le service Epic au jeu, si ses identifiants sont livrés à côté. Rien ne se connecte ici.</summary>
    internal static class EpicStarter
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Offer() => Online.Factory = () =>
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor) return null;
            // À côté de l'exécutable ; dans l'éditeur, à la racine du projet.
            EpicKeys keys = EpicKeys.Load(Path.Combine(Path.GetDirectoryName(Application.dataPath)!, EpicKeys.FileName));
            return keys == null ? null : new EpicService(keys, Application.version, "PC", message => Debug.Log(message));
        };
    }
}
