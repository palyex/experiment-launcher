# Phase 24 — version 0.24.0

- **Ferry** : `FerryView` (sur `rue-ferry`). Le voyage commence une fois à bord (`TunnelView.entrance`), la rampe se lève, puis le bateau emporte le joueur et son véhicule pendant quelques secondes avant l'écran de voyage. La circulation passe derrière le rideau de la cale.
- **Livreurs** : `ServiceVan.Shape`, un véhicule par société. `DeliveryVan` n'envoie jamais deux fois de suite la même.
- **Circulation** : `TownBuilder.BuildCars` mélange voitures, quads, pick-up et camions (modèles : `Outils/blender/flotte.py`). Un quad a un pilote (`QuadRider`) et ne prend jamais feu.
- **Câbles** : `CordRoute` cherche un passage au sol autour des obstacles ; `CordView` y glisse le câble puis le fige tant que ses deux bouts ne bougent pas.
- **Prises** : `CallElectricianCommand` prend un étage. Les prises ajoutées sont enregistrées par rang (`EnergySave.sockets`) ; les anciennes parties sont reprises.
- **Multiprises** : `PlayerEnergy.StripHeat` dépend du nombre de PC allumés dessus. Un quart de cette chaleur remonte dans ses PC. Elle ne casse jamais.
