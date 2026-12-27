# Phase 4 : électricité et chaleur (version 0.4.0)

![L'application Énergie](captures/energie.jpg)

Rien de nouveau à installer. Votre partie de la version 0.3.0 est conservée.

## Ce que vous pouvez vérifier

1. **Le compteur** : en haut à gauche, sous votre argent, vous voyez les watts consommés et la température.
2. **Le tableau électrique** : il est au mur, entre l'armoire et la porte. Ses voyants se remplissent quand vous consommez.
   **E** coupe tout le courant, **E** le remet. Votre PC s'éteint avec, comme en vrai.
3. **L'application Énergie** : double-cliquez dessus sur le bureau de l'ordinateur. Vous y éteignez les appareils à distance,
   et vous achetez une installation plus puissante, un ventilateur ou un climatiseur.
4. **Faire sauter le courant** : montez un gros PC (Kit Titan), allumez tout et lancez un entraînement. Vous avez 6 secondes
   pour éteindre quelque chose. Trop tard ? Allez au tableau.
5. **Faire chauffer** : le même PC, avec une installation de 1 200 W, monte vers 85 °C et commence à ralentir.
   Ouvrez la porte ou allumez un ventilateur : il refroidit.

**F1** donne de l'argent et des niveaux, pour tout essayer.

![Le ventilateur et le climatiseur dans la chambre](captures/rafraichir.jpg)

## Les règles

| Règle | Détail |
|---|---|
| Installation | 600 W au départ, puis 1 200 W (250 €) et 2 400 W (900 €) |
| Surcharge | Le courant saute après 6 secondes au-dessus de la limite |
| PC au repos | Il consomme 35 % de sa puissance maximale, 100 % pendant un entraînement |
| Facture | Toutes les 3 minutes : 0,80 € par minute pour 100 W |
| Facture impayée | Le reste s'ajoute à la suivante. Le courant n'est **jamais** coupé pour ça |
| Chaleur | Chaque watt consommé chauffe la pièce. Dehors, il fait 21 °C |
| Trop chaud | Le PC ralentit au-dessus de 85 °C et s'arrête à 100 °C, sans rien casser |
| Refroidisseur | Plus il est grand pour votre processeur, plus le PC reste froid |
| Porte ouverte | Un quart de chaleur en moins dans la pièce |
| Ventilateur | 45 €, 45 W : un tiers de chaleur en moins |
| Climatiseur | 390 €, 450 W : rejette 900 W de chaleur dehors |

Les kits Récup, Compact et Atelier n'ont besoin de rien : au début, vous pouvez oublier la chaleur.
Ces chiffres sont une première proposition, à régler en jouant.

## Pas encore là

- Des clients et des contrats : c'est la prochaine étape.
- Le garage, l'entrepôt, et plusieurs PC à la fois.
- Déplacer le ventilateur ou le climatiseur : leur place est fixe.

## Ce qui a changé dans la scène `Jeu`

Tout est relié par le menu **AI Industry → Reconstruire la chambre**.

| GameObject | Composants | Références dans l'Inspector |
|---|---|---|
| `Espace_Chambre/Tableau_Electrique` | `DeviceView`, `RockerDeviceVisual`, `PowerPanelView` | Segments (14 voyants), matériaux Off, Normal, High, Overload |
| `Espace_Chambre/Ventilateur` | `DeviceView`, `EquipmentView`, `ModelDeviceVisual`, `LoopDeviceVisual` | Model → `ventilateur`, Loop → `Souffle` |
| `Espace_Chambre/Climatiseur` | les mêmes | Model → `climatiseur`, Loop → `Souffle` |

Chaque `DeviceView` a un nouveau champ **Watts**. Les appareils branchés au mur ont maintenant le tableau comme **Power Source**.

## Modifier sans tout casser

- **Tous les chiffres ci-dessus** : `Scripts/Core/Energie/EnergyCatalog.cs`.
- **Consommation d'une lampe** : champ Watts dans `BedroomBuilder.cs`, puis reconstruire la chambre.

## Les nouveaux scripts

Emplacement : `Assets/AIIndustry/Scripts/`

| Fichier | Rôle |
|---|---|
| `Core/Energie/EnergyCatalog.cs` | Les chiffres : prix, limites, températures |
| `Core/Energie/PlayerEnergy.cs` | Les règles : disjoncteur, facture, chaleur |
| `Core/Commandes/EnergyCommands.cs` | Les demandes du joueur : améliorer, acheter |
| `Gameplay/Espaces/PowerPanelView.cs` | Voyants du tableau électrique |
| `Gameplay/Espaces/EquipmentView.cs` | Montre un équipement une fois acheté |
| `Gameplay/Espaces/EnergyView.cs`, `ModelDeviceVisual.cs` | Base commune, hélices et voyants |
| `UI/Bureau/EnergyApp.cs` | L'application Énergie |
| `UI/ArcMeter.cs`, `EnergyTexts.cs` | Compteur en arc, textes et mesures |

## Tests automatiques

**Window → General → Test Runner** : 60 tests des règles (**EditMode**) et 44 dans la vraie scène (**PlayMode**).

## Ressources

- Tableau, ventilateur et climatiseur : modèles créés pour ce projet, dans `Outils/blender/composants.py`.
- Sons du disjoncteur et du climatiseur : fabriqués à partir de sons CC0 déjà présents dans le jeu.
