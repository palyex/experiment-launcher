# Phase 3 : le vrai PC, son bureau et votre première IA (version 0.3.0)

![Un PC haut de gamme en marche](captures/titan.jpg)

Rien de nouveau à installer. Votre partie de la version 0.2.0 est conservée.

## Ce que vous pouvez vérifier

1. **S'asseoir au PC** : allumez le vieil ordinateur, visez son écran, **E**. Le bureau s'affiche en plein écran.
   Double-cliquez sur une icône. Les fenêtres se déplacent, s'agrandissent et se réduisent. **Échap** pour vous lever.
2. **Commander** : ouvrez **Vis & Puces**, ajoutez le **Kit Récup** (100 €), puis « Commander ».
3. **Ramasser** : sur le parking, un seul **E** prend tous les cartons. Un **E** sur l'établi les déballe.
4. **Monter** : la vue passe au-dessus de l'établi. Un clic par pièce : elle se pose, s'enclenche, et les vis se serrent.
   Un clic par câble, puis « Démarrer le PC ».
5. **Utiliser votre PC** : bouton « Utiliser le PC », ou **E** sur l'écran de l'établi.
6. **Créer une IA** : application **Atelier IA**. Choisissez un domaine, une taille, des données et un nom.
   Le vieil ordinateur met 3 minutes pour une petite IA ; un PC puissant, quelques secondes.
7. **La publier** : elle rapporte de l'argent toutes les 10 secondes, puis de moins en moins avec le temps.
8. **Progresser** : l'expérience débloque du matériel. Après un premier PC, « Tout monter » assemble les suivants tout seul.

**F1** donne de l'argent et des niveaux, pour tout essayer.

## Les applications

![La boutique Vis & Puces](captures/boutique.jpg)

| Application | À quoi elle sert |
|---|---|
| Vis & Puces | Boutique : kits, 9 rayons, recherche, fiche produit, panier, suivi des colis |
| Atelier IA | Entraîner, publier et retirer vos IA |
| Terminal | Les mêmes actions au clavier. Tapez `aide` |
| Moniteur | Activité, puissance et pièces du PC |
| Banque | Solde, revenus, derniers mouvements |
| Premiers pas | Les prochaines étapes, cochées au fur et à mesure |
| Réglages | Fond d'écran, volume, souris |

