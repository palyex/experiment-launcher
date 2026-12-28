# Entrepôt et centre de données à étage, serveurs et chariot élévateur (version 0.13.0)

![L'entrepôt et ses serveurs](captures/serveurs-13.jpg)

Rien à installer. Votre partie est conservée : si vous habitez déjà l'entrepôt ou le centre de données, vous y restez,
et vos PC sont montés à l'étage.

## Ce que vous pouvez vérifier

1. **Deux niveaux** dans l'entrepôt et le centre de données : l'arrivée des serveurs en bas, vos PC à l'étage, par l'escalier.
2. **Plus longs à débloquer** : l'entrepôt coûte 90 000 € et demande une IA en version 10 ; le centre de données, 900 000 € et la version 16.
   L'IA monte maintenant jusqu'à la version 26.
3. **Des serveurs**, dans le nouveau rayon de la boutique : 22 pièces et 4 serveurs complets, de 108 100 € à 798 500 €.
4. **La baie arrive sur votre quai**, tracé en jaune au sol. Elle est trop lourde pour vous.
5. **Le chariot élévateur** : montez avec **E**, avancez les fourches sous la baie jusqu'au cadre vert, **E** pour soulever,
   **E** pour poser, **F** pour descendre. Un cadre rouge veut dire qu'il n'y a pas la place.
6. **Le montage pièce par pièce** : blocs d'alimentation, plateau, processeurs, barrettes, disques, refroidissement à eau, accélérateurs,
   puis le câble d'alimentation et le câble internet. Chaque place contre le mur du fond a sa prise.

## Bon à savoir

- Un serveur en marche ne se soulève pas : arrêtez-le d'abord.
- Trois baies tiennent sur le quai. S'il est plein, déplacez-en une avant d'en commander une autre.
- Les serveurs restent au rez-de-chaussée.
- L'électricien ajoute des prises en bas comme à l'étage.
- Corrigé : après un déménagement, l'allée, la toiture et le jardin du nouveau bâtiment n'apparaissaient pas.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Pièces de serveur : prix, puissance | `Scripts/Core/Materiel/ServerCatalog.cs` |
| Serveurs complets | `Scripts/Core/Materiel/ProductKit.cs` |
| Prix des locaux et version d'IA demandée | `Scripts/Core/Espaces/PremisesCatalog.cs` |
| Étage, escalier, garde-corps | `Scripts/Editor/UpperFloorBuilder.cs` |
| Places, prises et quai de chaque local | `Scripts/Editor/WarehouseBuilder.cs`, `DataCenterBuilder.cs` |
| Conduite du chariot élévateur | `Scripts/Gameplay/Vehicules/ForkliftView.cs` |
| Dessin des serveurs et du chariot | `Outils/blender/serveur.py`, `chariot.py` |

## Version 0.13.1 : les interfaces

- **Menu Échap** (`Scripts/UI/PauseMenuView.cs`) : plein écran, sur la vue floue du joueur (`MenuBackdrop`, `BlurredView`). À gauche le menu, à droite le point sur la partie, les réglages ou les commandes.
- **Réglages** (`Scripts/UI/SettingsView.cs`) : une seule page, montrée dans le menu Échap et dans l'application Réglages. Image (qualité, lumière volumétrique, champ de vision, plein écran, définition, synchronisation verticale, images par seconde), Son (général, effets, PC et moteurs, ambiance), Souris (sensibilité, haut et bas inversés) et Interface (taille, objectif, touches).
- **Où c'est gardé** : `LocalPreferences`, sur l'ordinateur du joueur. Aucun réglage ne fait partie de la sauvegarde ni du jeu en ligne. `DisplaySettings` applique l'image ; dans l'éditeur, la qualité ne modifie pas les fichiers du projet.
- **En jeu** : argent, niveau et objectif sont posés sur l'image, sans cadre. Le niveau est entouré d'un anneau d'expérience (`LevelRing`).

Rien à régler dans l'Inspector : `ProjectBuilder.Rebuild` crée tout.
