# Version 0.25.0 : l'avion et les vrais chalets

## L'avion
- `AirplaneView` (Gameplay/Quartier) : avion de ligne à utiliser à pied. Il allume ses moteurs, roule, décolle, vu du bord de la piste, puis `GameBootstrap.TakeOff` change de région. On descend au pied de l'avion de l'autre aérodrome.
- `AirfieldBuilder` (Editor) : piste balisée, parking, aérogare, manche à air, avion. Utilisé en ville (sud), à la montagne (nord du village) et aux îles (ouest du rond-point).
- Liaisons : ville → montagne ; montagne → îles ; îles → ville ou montagne. Aucune liaison directe de la ville vers les îles.
- Modèles : `Outils/blender/avion.py`.

## Les chalets du joueur
- Petit chalet : mazot à volets rouges, désormais à étage, balcon de bois découpé.
- Grand chalet : pierre et colombages, verrière sur deux étages, balcon à croix de bois et bain nordique.
- Refuge : métal noir, balcon de verre et brasero.
- Observatoire : un balcon de verre à chacun des deux étages.
- `InteriorBuilder.BuildBay` : la baie coulissante des villas sert maintenant à tous les logements.
- `PlayerSave.plan` : une partie d'avant la 0.25.0 voit ses PC de la montagne rangés aux nouvelles places, rebranchés et relancés.
