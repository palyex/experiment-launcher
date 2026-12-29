# Phase 22 : une vraie boutique, des charms et le PC Palyex

## Ce qui est nouveau

- **Vis & Puces refaite** : rayons rangés par famille, étagères de modèles, vitrine qui présente les kits. On survole un article, il tourne en 3D ; on clique, on le fait tourner à la main et on zoome. Un PC en chantier : la boutique montre ce qu'il lui manque. Dans un rayon, ce qui va avec le PC passe devant. La caisse reste en bas de l'écran.
- **Charms** : quinze porte-clés à accrocher en haut d'un PC. Ils se balancent, n'ont aucun effet sur la puissance, et restent au joueur quand il vend son PC. Le flocon se trouve à la montagne, la tortue et l'ananas aux îles.
- **PC Palyex** : 30 exemplaires numérotés dans le monde, les 3 premiers gratuits, puis 20 000 000 €. Son charm reste accroché à lui.

## Où c'est

- Boutique : `UI/Bureau/Shop*.cs`, styles à la fin de `UI/Styles/Bureau.uss`
- Studio 3D : `Gameplay/**/ShopStudio.cs`, construit par `Editor/HardwareBuilder.cs`
- Charms : `Core/**/CharmCatalog.cs`, `Gameplay/Materiel/CharmHook.cs`, modèles `Outils/blender/charms.py`
- Séries limitées : `Core/Editions/`, modèles du PC Palyex `Outils/blender/palyex.py`
- Compteur mondial : la dernière ligne de `Docs/compteur-mondial.sql`

L'écriture au pinceau est la police Kaushan Script (licence OFL, `Outils/blender/polices/`), transformée en relief dans le modèle.

## Ce qui n'est pas vérifiable ici

La fluidité sur une vraie carte graphique et une vraie partie entre deux ordinateurs éloignés.
