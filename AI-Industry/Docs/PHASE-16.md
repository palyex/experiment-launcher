# Phase 16 : montage détaillé, La Bonne Puce, tempêtes de neige et circulation à la montagne

## Ce qui est nouveau

- **Montage détaillé** : une seringue dépose la pâte thermique sur le processeur avant le ventirad, qui l'écrase en se posant. Un tournevis va de vis en vis et les serre. Une fois le PC complet, le film de protection du panneau se décolle avant que le PC se relève. Tout s'enchaîne seul, sans clic en plus.
- **Fiche du PC refaite** : chaque pièce est montrée en photo, et celle que l'on choisit tourne en grand, en 3D. On la démonte depuis sa vue.
- **Écran des watercoolings** : la pompe porte un écran rond qui s'allume avec le PC. Huit affichages (température, puissance, heure, IA, gains, vagues, égaliseur, petit visage) et huit couleurs, réglés dans la fiche du PC et sauvegardés.
- **Tablette limitée** : elle garde Carte, Clients, Énergie, Banque, Véhicules, Guide et Réglages. Le reste demande l'ordinateur du bureau.
- **La Bonne Puce**, application du PC : le joueur y met en vente un PC dont il ne veut plus, à prix bas, normal ou élevé. Plus c'est cher, plus les acheteurs se font attendre. Ils écrivent, on accepte, on refuse, ou on demande plus. Tout est calculé par la partie, jamais par l'écran.
- **Tempête de neige** : flocons étirés par le vent, rafales, poudrerie au ras du sol, visibilité réduite. La neige s'accumule vraiment sur les routes, les roues y laissent leurs traces, et l'adhérence baisse.
- **Déneigeuses** : quand la route est trop enneigée, les habitants s'arrêtent et trois déneigeuses sortent du tunnel. Leur lame dégage la voie, la circulation reprend, puis le reste fond.
- **Circulation à la montagne** : neuf voitures sur la montée et dans le village. Deux ronds-points et un second pont leur permettent de faire le tour. (Ajouts nécessaires pour qu'elles ne fassent pas demi-tour sur la route.)

## Où c'est

- `Core/Materiel/PlayerMarket.cs`, `Core/Commandes/MarketCommands.cs`, `UI/Bureau/MarketApp.cs`
- `Gameplay/Quartier/SnowyRoads.cs` (épaisseur de neige), `SnowPlough.cs`, `ValleyPlan.cs` (trajets)
- `Art/Shaders/NeigeRoute.shader`, `Art/Shaders/Pluie.shader`
- `Gameplay/Materiel/AssemblyTools.cs` (tournevis, seringue, pâte), `ProtectiveFilm.cs`, `PartSlot.cs` (qui les anime)
- `UI/ComputerSheetView.cs` (fiche), `Gameplay/Materiel/PartStudio.cs` (pièce en 3D)
- `Core/Materiel/CoolerScreen.cs` (réglage), `Gameplay/Materiel/CoolerScreen.cs` et `ScreenFaceElement.cs` (affichage)
- `UI/Bureau/DesktopApp.cs` : `IsOnTablet` dit si une application est sur la tablette
- `Outils/blender/deneigeuse.py`, `Outils/blender/outils.py`
