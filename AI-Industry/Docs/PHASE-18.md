# Phase 18 : logements habités, observatoire à trois étages, atelier et vitrines

## Ce qui est nouveau

- **Vitrines du menuisier** : application « Menuisier » de l'ordinateur. On choisit un mur, le bois, la lumière et le fond, et la vitrine s'essaie en direct sur le vrai mur. Émile arrive en camionnette et la monte sous nos yeux. Ensuite on ouvre la porte vitrée, on y pose un PC, on referme. Le PC reste branché et utilisable. Une vitrine posée se change gratuitement ; elle reste dans le logement quand on déménage. Tous les logements en ont, en ville comme à la montagne.
- **Chambre à l'étage** : quand un logement a un étage, on y dort et l'ordinateur principal y est. En bas, une entrée avec cuisine.
- **Logements meublés** : lits, bibliothèques, télévision, cuisine, lampadaires, plantes, tableaux.
- **Observatoire à trois niveaux** : serveurs en bas, atelier et PC au premier, chambre sous la coupole au second. Un ascenseur les relie.
- **Atelier et équipe** : application « Équipe ». Quatre monteurs et trois livreurs à recruter. On leur confie une commande : le PC se monte pièce par pièce sur l'établi, puis un livreur le prend et descend par l'ascenseur. Chacun touche une part de la vente ; une équipe qui attend ne coûte rien.
- **Multiprises** : rayon « Multiprises » de la boutique, en 4, 6 ou 8 prises. On la pose au sol, à portée d'une prise murale libre : son câble s'y branche, son voyant s'allume. L'aperçu est vert si elle aura du courant, rouge sinon. On branche ensuite un PC sur chacune de ses prises, et le local peut recevoir autant de PC de plus. Elle ne se branche pas sur une autre multiprise, et on ne la reprend qu'une fois vide. Au déménagement, elle retourne dans le rangement.

## Où c'est

- Règles : `Core/Vitrines`, `Core/Equipe`, `Core/Espaces/SpaceLayout.cs` (niveaux, ascenseur, vitrines)
- Commandes réseau : `Core/Commandes/ShowcaseCommands.cs`, `StaffCommands.cs`
- Scène : `Gameplay/Vitrines`, `Gameplay/Equipe`, `Gameplay/Espaces/ElevatorView.cs`, `Gameplay/Exterieur/CarpenterVan.cs`
- Interface : `UI/Bureau/CarpenterApp.cs`, `UI/Bureau/StaffApp.cs`
- Constructeurs : `Editor/ShowcaseBuilder.cs` (cherche seul les murs libres), `WorkshopBuilder.cs`, `ElevatorBuilder.cs`, `UpperFloorBuilder.cs`
- Modèles : `Outils/blender/logement.py`, `vitrine.py`

## Réglages

- Prix et durées : `ShowcaseCatalog` et `StaffCatalog`
- Nombre de vitrines par niveau : `InteriorBuilder.ShowcaseCounts`

## Ce qui n'est pas vérifiable ici

La fluidité sur une vraie carte graphique avec plusieurs vitrines pleines.
