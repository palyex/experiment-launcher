# AI INDUSTRY : architecture et feuille de route

## 1. Analyse du projet

Le jeu repose sur une boucle : **acheter → assembler → alimenter et refroidir → entraîner → vendre → s'agrandir**.
Chaque maillon doit limiter le suivant, sinon il ne sert à rien : un GPU plus puissant demande plus de watts,
donc une meilleure installation électrique, donc plus de chaleur, donc du refroidissement.

Ce que je retiens du jeu de référence, d'après des guides publics (je n'y ai pas joué) : l'assemblage à la main avec
les câbles, les modèles par générations, la demande plafonnée par modèle (accumuler des GPU ne suffit pas, il faut
sortir une nouvelle IA), les limites de disjoncteur et la température de la pièce. Nos noms, objets, chiffres,
images et textes sont les nôtres.

Les trois risques principaux :

| Risque | Réponse |
|---|---|
| Ajouter le multijoueur à la fin et devoir tout réécrire | Toute action passe déjà par une commande validée par une autorité (voir 2) |
| Une économie déséquilibrée | Valeurs dans des fichiers de réglage, et parties simulées automatiquement avant de vous livrer la Phase 4 |
| Un projet trop vaste | Des phases jouables, chacune vérifiée par vous |

## 2. Architecture technique

Le principe central : **le joueur demande, la partie décide, l'écran affiche.**

```
 Touche E
    │
 DeviceView ──(commande)──► IGameGateway ──► GameSession ──► PlayerProfile
 (objet 3D)                 (passerelle)     (les règles)    (argent, appareils)
    ▲                                             │
    └──────────────(événement : état changé)──────┘──────► Interface
```

- `GameSession` contient toutes les règles, en C# pur, sans Unity. On peut donc la tester en quelques millisecondes.
- `IGameGateway` est la seule porte d'entrée. En solo, `LocalGameGateway` exécute la commande sur place.
  À plusieurs, `SharedGateway` l'envoie à l'hôte ; en visite, `SpectatorGateway` ne laisse rien passer. Les objets 3D et
  l'interface ne voient pas la différence.
- Un objet 3D ne modifie jamais l'argent ni son propre état : il affiche ce que la partie lui annonce.

Le code est découpé en modules (« assembly definitions »). Une dépendance interdite empêche la compilation :

| Module | Rôle | Peut utiliser |
|---|---|---|
| `AIIndustry.Core` | Règles et données | Rien, pas même Unity |
| `AIIndustry.Gameplay` | Joueur, objets 3D, démarrage | Core |
| `AIIndustry.UI` | Interface | Core, Gameplay |
| `AIIndustry.Editor` | Menu « AI Industry » dans Unity | Tous |
| `AIIndustry.Tests.*` | Tests automatiques | Tous |

## 3. Systèmes et dépendances

| Système | Phase | Dépend de |
|---|---|---|
| Joueur, interactions, argent, interface | **1, fait** | – |
| Extérieur : parking, route, terrains | **2, fait** | Interactions |
| Sons | **2, fait** | Événements de la partie |
| Catalogue (fiches produit) | **2, fait** | – |
| Boutique, livraisons | **2, fait** | Argent, catalogue |
| Inventaire, transport | **2, fait** | Interactions, catalogue |
| Assemblage, compatibilité | **2, fait** | Inventaire, catalogue |
| Sauvegarde | **2, fait** | Toutes les données |
| Puissance de calcul | **3, fait** | Assemblage |
| Ordinateur utilisable et ses applications | **3, fait** | Toutes les données |
| Modèles, entraînement, publication | **3, fait** | Puissance de calcul |
| Niveau, matériel verrouillé | **3, fait** | Modèles, catalogue |
| Électricité, factures | **4, fait** | Assemblage, argent |
| Température, refroidissement | **4, fait** | Électricité, assemblage |
| Placement libre, câbles, cartons | **0.5.0, fait** | Assemblage, espaces |
| Une seule IA en 20 versions, revenu par seconde | **0.5.0, fait** | Puissance de calcul |
| Plusieurs PC, bâtiments, électricien | **0.6.0, fait** | Placement libre, argent, niveau |
| Clients, contrats | **0.9.0, fait** | Modèles, argent |
| Personnalisation | **0.9.0, fait** | Espaces, argent, niveau |
| Parties à plusieurs (réseau local, adresse directe) | **0.9.0, fait** | Tous |
| Menu d'accueil, montage animé, une seule partie en solo et à plusieurs | **0.10.0, fait** | Tous |
| Parties en ligne ouvertes à tous (Epic), bases face à face | **0.11.0, fait** ; liaison entre deux PC à essayer | Parties à plusieurs |
| Véhicules, avatar, magasin, bonus | **0.11.0, fait** | Argent, niveau |
| Animaux, garde-robe élargie | **0.12.0, fait** | Argent, avatar |
| Locaux à étage, serveurs, chariot élévateur | **0.13.0, fait** | Locaux, montage, IA |
| Régions, commandes de PC, coffres, carte | **0.14.0, fait** | Locaux, véhicules, clients |
| Paysage, ciels HDRI, lumière volumétrique, circulation et passants | **0.11.0, fait** | Aucune |

## 4. Feuille de route

Les phases du début ont été remplacées par des versions jouables, publiées dans le launcher dès qu'elles sont prêtes.

