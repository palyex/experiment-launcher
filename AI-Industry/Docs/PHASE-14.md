# La montagne : nouvelle région, carte et PC à livrer (version 0.14.0)

![La route et le village de Valcime](captures/montagne-14.jpg)

Rien à installer. Votre partie est conservée et vous restez en ville tant que vous n'avez pas choisi de partir.

## Ce que vous pouvez vérifier

1. **Application « Carte »** : le plan de votre région vu du ciel. Molette pour zoomer, glissez pour vous déplacer.
   Votre maison, les magasins, votre véhicule, vos clients et vos amis y sont marqués.
2. **Application « Région »** : la montagne, avec ses conditions : habiter le centre de données, une IA en version 20, et 2 000 000 € (18 et 250 000 € avant la 0.14.1).
3. **Le départ** : vous gardez votre argent, vos véhicules, votre avatar et vos animaux. Tout le reste repart de zéro.
   On ne revient plus habiter en ville, mais on peut y retourner en visite par le tunnel.
4. **Le village de Valcime** : votre plateau, la route en colimaçon, la place et son marché, la rivière et le pont.
5. **Quatre logements**, chacun remplaçant le précédent sur votre terrain : petit chalet, grand chalet (900 000 €, IA 5),
   Refuge des cimes (7,5 M€, IA 12) et Observatoire (50 M€, IA 20). Les deux derniers ont un étage et accueillent des serveurs.
6. **Plus besoin de refroidir** : le froid s'en charge.
7. **PC à livrer**, dans l'application Clients : acceptez une commande, montez un PC qui convient, portez-le jusqu'à la porte signalée par un faisceau.
8. **Coffres** : le PC et les cartons se rangent dans votre véhicule. Deux véhicules de montagne : le tout-terrain et la chenillette.
9. **Montage** : la vue suit la pièce et se resserre quand elle s'enclenche, une onde part du contact, les vis finissent sur un éclat,
   le PC terminé lance des confettis et le démarrage une vague de lumière.

## Bon à savoir

- À la montagne, les composants coûtent dix fois plus cher. L'IA y rapporte six fois plus.
- Quatre commandes au maximum en même temps. Un PC livré appartient au client, avec toutes ses pièces.
- 18 composants nouveaux : séries Chalet, Glacier et Aurore.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Conditions de départ, prix et gains par région | `Scripts/Core/Espaces/RegionCatalog.cs` |
| Prix des logements | `Scripts/Core/Espaces/PremisesCatalog.cs` |
| Commandes des clients | `Scripts/Core/Clients/OrderCatalog.cs` |
| Véhicules et taille des coffres | `Scripts/Core/Vehicules/VehicleCatalog.cs` |
| Relief, route et village | `Scripts/Editor/MountainTerrain.cs`, `MountainBuilder.cs` |
| Intérieurs | `Scripts/Editor/ChaletBuilder.cs`, `RefugeBuilder.cs` |
| Meubles et décors | `Outils/blender/montagnard.py`, `alpages.py` |
| Applications Carte et Région | `Scripts/UI/Bureau/MapApp.cs`, `RegionApp.cs` |
| Effets du montage | `Scripts/Gameplay/Materiel/AssemblySparkle.cs`, `AssemblyCamera.cs` |

Rien à régler dans l'Inspector : `ProjectBuilder.Rebuild` crée tout.

## Le tunnel (version 0.14.1)

Les deux tunnels de la ville mènent à la montagne, et celui de la montagne ramène en ville. On y roule ou on y marche.

- C'est une **visite** : la maison, les PC et l'IA restent dans leur région et continuent de tourner. Rien n'est vendu ni remis à zéro.
- Le passage est gratuit, et ouvert dès le début de la partie.
- Déménager à la montagne reste une renaissance, dans l'application Région.
- À la montagne, le tunnel est au bout ouest de la montée des Sapins. L'application Carte le montre dans les deux régions.
- En ligne, chacun prend le tunnel quand il veut. On ne voit que les amis qui sont dans la même région que soi.

## Dans la 0.14.1 aussi

- **Vrais sons** : les notes, coups graves et échos calculés ont disparu. Tout vient d'enregistrements réels en CC0 (`Audio/SOURCES.md`) : boîtier de PC ouvert, câbles branchés, tournevis, PC que l'on allume, vibraphone, harpe, sonnette.
- **Montagne plus chère** : 2 000 000 € et une IA en version 20 (`RegionCatalog`).

- **Neige refaite** : les photos de neige étaient couvertes de traces de pas ; `Outils/matieres.py neige` calcule une neige fraîche.
