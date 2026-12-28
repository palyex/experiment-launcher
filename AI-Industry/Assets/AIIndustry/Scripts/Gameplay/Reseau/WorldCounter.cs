using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Compteur en ligne commun à tous les joueurs du monde : exemplaires numérotés et codes en nombre limité.
    /// Il ne reçoit que la clé secrète du joueur, tirée au hasard : ni pseudo, ni adresse, ni rien de sa partie. Sans internet, le reste du jeu marche.
    /// </summary>
    public sealed class WorldCounter
    {
        /// <summary>Ce que le compteur sait d'une série.</summary>
        public readonly struct Stock
        {
            public Stock(int copies, int taken, int mine)
            {
                Copies = copies;
                Taken = taken;
                Mine = mine;
            }

            public int Copies { get; }
            public int Taken { get; }

            /// <summary>Numéro déjà réservé par ce joueur, ou 0.</summary>
            public int Mine { get; }
            public int Left => Mathf.Max(0, Copies - Taken);
        }

        public enum Problem
        {
            None = 0,
            /// <summary>Pas de réponse : on peut réessayer, rien n'est perdu.</summary>
            Offline,
            /// <summary>Tous les exemplaires sont partis.</summary>
            Empty,
            /// <summary>Ce code n'existe pas.</summary>
            Unknown,
            /// <summary>Trop de demandes depuis la même connexion.</summary>
            Limit
        }

        [Serializable]
        private sealed class Reply
        {
            public bool ok;
            public string why;
            public int number, copies, taken, mine;
        }

        // Adresse et clé publiques, les mêmes que celles du lanceur : elles ne donnent accès qu'à ces deux fonctions.
        private const string Address = "https://kwsxeyqetraqbmolqqgc.supabase.co/rest/v1/rpc/", PublicKey = "sb_publishable_SdlevNZreS0-S8mR-U3Egw_wr3mXV0x";
        private const int Patience = 12;

        private readonly Func<string> _key;

        public WorldCounter(Func<string> key) => _key = key;

        /// <summary>Pour les tests : répond à la place du service.</summary>
        public static Func<string, string, string> Fake { get; set; }

        public void Look(string item, Action<Stock?> answer) => Ask("ai_industry_stock", item, reply => answer(reply == null || reply.copies <= 0 ? (Stock?)null : new Stock(reply.copies, reply.taken, reply.mine)));

        /// <summary>Réserve l'exemplaire suivant. Redemander rend le même numéro.</summary>
        public void Claim(string item, Action<int, Problem> answer) => Ask("ai_industry_claim", item, reply => answer(reply?.ok == true ? reply.number : 0,
            reply == null ? Problem.Offline : reply.ok ? Problem.None : reply.why == "empty" ? Problem.Empty : reply.why == "limit" ? Problem.Limit : Problem.Unknown));

        /// <summary>Nom d'un code dans le compteur : son empreinte, pour ne l'écrire nulle part en clair.</summary>
        public static string CodeItem(string code)
        {
            using SHA256 hash = SHA256.Create();
            return "code:" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(code))).Replace("-", "").ToLowerInvariant();
        }

        private void Ask(string function, string item, Action<Reply> answer)
        {
            if (Fake != null)
            {
                answer(Read(Fake(function, item)));
                return;
            }
            var request = new UnityWebRequest(Address + function, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes($"{{\"p_item\":\"{item}\",\"p_key\":\"{_key()}\"}}")), // des lettres et des chiffres : rien à échapper
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Patience
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("apikey", PublicKey);
            request.SendWebRequest().completed += _ =>
            {
                Reply reply = request.result == UnityWebRequest.Result.Success ? Read(request.downloadHandler.text) : null;
                request.Dispose();
                answer(reply);
            };
        }

        private static Reply Read(string text)
        {
            try
            {
                return string.IsNullOrEmpty(text) || text == "null" ? null : JsonUtility.FromJson<Reply>(text);
            }
            catch (ArgumentException)
            {
                return null; // réponse illisible : comme s'il n'y en avait pas
            }
        }
    }
}
