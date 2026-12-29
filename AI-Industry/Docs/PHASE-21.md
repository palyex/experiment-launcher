# Phase 21 : installer chez le client, conduire et percuter

## Ce qui est nouveau

- **Installation chez le client (îles)** : on sonne, le client vient ouvrir, on entre, on pose le PC sur son bureau, on branche alimentation, internet et écran, puis on l'allume. L'écran montre le démarrage et l'installation de l'IA. Le client paie à la fin. Dès que le PC est posé, le délai ne court plus. À la montagne, le PC se remet toujours sur le pas de la porte.
- **Huit clients** : sept maisons meublées et la paillote de Moana, où l'on installe le PC sur le comptoir.
- **Conduite** : braquage plus fort et plus rapide, dérapage, crissement et traces de pneus.
- **Accidents** : étincelles, verre, débris, fumée, tonneaux. Le véhicule se remet seul sur ses roues. Rien ne tombe en panne.
- **Électricien** : il descend de sa camionnette, entre, ouvre le tableau et y travaille un peu plus d'une minute. Le compteur monte à la nouvelle puissance sans couper le courant.
- **Sons** : tous enregistrés en vrai (CC0, voir `Audio/SOURCES.md`).

## Où c'est

- Règles de l'installation : `Core/Clients/PlayerOrders.cs`, `Core/Commandes/RegionCommands.cs`
- Pièce du client : `Gameplay/Clients/`, construite par `Editor/CustomerRoomBuilder.cs`
- Conduite et accidents : `Gameplay/Vehicules/VehicleView*.cs`, `CrashEffects.cs`, `Editor/CrashBuilder.cs`
- Électricien : `Gameplay/Exterieur/ElectricianView.cs`, `Gameplay/Espaces/PowerPanelView.cs`
- Maisons : `Outils/blender/tropiques.py` (`rue-visite-1` à `rue-visite-4`)

## Ce qui n'est pas vérifiable ici

Une vraie partie entre deux ordinateurs éloignés, la fluidité sur une vraie carte graphique, la sensation au volant et l'écoute des sons.
