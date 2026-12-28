# Phase 15 : la grande ville et les pièces détaillées (0.15.0)

## Ce que voit le joueur

- **Ville agrandie** : boulevard et six immeubles au nord, place avec mairie, cinéma et fontaine, parc avec étang, ponton, kiosque et jeux, rue des Cerisiers et terrain de basket au sud. Plus de passants et de voitures, sur de nouveaux trajets. La carte de la tablette suit.
- **Pièces de PC refaites** : processeurs différents selon la famille, barrettes à dissipateur découpé, SSD avec contrôleur ou radiateur fraisé, cartes mères avec bobines marquées et vraies broches, alimentations avec étiquette technique, cartes graphiques avec plaque arrière ajourée, gaines tressées, vrais cadres de ventilateur, fond de boîtier équipé.
- **Routes de la montagne réparées** : elles sont posées sur la neige, sans creux sur les côtés, et aucun véhicule ne peut en sortir. Si un joueur ou sa voiture tombe à l'eau, il revient sur la route.
- **« Je suis coincé »**, dans le menu Échap : ramène le joueur devant chez lui, avec son véhicule. (Ajout, pour ne plus jamais rester bloqué.)
- **Bords de route** : les tas de neige creux que l'on traversait sont remplacés par des murets de pierre enneigés et des barrières de chantier, solides. Lanternes, boîtes aux lettres et neige de la montée arrêtent aussi le joueur.
- **Boîtier** : une fois vide, il pouvait être « enlevé » de lui-même. Le PC disparaissait sous la vue de montage et l'écran du joueur ne revenait jamais. Le boîtier ne se démonte plus ; vide, la fiche propose « Ranger », et la vue revient toujours au joueur.
- **PC livré** : porté, le PC est accroché aux mains ; livré, seul son suivi était supprimé et le modèle restait dans les mains. Il part maintenant avec le client.

## Où c'est

| Quoi | Fichier |
|---|---|
| Nouveaux quartiers | `Scripts/Editor/OutsideBuilder.Centre.cs` |
| Trajets des voitures et des passants | `Scripts/Gameplay/Quartier/TownPlan.cs` |
| Canards de l'étang | `Scripts/Gameplay/Quartier/FloatingDecor.cs` |
| Modèles de la ville | `Outils/blender/centre.py` |
| Retour sur la route | `Scripts/Gameplay/Joueur/Rescue.cs` |
| Accotements, murets, barrières | `Scripts/Editor/MountainBuilder.cs`, `Outils/blender/alpages.py` |
| Pièces de PC | `Outils/blender/composants.py` |

Les pièces ont plus de détails, donc plus de triangles : `ProductBuilder.Import` demande à Unity d'en préparer des versions allégées, dessinées de loin.

## Pourquoi les voitures traversaient les limites

Les murs invisibles de la montagne sont sur la couche « Ignore Raycast », pour que l'on puisse viser à travers. `DrivableView.PushOut` cherchait les obstacles sans cette couche : il ne les voyait pas. Il l'inclut maintenant, sauf pour les personnages.

Vérifié par `Tests/PlayMode/MountainRoadTests.cs`.
