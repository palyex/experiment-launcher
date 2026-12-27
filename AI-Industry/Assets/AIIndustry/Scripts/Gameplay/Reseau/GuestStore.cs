using System.IO;
using System.Security.Cryptography;
using System.Text;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Progression des invités, gardée chez l'hôte : un fichier par ami.</summary>
    public sealed class GuestStore : IGuestStore
    {
        private readonly string _directory;

        public GuestStore(string directory) => _directory = Path.Combine(directory, "amis");

        public string Load(string key)
        {
            PlayerSave save = StoreFor(key).Load();
            return save != null ? JsonUtility.ToJson(save) : null;
        }

        public void Save(string key, PlayerSave save) => StoreFor(key).Write(save);

        // Le nom du fichier est une empreinte de la clé : un invité ne peut ni choisir le fichier, ni en sortir.
        private SaveStore StoreFor(string key)
        {
            using SHA256 sha = SHA256.Create();
            var name = new StringBuilder();
            foreach (byte part in sha.ComputeHash(Encoding.UTF8.GetBytes(key))) name.Append(part.ToString("x2"));
            return new SaveStore(_directory, name.ToString(0, 32) + ".json");
        }
    }
}
