using System.Collections.Generic;
using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Nom, icône et demande de chaque client.</summary>
    internal readonly struct ClientText
    {
        private static readonly Dictionary<string, ClientText> All = new Dictionary<string, ClientText>
        {
            ["librairie"] = new ClientText("Librairie du Coin", "book-open", "Résumer les nouveautés du mois pour la vitrine."),
            ["mairie"] = new ClientText("Mairie de Clairpuits", "landmark", "Répondre aux courriers des habitants."),
            ["journal"] = new ClientText("Le Petit Quotidien", "newspaper", "Relire et corriger l'édition de demain."),
            ["cabinet"] = new ClientText("Cabinet Orme & Associés", "scale", "Classer dix ans de contrats."),
            ["editeur"] = new ClientText("Éditions Vent d'Est", "book-marked", "Traduire toute une saga en douze langues."),
            ["fleuriste"] = new ClientText("Fleurs d'Agathe", "flower-2", "Dessiner les cartes des bouquets."),
            ["photographe"] = new ClientText("Studio Lumen", "camera", "Retoucher les photos d'un mariage."),
            ["affiches"] = new ClientText("Affiches Marlot", "image", "Créer la campagne du festival d'été."),
            ["mode"] = new ClientText("Maison Olga", "shirt", "Imaginer les motifs de la collection d'hiver."),
            ["cinema"] = new ClientText("Studios Grand Angle", "clapperboard", "Peindre les décors d'un film de science-fiction."),
            ["garagiste"] = new ClientText("Garage Pistil", "car", "Programmer la prise de rendez-vous."),
            ["boulangerie"] = new ClientText("Boulangerie Miette", "croissant", "Faire un petit site pour les commandes."),
            ["transport"] = new ClientText("Transports Brisac", "truck", "Calculer les tournées des camions."),
            ["jeux"] = new ClientText("Studio Pixelune", "gamepad-2", "Chasser les bugs de leur prochain jeu."),
            ["banque"] = new ClientText("Banque Corail", "piggy-bank", "Réécrire un logiciel vieux de trente ans."),
            ["medecin"] = new ClientText("Docteure Solène Briard", "stethoscope", "Mettre au propre des comptes rendus dictés."),
            ["restaurant"] = new ClientText("Chez Paulo", "utensils", "Prendre les réservations au téléphone."),
            ["radio"] = new ClientText("Radio Colline", "radio", "Lire les infos trafic toute la matinée."),
            ["musee"] = new ClientText("Musée des Machines", "palette", "Enregistrer les visites guidées."),
            ["gare"] = new ClientText("Gares du Littoral", "train-front", "Annoncer les trains de cent gares.")
        };

        private static readonly Dictionary<string, string> CustomerIcons = new Dictionary<string, string>
        {
            ["boulanger"] = "croissant", ["ecole"] = "graduation-cap", ["monteuse"] = "clapperboard", ["guide"] = "compass",
            ["musicien"] = "music", ["hotel"] = "hotel", ["station"] = "cable-car", ["meteo"] = "satellite-dish",
            ["paillote"] = "martini", ["voile"] = "sailboat", ["tortues"] = "turtle", ["phare"] = "lightbulb",
            ["plongee"] = "fish", ["surf"] = "waves", ["pilotis"] = "hotel", ["volcan"] = "flame"
        };

        /// <summary>Icône d'un habitant qui commande des PC.</summary>
        public static string IconOf(CustomerDefinition customer) => CustomerIcons[customer.Id];

        private ClientText(string name, string icon, string job)
        {
            Name = name;
            Icon = icon;
            Job = job;
        }

        public string Name { get; }
        public string Icon { get; }
        public string Job { get; }

        public static ClientText For(ClientDefinition client) => All.TryGetValue(client.Id, out ClientText text) ? text : new ClientText(client.Id, "handshake", "");
    }
}
