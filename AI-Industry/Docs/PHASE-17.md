# Phase 17 : vrais coffres, vue du conducteur, conduite réaliste et passants à la montagne

## Ce qui est nouveau

- **Vrais coffres** : plus aucun écran. On passe derrière le véhicule, on ouvre le hayon ou les portes, on regarde l'endroit voulu et on pose. L'objet tombe, rebondit à peine et y reste, visible pendant tout le trajet : le vrai PC, la vraie pièce ou le carton avec sa photo. On le reprend en le visant. Le coffre se ferme quand on démarre. À plusieurs, chacun voit le chargement et le coffre ouvert des autres.
- **Vue du conducteur** : touche V au volant. On voit la planche de bord, ses mains sur le volant qui tourne, et la route par le pare-brise. La souris fait tourner la tête, jusqu'à la vitre arrière. Le choix est gardé pour la fois suivante.
- **Tableau de bord qui marche** : régime, vitesse, rapport engagé, frein à main, perte d'adhérence, neige sous les roues, heure, température dehors, cap et places prises dans le coffre.
- **Habitacles** : volant, sièges, planche de bord, aérateurs, levier, pédales et ceintures dans les cinq véhicules. Le conducteur se voit aussi de dehors, à travers les vitres.
- **Conduite plus réaliste** : la voiture a du poids. Elle s'élance, change de vitesse, plonge au freinage, penche dans les virages et ralentit seule quand on lâche. Trop vite dans un virage, ou frein à main serré, elle glisse. Un véhicule chargé accélère et freine moins bien, une côte le ralentit, la neige demande de la douceur.
- **Passants à la montagne** : dix-huit habitants en bonnet, pull et bottes, au village, au marché et sur le plateau. Ils traversent aux passages piétons, et on peut leur parler. Leurs phrases changent pendant une tempête.

## Où c'est

- `Gameplay/Vehicules/VehicleTrunk.cs` (coffre : ouvrir, viser, ranger), `LoadedView.cs` (une chose posée dedans)
- `Gameplay/Interaction/Interactable.cs` : `Resolve` permet à un objet d'en contenir d'autres
- `Gameplay/Vehicules/VehicleDriver.cs` (caméra du conducteur), `VehicleView.cs` (moteur, pneus, suspension)
- `Gameplay/Vehicules/Dashboard.cs` et `DashboardElement.cs` (compteurs)
- `Gameplay/Quartier/FootPaths.cs` (chemins des passants), `ValleyPlan.cs` (ceux de la montagne), `Passerby.cs`
- `Editor/VehicleBuilder.cs` : taille des coffres et réglages de chaque cabine
- `Outils/blender/interieur.py` (habitacles), `citadine.py`, `camion.py`, `montagne.py`, `quad.py`

## Ce qui n'est pas vérifiable ici

La fluidité sur une vraie carte graphique, et la sensation du volant au clavier : à régler d'après vos essais.
