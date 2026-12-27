# Monter son PC chez soi, et une seule IA (version 0.5.0)

![Un PC en cours de montage](captures/montage-sol.jpg)

Rien de nouveau à installer. Votre partie est conservée : votre PC et vos pièces vous attendent dans la chambre, et votre
meilleure IA continue avec une version équivalente.

## Ce que vous pouvez vérifier

1. **La tablette** : touche **B**, n'importe où. Vous n'avez plus besoin d'un ordinateur pour commander.
2. **Commander** : prenez le Kit Récup. Le panier vous rappelle les deux câbles à acheter en plus.
3. **Porter et poser** : ramassez les cartons sur le parking, puis visez le sol chez vous. L'aperçu vert montre l'endroit
   exact. **E** pose, **R** ou la molette tourne. On peut empiler les cartons, mais rien ne se pose dehors.
4. **Monter** : ouvrez le carton du boîtier et posez-le par terre, où vous voulez. Ouvrez ensuite les autres, un par un,
   et visez le boîtier. La vue se rapproche, la pièce s'enclenche, les vis se serrent.
5. **Brancher** : les câbles intérieurs d'abord, puis l'alimentation à une prise et internet à la box, près de la porte.
   Si aucune prise n'est à portée, rapprochez le PC ou achetez un câble plus long.
6. **Jeter les cartons** : pliez-en plusieurs avec **E**, puis portez-les au bac devant la maison.
7. **Votre IA** : créez-la dans l'Atelier IA, entraînez-la, faites-lui passer son test. Le gain par minute s'affiche sous
   votre argent, et l'argent monte chaque seconde.

**F** sur le PC ouvre sa fiche : démonter une pièce, l'arrêter, ou le déplacer. **F1** donne de l'argent et des niveaux.

## Les règles

| Règle | Détail |
|---|---|
| Où poser | Partout dans votre logement, s'il y a la place. Jamais dehors ni chez un autre joueur |
| Une chose à la fois | Des cartons, une pièce, des cartons pliés, ou le PC |
| Câble d'alimentation | 2, 3 ou 5 m, jusqu'à une prise murale |
| Câble internet | 2, 5 ou 10 m, jusqu'à la box |
| Déplacer le PC | Il faut l'éteindre. Ses deux câbles se débranchent |
| Une seule IA | De la version 1 à la version 20. Chaque version demande plus de mémoire et plus de calcul |
| Revenus | Chaque seconde. Plus le PC et la version sont puissants, plus elle rapporte |
| Hors entraînement | L'IA rapporte la moitié, tant qu'un ordinateur est allumé |
| Test | Il met la nouvelle version en service. Avant lui, elle ne compte pas |

Ces chiffres sont une première proposition, à régler en jouant.

## Pas encore là

- Déménager dans un plus grand bâtiment, avoir plusieurs PC, appeler un électricien : c'est la version 0.6.0.
- Les clients et les contrats, puis le multijoueur.

## Ce qui a changé dans la scène `Jeu`

Tout est relié par le menu **AI Industry → Reconstruire la chambre**. L'établi n'existe plus.

| GameObject | Composants | Références dans l'Inspector |
|---|---|---|
| `Espace_Chambre/PC_Du_Joueur` | `MachineView`, `AssemblyCamera` | Place, Chassis, Slots, Cables, Power Cord, Network Cord |
| `Espace_Chambre/Objets_Poses` | `RoomItemsView` | Prefab → `ObjetPose` |
| `Espace_Chambre/Box_Internet` et prises | `SocketView` | Socket Id, Kind, Plug Point, Marker |
| `Bac_A_Cartons` | `TrashView` | Lid, Mouth, Carton |
| `Joueur` | `PlacementController`, `HeldItemView`, `FocusZoom` | Caméra, matériaux de l'aperçu |

## Modifier sans tout casser

- **Durée, mémoire et gains de chaque version** : `Scripts/Core/Labo/AiModel.cs`.
- **Prix et longueur des câbles** : `Scripts/Core/Materiel/ProductCatalog.cs`.
- **Place des prises** : `Scripts/Editor/BedroomBuilder.cs`, puis reconstruire la chambre.

## Les nouveaux scripts

Emplacement : `Assets/AIIndustry/Scripts/`

| Fichier | Rôle |
|---|---|
| `Gameplay/Materiel/MachineView.cs` | Le PC posé : pièces, câbles, couché puis debout |
| `Gameplay/Materiel/CartonView.cs`, `RoomItemView.cs`, `TrashView.cs` | Cartons, objets posés, bac |
| `Gameplay/Joueur/PlacementController.cs`, `Materiel/Hologram.cs` | Aperçu et pose |
| `Gameplay/Joueur/FocusZoom.cs` | Rapproche la vue pendant le montage |
| `Gameplay/Espaces/SocketView.cs` | Prise murale ou box internet |
| `UI/ComputerSheetView.cs` | La fiche du PC |

## Ressources

- Pièces, câbles et fiches : modèles créés pour ce projet, dans `Outils/blender/composants.py`.
- Cartons, box et bac : fabriqués par `HardwareBuilder.cs` et `OutsideBuilder.cs`.
- Sons du carton plié et jeté : tirés de sons CC0 déjà dans le jeu, voir `Audio/SOURCES.md`.