![Une IA en cours d'entraînement](captures/atelier.jpg)

## Le matériel

65 produits, de 7 € à 9 900 €. Vous commencez avec un boîtier beige et des pièces d'occasion ; le haut de gamme est
vitré et éclairé. Chaque produit demande un **niveau**, et 10 demandent aussi un **local** : garage ou entrepôt.
Ces locaux n'existent pas encore, donc ces produits restent verrouillés dans la boutique jusqu'à la Phase 5.

| Règle | Détail |
|---|---|
| Support du processeur | A3, A4, B5 ou C6 : le même que la carte mère |
| Mémoire | DDR3, DDR4 ou DDR5, selon la carte mère |
| Puissance de calcul | En **TOPS** : processeur + carte graphique. Elle fixe la vitesse d'entraînement |
| Mémoire IA | Celle de la carte graphique, ou la moitié de la mémoire. Elle fixe la taille d'IA possible |
| Taille d'IA | Petite 2 Go, moyenne 8 Go, grande 24 Go, géante 48 Go |
| Limites | 9 colis par livraison, 40 pièces dans l'armoire, une IA en ligne par domaine |

Les autres règles de compatibilité sont celles de la [Phase 2](PHASE-2.md).

## Ce qui a changé par rapport au plan

- **L'atelier d'IA et les niveaux étaient prévus en Phase 4.** Ils arrivent maintenant, car vous vouliez un ordinateur utile.
- **L'électricité, les factures et la chaleur** étaient prévues ici : elles passent à l'étape suivante.
- Les chiffres (prix, durées, revenus) sont une première proposition, à régler en jouant.

## Pas encore là

- Des clients et des contrats : pour l'instant, une IA publiée trouve son public toute seule.
- Plusieurs PC à la fois, et leur placement dans la pièce.
- Le garage et l'entrepôt.

## Ce qui a changé dans la scène `Jeu`

Tout est relié par le menu **AI Industry → Reconstruire la chambre**.

| GameObject | Composants | Références dans l'Inspector |
|---|---|---|
| `Espace_Chambre/Etabli` | `WorkbenchView` | Slots (8), Cables (3), Sleeves (5), Assembly Camera, Screen |
| `…/Etabli/Machine/Place_…` (8) | `PartSlot` | Models → `ModelesProduits`, Category, Support, Screw |
| `…/Etabli/Machine/Cable_…` (3) | `PowerCable` | Strands, Spread, Plug Size |
| `…/Etabli/Camera_Montage` | `Camera`, `AssemblyCamera` | View Point → `Vue_Montage`, Lamp |
| `…/Etabli/Ecran_Controle` | `ComputerScreenView` | Computer vide = PC de l'établi |
| `…/Bureau/Ecran` | `ComputerScreenView` | Computer → `Ordinateur` |
| `Interface` | `UIDocument`, `GameUI` | Bootstrap, Art → `ImagesInterface` |

## Modifier sans tout casser

- **Prix, niveaux, puissances** : `Scripts/Core/Materiel/ProductCatalog.cs`. Ne changez jamais un identifiant (`Id`).
- **Kits de la boutique** : `Scripts/Core/Materiel/ProductKit.cs`.
- **Durée, qualité et revenus des IA** : `AiCatalog`, dans `Scripts/Core/Labo/AiModel.cs`.
- **Couleurs et mise en page** : `UI/Styles/`. Les couleurs communes sont en haut de `Base.uss`.
- **Un modèle 3D** : `Outils/blender/composants.py`, puis reconstruire la chambre.

## Les nouveaux scripts

Emplacement : `Assets/AIIndustry/Scripts/`

| Fichier | Rôle |
|---|---|
| `Core/Labo/AiModel.cs`, `AiLab.cs` | Règles des IA : entraînement, qualité, revenus |
| `Core/Progression/PlayerProgress.cs` | Expérience, niveaux, locaux |
| `Core/Materiel/ProductKit.cs` | Kits conseillés |
| `Core/Commandes/LabCommands.cs` | Les demandes du joueur à l'atelier |
| `Gameplay/Materiel/PartSlot.cs`, `PowerCable.cs` | Mouvement des pièces, des vis et des câbles |
| `Gameplay/Materiel/AssemblyCamera.cs` | Vue de dessus pendant le montage |
| `Gameplay/Materiel/ComputerScreenView.cs` | Écran que l'on peut utiliser |
| `UI/AssemblyView.cs` | Interface de montage |
| `UI/Objectives.cs` | Prochaine étape du joueur |
| `UI/Bureau/DesktopView.cs`, `AppWindow.cs` | Bureau, barre des tâches, fenêtres |
| `UI/Bureau/…App.cs` | Une application par fichier |
| `UI/Ui.cs`, `LineChart.cs`, `InterfaceArt.cs` | Outils d'interface, courbes, images |
| `Editor/ProductBuilder.cs` | Transforme les modèles Blender en produits du jeu |

Supprimés : `ShopView`, `BuildSheetView`, `ItemRow`, `WorkbenchSlotView`, `LooseCableView`, `PowerButtonView`,
`ShopTerminalView`, remplacés par les précédents.

## Tests automatiques

**Window → General → Test Runner** : 49 tests des règles (**EditMode**) et 40 dans la vraie scène (**PlayMode**).

## Ressources

- Modèles 3D, photos de produits et fonds d'écran : créés pour ce projet avec Blender. Les marques sont inventées.
- Icônes : [Lucide](https://lucide.dev), licence ISC. Polices : Manrope et JetBrains Mono, licence OFL.
- Sons : freesound.org en CC0, et trois carillons originaux. Liste dans `Assets/AIIndustry/Audio/SOURCES.md`.
