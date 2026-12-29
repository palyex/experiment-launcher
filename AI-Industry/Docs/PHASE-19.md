# Phase 19 : PC exclusif, chocs, entraide et thèmes sombres

## Ce qui est nouveau

- **PC jojolebg35120** : rayon « Série limitée » de la boutique. Une tour géante toute rouge, livrée montée. 50 exemplaires numérotés dans le monde, tous joueurs confondus ; les 5 premiers sont gratuits, les suivants coûtent 10 000 000 €. Un exemplaire par joueur. Il est scellé : il ne se démonte pas et ne se revend pas. Sans internet, le jeu l'annonce et le PC ne se réserve pas.
- **Chocs** : clôtures, barrières, panneaux et lampadaires cassent et s'envolent au-delà d'une certaine vitesse. Les voitures percutées sont projetées, la tôle se froisse.
- **Conduite** : direction plus franche, rayon de braquage plus court.
- **À plusieurs** : conduire le véhicule d'un autre joueur s'il l'autorise, ou monter comme passager.
- **Application Accès** : pour chaque joueur, on choisit ce qu'il peut faire chez nous (construire, livrer, acheter, conduire). Tout est refusé au départ. La partie vérifie chaque demande.
- **Thèmes** : Nuit (au départ), Graphite, Rubis et Clair, dans « Personnaliser ».
- **Boutique** : tri, comparaison avec son PC, pièces à débloquer bientôt, quantités.
- **Visage de l'IA** : forme, regard, couleur, aura et caractère.
- **Serveurs** : ils étaient transparents. Leurs modèles et leurs matières sont refaits, avec un écran de contrôle animé.
- **Panneau admin** : débloqué par un code dans « Bonus », deux fois au plus dans le monde. Le code n'est écrit nulle part, seule son empreinte est comparée.

## Où c'est

- Règles : `Core/Editions`, `Core/Session/HelperGateway.cs`, `PlayerAccess.cs`
- Commandes réseau : `Core/Commandes/AccessCommands.cs`, `EditionCommands.cs`
- Scène : `Gameplay/Exterieur/Breakable.cs`, `Gameplay/Vehicules/DentedBody.cs`, `Gameplay/Reseau/WorldCounter.cs`
- Interface : `UI/Styles/Themes.uss`, applications Accès, Atelier IA et boutique
- Modèles : `Outils/blender/composants.py`, `serveur.py`

## Compteur mondial

Le nombre d'exemplaires pris est tenu par la base de données (`Docs/compteur-mondial.sql`). Le jeu ne peut que lire le stock et demander un numéro : il n'accède à aucune table. Pour remettre un compteur à zéro, supprimer les lignes de l'article dans `ai_industry_claims`.

## Ce qui n'est pas vérifiable ici

Une vraie partie entre deux ordinateurs éloignés, la fluidité sur une vraie carte graphique, et l'écoute des sons.
