# Phase 20 : les îles tropicales

## Ce qui est nouveau

- **Région « Les îles »** : après l'observatoire (150 000 000 € et une IA en version 26). Une île principale, six petites îles, une vraie mer qui bouge, des plages, une jungle et un volcan. On garde argent, véhicules, avatar et animaux.
- **Quatre logements** : petite villa, grande villa, marina, palais du lagon (trois étages, ascenseur, atelier). Chacun a son ponton privé.
- **Bateaux** : barque, hors-bord et bateau de livraison. Ils suivent les vagues, glissent dans les virages et s'échouent sur le sable. On descend sur un ponton ou une plage, jamais en pleine mer.
- **Livraisons** : une flèche indique le client, la distance, le temps restant et l'état du PC. Les chocs abîment le PC transporté. À l'arrivée, un reçu montre les étoiles et le pourboire (livré vite, intact, en tournée). De bons avis donnent plus de commandes à la fois.
- **Mini PC** : 26 pièces et 4 kits, 2,5 fois plus petits. Leurs pièces ne vont qu'entre elles. Ils coûtent plus cher à puissance égale, prennent une seule place à bord et résistent mieux aux chocs.
- **Nage** : on flotte, on remonte sur un ponton avec la touche de saut.
- **Sons** : vagues, mouettes, moteur de bateau et pas dans le sable, tous enregistrés en vrai (CC0, voir `Audio/SOURCES.md`).

## Où c'est

- Règles : `Core/Espaces/RegionCatalog.cs`, `Core/Clients/PlayerOrders.cs`, `Core/Materiel/MiniCatalog.cs`
- Plan de l'archipel : `Gameplay/Quartier/IslandsPlan.cs`
- Mer : `Gameplay/Exterieur/SeaView.cs`, `Art/Shaders/Mer.shader`
- Bateaux : `Gameplay/Vehicules/VehicleView.Boat.cs`, `Editor/VehicleBuilder.Bateaux.cs`
- Décor : `Editor/IslandsBuilder.cs`, `VillaBuilder.cs`, `LagoonBuilder.cs`
- Interface : `UI/DeliveryView.cs`, applications Région, Véhicules, Clients et boutique
- Modèles : `Outils/blender/tropiques.py`, `bateaux.py`, `mini.py`

## Ce qui n'est pas vérifiable ici

Une vraie partie entre deux ordinateurs éloignés, la fluidité sur une vraie carte graphique, et l'écoute des sons.
