using System;
using System.IO;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Lit et écrit la partie sur l'ordinateur. L'ancienne version est gardée à côté : une coupure
    /// de courant pendant l'écriture ne fait pas perdre la progression.
    /// </summary>
    public sealed class SaveStore
    {
        private readonly string _path;
        private readonly string _backupPath;

        public SaveStore(string directory, string fileName = "partie.json")
        {
            _path = Path.Combine(directory, fileName);
            _backupPath = _path + ".ancienne";
        }

        /// <summary>Faux si le fichier vient d'une version plus récente du jeu : on ne l'écrase pas.</summary>
        public bool CanWrite { get; private set; } = true;

        /// <summary>Partie enregistrée, ou null s'il n'y en a pas de lisible.</summary>
        public PlayerSave Load()
        {
            PlayerSave save = Read(_path) ?? Read(_backupPath);
            if (save == null || save.version <= PlayerSave.CurrentVersion) return save;
            CanWrite = false;
            return null;
        }

        public bool Write(PlayerSave save)
        {
            if (!CanWrite) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                string temporary = _path + ".nouvelle";
                File.WriteAllText(temporary, JsonUtility.ToJson(save));
                if (!File.Exists(_path)) File.Move(temporary, _path);
                // Un fichier illisible ne remplace pas la copie de secours.
                else File.Replace(temporary, _path, Read(_path) != null ? _backupPath : null);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Sauvegarde impossible : {error.Message}");
                return false;
            }
        }

        public void Delete()
        {
            File.Delete(_path);
            File.Delete(_backupPath);
        }

        private static PlayerSave Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                PlayerSave save = JsonUtility.FromJson<PlayerSave>(File.ReadAllText(path));
                return save != null && save.version > 0 ? save : null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning($"Sauvegarde illisible ({Path.GetFileName(path)}) : {error.Message}");
                return null;
            }
        }
    }
}