| Version | Contenu | État |
|---|---|---|
| **0.1 à 0.5** | Se déplacer, commander, monter un PC par terre, l'énergie et la chaleur, une seule IA à améliorer | Publiées |
| **0.6** | Quatre locaux et le déménagement, plusieurs PC, électricien, câbles souples qu'on branche soi-même, PC et ventilateur déplaçables | Publiée |
| **0.7** | Beaucoup de nouveaux composants, boîtiers et PC bien plus réalistes, chambre plus détaillée | Publiée |
| **0.8** | Extérieur refait, météo, jour et nuit | Publiée |
| **0.9** | Personnaliser son PC, son local et sa façade ; clients et contrats ; bureau amélioré ; jouer à quatre | Publiée |
| **0.10** | Menu d'accueil, montage plus vivant | Publiée |
| **0.11** | Jeu en ligne par Epic, rue commune, véhicules, magasin de vêtements, bonus, circulation, ciels HDRI, montagnes, lumière volumétrique | Publiée |
| **0.12** | Animalerie de 28 animaux, garde-robe de neuf rayons | Publiée |
| **0.13** | Entrepôt et centre de données à étage, plus longs à débloquer ; serveurs montés pièce par pièce, chariot élévateur | Publiée |
| **0.14** | La montagne : changer de région en gardant argent, véhicules, avatar et animaux ; quatre logements, village, PC à livrer, applications Carte et Région | Publiée |
| **0.14** | Carte plus grande et application Carte ; application Région pour repartir à la montagne enneigée (les PC s'y refroidissent seuls) ; PC à construire et à livrer aux clients, nouveaux véhicules et composants | À venir |
| **Ensuite** | Composants encore plus détaillés, routeur et multiprises | À venir |

Le transport Epic est un `ITransport` comme les autres : le reste du multijoueur n'en sait rien.

### L'extérieur

Une route est-ouest sépare deux rangées de trois terrains. Quatre portent un local à acheter, deux sont libres. Chaque
terrain a sa façade, son parking et sa zone de livraison. Le bâtiment, le parking et les colis appartiennent à l'espace du
local (`Espace_Chambre`, `Espace_Garage`, `Espace_Entrepot`, `Espace_CentreDeDonnees`), la route et le reste au décor commun
(`Quartier`). Un espace est soit habité, avec tout son intérieur, soit fermé : on n'en voit alors que l'extérieur.

La camionnette et les sons ne décident de rien : ils illustrent ce que la partie annonce. Sans eux, les colis arriveraient
exactement au même moment.

L'heure et la météo appartiennent à la partie (`GameWorld`), pas à un joueur. La suite des temps vient d'une graine
enregistrée : en multijoueur, tout le monde obtient donc le même temps. `SkyView` les transforme en soleil, ciel, brume, pluie et
lampadaires. Elles n'ont aucun effet sur vos PC.

## 5. Le multijoueur

L'hôte fait autorité. Il vérifie chaque demande, l'exécute, puis l'écrit dans un **journal** : le temps qui passe (vingt pas
par seconde), les demandes acceptées, les arrivées et les départs. Chaque ordinateur rejoue ce journal dans sa propre
`GameSession` et obtient exactement la même partie. L'écran n'a donc pas à savoir s'il est chez l'hôte ou chez un invité.

```
 Invité ──(demande)──► HostServer ──► GameSession de l'hôte
    ▲                      │ acceptée
    └─────(journal)────────┴──► GameSession de chaque invité ──► objets 3D et interface
```

| Difficulté | Solution |
|---|---|
| **Triche** : un client modifié annonce « j'ai 1 million » | Il ne peut envoyer que des demandes, relues une par une (`CommandCodec`). Les commandes de test n'y figurent pas, et le nombre de demandes par seconde est limité |
| **L'hôte lui-même peut tricher** | Acceptable entre amis. L'éviter demanderait un serveur dédié, donc payant |
| **Deux ordinateurs qui calculent différemment** | Calculs exacts partout (`ExactMath` remplace les fonctions qui varient d'un processeur à l'autre), et une empreinte comparée toutes les cinq secondes : en cas d'écart, l'invité est prévenu et peut revenir |
| **Arrivée en cours de partie** | L'arrivant reçoit tout le journal et le rejoue |
| **Des centaines de composants** | Rien à synchroniser pièce par pièce : seules les demandes voyagent |
| **Déplacements** | Envoyés quinze fois par seconde, hors du journal, puis lissés |
| **À qui appartient la sauvegarde ?** | À chaque joueur. Il arrive avec sa partie solo et l'enregistre chez lui. L'hôte la relit et l'essaie à part avant d'ouvrir la porte. Il ne peut pas prouver qu'elle n'a pas été modifiée, mais elle n'avantage que son propriétaire dans son propre local ; seuls les dons d'argent en sortent |
| **L'hôte quitte** | La partie se ferme après sauvegarde |

Chaque joueur a **sa rue**. Rendre visite à un ami recharge la même scène, reliée à son profil au lieu du nôtre.

Le transport est remplaçable (`ITransport`) : `TcpTransport` pour le réseau local et l'adresse directe, une version en mémoire
pour les tests, et plus tard Epic.

## 6. Prototype de départ (Phase 1)

Inclus : la chambre meublée, la marche, la course, le saut, le regard, la visée et l'utilisation d'objets, trois lampes,
une multiprise qui coupe réellement ce qui y est branché, un ordinateur qui s'allume, 500 € de départ, les messages,
le menu pause avec la sensibilité de la souris.

Absent à ce stade : boutique, inventaire, watts, température, IA, sauvegarde, sons, niveau de progression.
