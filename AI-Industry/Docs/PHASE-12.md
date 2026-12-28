# Animalerie et garde-robe (version 0.12.0)

![L'animalerie et les nouvelles tenues](captures/animalerie-12.jpg)

Rien à installer. Votre partie est conservée.

## Ce que vous pouvez vérifier

1. **L'animalerie Patte Douce**, sur l'avenue, à gauche du magasin de vêtements quand on lui fait face. On y va à pied ou en véhicule.
2. **28 animaux à adopter** : montez au podium et appuyez sur **E**. Du poussin (90 €) au bébé dragon (150 000 €, niveau 14).
   Un animal adopté est à vous pour toujours ; on change de compagnon quand on veut, gratuitement.
3. **Votre animal vous suit**, chacun à sa façon : il marche, sautille, se dandine ou vole. En ligne, les autres le voient.
4. **La garde-robe** passe de 6 à 9 rayons : cheveux (7 coiffures, 8 couleurs), visage (sourire, joues roses, taches de rousseur,
   moustache, barbe, étoile), chaussures (bottes, patins, palmes, chaussons lapin…), et de nouveaux hauts, bas, chapeaux,
   lunettes et accessoires de dos.
5. **Les passants** portent aussi ces tenues.

## Bon à savoir

- Un chapeau qui couvre la tête cache le dessus de la coiffure ; le reste des cheveux dépasse.
- Le gilet de chantier et la blouse de laboratoire gardent leur couleur.
- Les animaux ne rapportent rien et ne demandent aucun soin : ils tiennent compagnie.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Animaux : prix, niveau, démarche, taille | `Scripts/Core/Animaux/PetCatalog.cs` |
| Tenues : prix, niveau | `Scripts/Core/Avatar/AvatarCatalog.cs` |
| Dessin des animaux et du magasin | `Outils/blender/animaux.py`, `animalerie.py`, `Scripts/Editor/PetBuilder.cs` |
| Dessin des tenues | `Outils/blender/garderobe.py`, `vetements.py`, `Scripts/Editor/AvatarBuilder.cs` |
