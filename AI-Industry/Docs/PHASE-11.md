# En ligne, au volant et au pied des montagnes (version 0.11.0)

![Le quartier, les véhicules et le magasin](captures/quartier-11.jpg)

Rien à installer. Votre partie est conservée.

## Ce que vous pouvez vérifier

1. **Jouer en ligne** : au menu d'accueil, puis « Jouer en ligne ». Vous rejoignez une rue ouverte à tous, ou celle d'un ami avec
   son code. Il n'y a rien à héberger ni à configurer. Chacun garde sa partie solo.
2. **Une même rue** : les bases des quatre joueurs se font face.
3. **Les véhicules** : l'application **Véhicules** du PC vend un quad (niveau 3), une citadine (niveau 5) et un petit camion
   (niveau 8). Peinture, jantes, néon, moteur et pneus se changent. Le véhicule apparaît sur votre place de parking.
4. **Le magasin de vêtements**, sur l'avenue : on y va à pied ou en voiture, et on change de couleur, de haut, de bas, de coiffe,
   de lunettes et d'accessoire de dos.
5. **L'application Bonus** : une caisse par journée du jeu, des codes, un turbo qui double la vitesse d'entraînement et une statue
   dorée devant chez vous. Codes de départ : `VYRA`, `TURBO`, `STATUE`, `FILROUGE`.
6. **La rue vit** : des voitures d'habitants circulent, attendent leur tour au carrefour et laissent traverser ; elles klaxonnent si vous
   restez devant. Des passants se promènent et répondent quand on leur parle (**E**).
7. **Déménager** : le nouveau bâtiment remplace votre maison, sur le même terrain. Les autres locaux ne sont plus dans le quartier.
8. **Le ciel** : de vrais ciels photographiés (HDRI) le jour, au couchant et par temps couvert. Ils se reflètent sur les voitures et
   les vitres.
9. **Le paysage** : forêts, collines et montagnes enneigées ferment l'horizon ; la rue s'enfonce dans un tunnel de chaque côté.
10. **La lumière volumétrique** : rayons du soleil entre les arbres, halos des lampadaires. Elle se coupe dans l'application
   **Réglages** du PC si l'ordinateur manque de puissance.
11. **Le compteur électrique**, près de la porte : son écran donne les watts en direct, le levier du disjoncteur coupe le courant.

## Ce qui a été testé, et ce qui ne l'a pas été

La connexion à Epic, la recherche d'une rue, son ouverture et l'arrivée par code ont été vérifiées avec les vrais serveurs. La
liaison finale entre deux ordinateurs n'a pas pu l'être ici : le réseau de développement bloque ce type de trafic. **Il faut donc
l'essayer à deux**, chacun sur son ordinateur. Le remplacement de l'ordinateur qui tient la rue, quand il s'en va, n'a été
vérifié que du côté d'Epic, pas dans une partie.

La vitesse d'affichage n'a pas non plus été mesurée sur une vraie carte graphique.

## Bon à savoir

- Chaque ordinateur fait circuler ses propres voitures et ses propres passants : à plusieurs, vous ne voyez pas les mêmes.
- Les ciels viennent de Poly Haven, licence CC0 : `kloofendal_48d_partly_cloudy_puresky`, `belfast_sunset_puresky` et
  `overcast_soil_puresky`.

## Comment marche le jeu en ligne

Epic Online Services met les joueurs en relation, sans compte à créer. Un des ordinateurs tient la rue sans que personne n'ait à
le choisir ; s'il s'en va, un autre prend la suite. Il vérifie toujours les commandes reçues.

Les identifiants du produit Epic se trouvent dans `epic.cfg`, à côté du jeu. Ce fichier n'est pas dans le dépôt, qui est public.
`Outils/installer_epic.sh` installe le SDK avant de construire le jeu.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Service en ligne | `Scripts/Epic`, `Scripts/Core/Reseau/IOnlineService.cs`, `Scripts/Gameplay/Reseau/Online.cs` |
| Prix, niveau et vitesse des véhicules | `Scripts/Core/Vehicules/VehicleCatalog.cs` |
| Dessin des véhicules | `Outils/blender/citadine.py`, `quad.py`, `camion.py`, outils communs dans `carrosserie.py` |
| Vêtements | `Outils/blender/vetements.py`, `Scripts/Gameplay/Avatar` |
| Codes et caisse | `Scripts/Core/Bonus/BonusCatalog.cs` |
| Collines, montagnes, forêt, tunnels | `Scripts/Editor/LandscapeBuilder.cs`, `Art/Shaders/Relief.shader` |
| Lumière volumétrique | `Scripts/Rendu/VolumetricLightFeature.cs`, `Art/Shaders/Rayons.shader`, densité dans `SkyView.cs` |
| Voitures et passants | `Scripts/Gameplay/Quartier` : trajets, trottoirs et passages piétons dans `TownPlan.cs` |
| Ciels photographiés | `Outils/ciels.py`, `Art/Shaders/Ciel.shader`, dosage dans `SkyView.cs` |
| Compteur électrique | `tableau` dans `Outils/blender/composants.py`, `PowerPanelView.cs` |
