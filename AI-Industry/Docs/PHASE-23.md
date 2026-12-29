# Phase 23 : de vraies villas, 42 composants et des événements

## Ce qui est nouveau

- **Villas des îles** : les quatre logements du joueur ont chacun leur architecture, avec baie vitrée qui s'ouvre et balcon.
- **42 composants** : boîtiers à thème (arcade, bambou, hi-fi, hublot, panda, récif, volcan) et pièces assorties.
- **Accidents et pompiers** : de temps en temps, dans chaque région, une voiture accidentée prend feu et les pompiers viennent l'éteindre. C'est un décor propre à chaque ordinateur : en ligne, deux joueurs ne voient pas le même accident.
- **Trombe d'eau** : pendant un orage aux îles, elle tourne au large puis lance une grande vague sur la plage. Tous les joueurs la voient au même moment. Rien n'est cassé.

## Où c'est

- Villas : `Editor/VillaBuilder.cs`, `Editor/OutsideBuilder.Iles.cs`, `Gameplay/Espaces/SlidingDeviceVisual.cs`, `Outils/blender/tropiques.py`
- Composants : `Outils/blender/collection.py`, `Core/Materiel/ProductCatalog.cs`
- Accidents : `Gameplay/Quartier/RoadAccident.cs`, `FireEngine.cs`, `Firefighter.cs`, `CarFire.cs`, `Editor/AccidentBuilder.cs`
- Trombe : `Gameplay/Exterieur/SeaStorm.cs`, `Editor/StormBuilder.cs`, `Art/Shaders/Trombe.shader`
- Tests : `Tests/PlayMode/EventsSceneTests.cs`

## Ce qui n'est pas vérifiable ici

La fluidité sur une vraie carte graphique, l'écoute des sons et une vraie partie entre deux ordinateurs éloignés.
