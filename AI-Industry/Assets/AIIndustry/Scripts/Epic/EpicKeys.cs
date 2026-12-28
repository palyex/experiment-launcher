using System;
using System.Collections.Generic;
using System.IO;

namespace AIIndustry.Epic
{
    /// <summary>
    /// Identifiants du produit Epic, lus dans « epic.cfg » à côté du jeu. Le fichier n'est pas dans le dépôt :
    /// il est ajouté au jeu au moment de la publication.
    /// </summary>
    public sealed class EpicKeys
    {
        public const string FileName = "epic.cfg";

        public string Product, Sandbox, Deployment, Client, Secret;

        /// <returns>Null si le fichier manque ou s'il est incomplet.</returns>
        public static EpicKeys Load(string path)
        {
            if (!File.Exists(path)) return null;
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(path))
            {
                int equals = line.IndexOf('=');
                if (equals > 0) values[line.Substring(0, equals).Trim()] = line.Substring(equals + 1).Trim().Trim('"');
            }
            string Get(string key) => values.TryGetValue(key, out string value) ? value : "";
            var keys = new EpicKeys { Product = Get("product_id"), Sandbox = Get("sandbox_id"), Deployment = Get("deployment_id"), Client = Get("client_id"), Secret = Get("client_secret") };
            return keys.Product == "" || keys.Sandbox == "" || keys.Deployment == "" || keys.Client == "" || keys.Secret == "" ? null : keys;
        }
    }
}
