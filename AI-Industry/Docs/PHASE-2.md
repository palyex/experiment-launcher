# Phase 2 : acheter, monter, démarrer

![Les colis livrés sur le parking](captures/livraison.jpg)

> Ce guide décrit la version 0.2.0. La boutique, le transport et le montage ont changé : voir la [Phase 3](PHASE-3.md).

Les commandes et l'installation d'Unity sont dans le [guide de la Phase 1](PHASE-1.md). Rien de nouveau à installer.

## Ce que vous pouvez vérifier

1. **Sortir** : visez la porte, **E**. Dehors : votre parking, la route, et cinq terrains libres pour les futurs joueurs.
2. **Acheter** : allumez l'ordinateur du bureau, visez son écran, **E**. La boutique s'ouvre.
   Un premier PC complet : Kolm Mini, Vireo A4-M, Nivor 4, Brise S, Lumen 8, Galet 256, Volta 400 (**311 €** sur vos 500 €).
3. **Recevoir** : la camionnette arrive en 8 secondes et les cartons apparaissent dans la zone orange du parking.
4. **Porter** : visez un carton, **E**. Vous tenez la pièce ; vous n'en portez qu'une à la fois.
5. **Monter** : sur l'établi, à gauche du bureau. Commencez par le boîtier. La fiche à gauche de l'écran dit ce qui manque.
6. **Brancher** : visez le câble orange, à côté de l'alimentation, **E**, une fois par câble.
7. **Démarrer** : le bouton argenté sur le bord droit du boîtier. L'écran de contrôle s'allume.
8. **Se tromper** : essayez de démarrer sans câble, ou de monter une pièce incompatible. Le jeu dit pourquoi.
9. **Ranger** : visez l'armoire avec une pièce en main. Les mains vides, elle s'ouvre : reprendre ou renvoyer une pièce.
10. **Reprendre** : quittez puis relancez. Argent, pièces, machine et lampes sont comme vous les aviez laissés
    (vous réapparaissez dans la chambre).

Le volume se règle dans le menu **Échap**. **F1** permet de gagner de l'argent pour tout essayer, ou de repartir de zéro.

## Les règles

| Règle | Détail |
|---|---|
| Carte mère et boîtier | Une carte standard n'entre pas dans un boîtier compact |
| Processeur et carte mère | Même support (A4 ou B5) |
| Mémoire et carte mère | Même génération (DDR4 ou DDR5) |
| Carte graphique et boîtier | Pas plus longue que la place disponible |
| Refroidisseur | Assez puissant pour le processeur, sinon refus de démarrer |
| Alimentation | Au moins la consommation affichée sur la fiche |
| Affichage | Certains processeurs exigent une carte graphique |
| Démontage | Dans l'ordre inverse, machine arrêtée |
| Remboursement | Complet, tant que le jeu ne permet pas de gagner de l'argent (Phase 4) |

Limites : 9 colis en attente sur le parking, 16 pièces dans l'armoire, une seule machine sur l'établi.

## Pas encore là

- La machine ne calcule rien et ne coûte pas d'électricité : c'est la Phase 3.
- Les ateliers voisins sont vides et fermés : ils attendent le multijoueur, Phase 6.
- Vous ne pouvez pas encore déménager dans un garage ou un entrepôt : Phase 5.

## Ce qui a été ajouté dans la scène `Jeu`

Tout est déjà relié par le menu **AI Industry → Reconstruire la chambre**.

