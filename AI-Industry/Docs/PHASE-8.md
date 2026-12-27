# Un quartier qui vit (version 0.8.0)

![Le quartier l'après-midi, au coucher du soleil, la nuit et sous la pluie](captures/quartier.jpg)

Rien de nouveau à installer. Votre partie est conservée ; elle reprend un matin, à 8 h.

## Ce que vous pouvez vérifier

1. **La rue** : votre chambre fait maintenant partie d'une vraie maison. Autour, des maisons, des jardins, des haies, des
   arbres qui bougent au vent, des voitures garées, un passage piéton, des bancs, des fils électriques.
2. **Vos bâtiments** : chacun a sa toiture et ses murs, en brique pour le garage, en bardage pour l'entrepôt et le centre.
3. **Le jour et la nuit** : un jour dure 24 minutes, dont 6 de nuit. Le soir, les fenêtres et les lampadaires s'allument.
4. **La météo** : ciel dégagé, nuageux, couvert, pluie, orage, brouillard. La pluie mouille le sol et ne tombe pas chez vous.
5. **L'heure du jeu** : en haut à gauche avec le temps et la température dehors, et dans la barre du bureau de votre PC.
6. **Les sons** : oiseaux le jour, grillons la nuit, pluie, vent et tonnerre, étouffés quand vous êtes à l'intérieur.

**F1** ajoute deux boutons d'essai : avancer de 3 heures et changer la météo.

L'heure et la météo changent l'image et les sons seulement. Elles ne refroidissent pas vos PC et n'arrêtent pas les livraisons.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Durée du jour, suite des temps, température | `Scripts/Core/Monde/GameWorld.cs` |
| Couleurs du ciel, force du soleil, brume, pluie | `Scripts/Gameplay/Exterieur/SkyView.cs` |
| Place des maisons, arbres, voitures | `Scripts/Editor/OutsideBuilder.cs`, puis **AI Industry → Reconstruire le jeu** |
| Modèles 3D | `Outils/blender/exterieur.py`, avec Blender |
| Images des murs, sols et feuilles | `Outils/matieres.py` |

Les modèles sont faits pour ce jeu. Les images de brique, bitume, tuiles et autres matières viennent de
[Poly Haven](https://polyhaven.com), en licence CC0 : utilisation libre. Les sons sont listés dans `Audio/SOURCES.md`.
