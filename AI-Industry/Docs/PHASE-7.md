# De nouvelles pièces et une chambre qui vit (version 0.7.0)

![Quatre des nouveaux boîtiers](captures/boitiers.jpg)

Rien de nouveau à installer. Votre partie est conservée.

## Ce que vous pouvez vérifier

1. **La boutique** : 51 nouveaux articles, 129 en tout. Les filtres « Débloqués » et « Pour mon PC » trient chaque rayon.
2. **Les boîtiers** : neuf nouveaux, chacun avec sa façade : verre sur deux faces, bois, châssis ouvert, miroir infini,
   facettes, baie de serveur, laque et or. Les anciens ont reçu une grille sur le dessus et des vitres bordées.
3. **Le refroidissement liquide** : les modèles Banquise se montent comme un refroidisseur. La pompe se pose sur le
   processeur, le radiateur se place sous le toit.
4. **Les kits** : Neige, Nova, Baie et Couronne s'ajoutent aux quatre premiers.
5. **La chambre** : lit à vraie couette, livres, casque, guitare, panneau à outils, plantes, bureau garni.

![La chambre](captures/chambre-07.jpg)

**F1** donne de l'argent et des niveaux pour essayer tout de suite.

## Ce que chaque local débloque

| Local | Exemples |
|---|---|
| Garage | Kolm Prisme et Nova, Oréa 40 Nova, Oréa Pro 24 et 48 |
| Entrepôt | Kolm Baie 8, Banquise Pro, Volta 2000, Oréa Pro 96 et 128 |
| Centre de données | Kolm Couronne, Nivor Pro 96, Lumen Pro 256 Or, Oréa Pro 192 |

Les prix et les puissances sont dans `ProductCatalog.cs`. Ils sont à régler en jouant.

## Fabriquer les modèles

Tout est fait pour ce jeu, avec Blender : `Outils/blender/composants.py` pour les pièces et leurs photos,
`Outils/blender/mobilier.py` pour les objets de décor. Les marques sont inventées.

- **Ajouter une pièce** : une ligne dans `COMPOSANTS`, puis `python composants.py modeles <id>` et `photos <id>`, une ligne
  dans `ProductCatalog.cs`, puis le menu **AI Industry → Reconstruire la chambre**.
- **Ajouter un objet de décor** : une fonction et une ligne dans `OBJETS`, puis `python mobilier.py modeles <id>` et un
  appel à `Place("deco-…", …)` dans `BedroomBuilder.cs`.

## Pas encore là

L'extérieur refait, la météo, la personnalisation et le multijoueur : voir la
[feuille de route](ARCHITECTURE.md#4-feuille-de-route).
