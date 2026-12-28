using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.UI
{
    /// <summary>Les acheteurs de La Bonne Puce et ce qu'ils écrivent.</summary>
    internal sealed class BuyerText
    {
        private static readonly BuyerText[] All =
        {
            new BuyerText("Camille R.", "Bonjour ! C'est pour réviser, et un peu pour jouer."), new BuyerText("Noé_92", "Slt, dispo ? Je peux passer ce soir."),
            new BuyerText("Mamie Jo", "Bonjour, c'est pour l'anniversaire de mon petit-fils."), new BuyerText("Studio Pivoine", "Bonjour, il nous faut un poste de montage vidéo."),
            new BuyerText("Lina & Sam", "Coucou, on s'installe et on cherche un PC pour deux."), new BuyerText("Bastien T.", "Bonjour, je regarde votre annonce depuis hier."),
            new BuyerText("PixelFou", "Belle machine ! Elle tourne bien ?"), new BuyerText("Atelier Morel", "Bonjour, c'est pour la comptabilité de l'atelier."),
            new BuyerText("Inès K.", "Hello, je débute en 3D et le mien n'en peut plus."), new BuyerText("Yanis", "Yo, je le prends tout de suite si on s'arrange."),
            new BuyerText("Mme Lefort", "Bonjour, est-il facile à installer ?"), new BuyerText("Club Échec et Mat", "Bonjour, le club cherche un ordinateur pour ses tournois."),
            new BuyerText("Théo D.", "Salut, je peux payer en liquide."), new BuyerText("Rétro Gégé", "Bonjour, je collectionne. Le boîtier me plaît beaucoup."),
            new BuyerText("Sacha", "Coucou, mes parents sont d'accord !"), new BuyerText("Docteur Watt", "Bonjour, je mesure la consommation avant tout.")
        };

        private static readonly Color32[] Tints = { new Color32(34, 122, 118, 255), new Color32(180, 92, 44, 255), new Color32(92, 84, 186, 255), new Color32(176, 62, 96, 255), new Color32(48, 108, 176, 255) };

        private BuyerText(string name, string hello)
        {
            Name = name;
            Hello = hello;
        }

        public string Name { get; }
        public string Hello { get; }

        public static BuyerText Of(int buyer) => All[Mathf.Clamp(buyer, 0, All.Length - 1)];
        public static Color TintOf(int buyer) => Tints[Mathf.Abs(buyer) % Tints.Length];

        public static string Message(IReadOnlyOffer offer, Money price) =>
            offer.IsFinal ? $"D'accord, je monte à {offer.Amount}. C'est mon dernier prix."
            : offer.Amount >= price ? $"{Of(offer.Buyer).Hello} Votre prix me va."
            : $"{Of(offer.Buyer).Hello} Vous me le laissez à {offer.Amount} ?";

        public static string NameOf(AskingPrice asking) => asking == AskingPrice.Low ? "Petit prix" : asking == AskingPrice.Fair ? "Prix juste" : "Prix fort";
        public static string DetailOf(AskingPrice asking) => asking == AskingPrice.Low ? "Il part très vite" : asking == AskingPrice.Fair ? "Vendu en quelques minutes" : "Il faudra patienter";
    }
}