| GameObject | Composants | Références dans l'Inspector |
|---|---|---|
| `Espace_Chambre/Etabli` | `WorkbenchView` | Cables (3), Screen, Screen On / Off, Screen Glow, Fan |
| `…/Etabli/Machine/Place_…` (8) | `WorkbenchSlotView` | Models → `ModelesProduits`, Category |
| `…/Machine/Cable_A_Brancher` | `LooseCableView` | Coil |
| `…/Machine/Bouton` | `PowerButtonView` | Case Slot, Button, Ring, matériaux |
| `…/Armoire` | `StorageView` | – |
| `…/Bureau/Ecran` | `ShopTerminalView` | Computer → `Ordinateur` |
| `…/Porte/Gonds` | `DeviceView`, `RockerDeviceVisual` | Device Id `porte`, textes et sons |
| `…/Livraisons/Emplacement_…` (9) | `ParcelView` | Slot, Box |
| `…/Camionnette` | `DeliveryVan` | Body, Wheels, Engine, trajet |
| `Quartier` | Décor, `GroundSurface` sur les sols | Bruit de pas |
| `Sons` | `SoundPlayer`, `GameSounds` | Library → `Sons` |
| `Ambiance_Exterieure` | `AudioSource`, `OutdoorAmbience` | Volumes dedans et dehors |

## Modifier sans tout casser

- **Prix et produits** : `Scripts/Core/Materiel/ProductCatalog.cs`. Changez un prix librement, jamais un identifiant (`Id`) : il est écrit dans les sauvegardes.
- **Délai de livraison, taille de l'armoire** : constantes en haut de `Scripts/Core/Materiel/PlayerHardware.cs`.
- **Un son** : remplacez le fichier du même nom dans `Audio/`. Volumes : `Settings/Jeu/Sons`.

## Les nouveaux scripts

Emplacement : `Assets/AIIndustry/Scripts/`

| Fichier | Rôle |
|---|---|
| **Core/Materiel/** | **Règles, sans Unity** |
| `ProductDefinition.cs`, `ProductCatalog.cs` | Fiche d'un produit, liste des 20 produits |
| `HardwareItem.cs` | Une pièce possédée et l'endroit où elle se trouve |
| `ComputerBuild.cs` | Machine de l'établi : compatibilité, câbles, diagnostic |
| `PlayerHardware.cs` | Commandes, livraisons, mains, rangement, montage |
| `Core/Commandes/HardwareCommands.cs` | Les demandes du joueur |
| `Core/Sauvegarde/GameSave.cs` | Contenu du fichier de sauvegarde |
| **Gameplay/** | **Monde 3D et sons** |
| `Materiel/…View.cs` | Un script par objet utilisable, voir le tableau ci-dessus |
| `Materiel/ProductModel.cs`, `ProductModelLibrary.cs` | Modèle 3D de chaque produit |
| `Materiel/HardwareTexts.cs` | Noms et caractéristiques affichés |
| `Joueur/HeldItemView.cs` | Pièce tenue devant soi |
| `Exterieur/DeliveryVan.cs` | Camionnette |
| `Interaction/ScreenChannel.cs` | Un objet demande l'ouverture d'un écran |
| `Espaces/SpaceContext.cs` | Ce que reçoivent les objets d'un local |
| `Sauvegarde/SaveStore.cs`, `AutoSave.cs` | Fichier sur le disque, enregistrement automatique |
| `Audio/…` | Bibliothèque, lecture, pas, ambiance, sons continus |
| **UI/** | **Interface** |
| `ShopView.cs`, `StorageScreenView.cs`, `ItemRow.cs` | Boutique et armoire |
| `BuildSheetView.cs` | Fiche de la machine |
| **Editor/** | **Construction du décor** |
| `SceneBuilder.cs`, `HardwareBuilder.cs`, `OutsideBuilder.cs` | Outils communs, établi et pièces, extérieur |

## Sauvegarde

Sous Windows : `%USERPROFILE%\AppData\LocalLow\AI Industry\AI INDUSTRY\partie.json`, enregistrée deux secondes après chaque
changement. La version précédente est gardée à côté et reprend le relais si le fichier est abîmé. Une sauvegarde modifiée
à la main repasse par les règles : elle ne peut pas créer un montage impossible.

## Tests automatiques

**Window → General → Test Runner**, comme en Phase 1 : 38 tests des règles (**EditMode**) et 32 dans la vraie scène (**PlayMode**).

## Ressources

Modèles 3D, textures et marques inventés pour ce projet. Les sons viennent de freesound.org, tous en licence CC0
(domaine public) : liste dans `Assets/AIIndustry/Audio/SOURCES.md`.
