# Phase 16 : La Bonne Puce, tempêtes de neige et circulation à la montagne

## Ce qui est nouveau

- **La Bonne Puce**, application du PC : le joueur y met en vente un PC dont il ne veut plus, à prix bas, normal ou élevé. Plus c'est cher, plus les acheteurs se font attendre. Ils écrivent, on accepte, on refuse, ou on demande plus. Tout est calculé par la partie, jamais par l'écran.
- **Tempête de neige** : flocons étirés par le vent, rafales, poudrerie au ras du sol, visibilité réduite. La neige s'accumule vraiment sur les routes, les roues y laissent leurs traces, et l'adhérence baisse.
- **Déneigeuses** : quand la route est trop enneigée, les habitants s'arrêtent et trois déneigeuses sortent du tunnel. Leur lame dégage la voie, la circulation reprend, puis le reste fond.
- **Circulation à la montagne** : neuf voitures sur la montée et dans le village. Deux ronds-points et un second pont leur permettent de faire le tour. (Ajouts nécessaires pour qu'elles ne fassent pas demi-tour sur la route.)

## Où c'est

- `Core/Materiel/PlayerMarket.cs`, `Core/Commandes/MarketCommands.cs`, `UI/Bureau/MarketApp.cs`
- `Gameplay/Quartier/SnowyRoads.cs` (épaisseur de neige), `SnowPlough.cs`, `ValleyPlan.cs` (trajets)
- `Art/Shaders/NeigeRoute.shader`, `Art/Shaders/Pluie.shader`
- `Outils/blender/deneigeuse.py`
