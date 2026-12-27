using UnityEngine;

namespace AIIndustry.UI
{
    /// <summary>Ferme le jeu, ou arrête la lecture dans l'éditeur.</summary>
    internal static class GameExit
    {
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
