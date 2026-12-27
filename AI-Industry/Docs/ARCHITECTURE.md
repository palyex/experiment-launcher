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
  En Phase 6, une version réseau l'enverra à l'hôte. Les objets 3D et l'interface n'auront pas à changer.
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
| Plusieurs PC, bâtiments, électricien | 0.6.0 | Placement libre, argent, niveau |
| Clients, contrats | ensuite | Modèles, argent |
| Parties en ligne | 6 | Tous |

## 4. Feuille de route

| Phase | Elle est terminée quand... |
|---|---|
| **1. Base** | On se déplace dans la chambre, on utilise les objets, l'argent s'affiche et se met à jour |
| **2. Informatique** | On achète des pièces, on les déballe et on monte un PC qui démarre, ou qui explique pourquoi il refuse. On sort dans la rue, où les colis arrivent |
| **3. Ordinateur et IA** | On s'assoit au PC, on entraîne une IA, on la publie et elle finance la suite : première boucle complète |
| **4. Simulation** | Trop de machines font disjoncter ; un PC mal refroidi ralentit puis s'arrête ; des clients passent commande |
| **5. Agrandissement** | On emménage dans le garage, puis dans les cinq locaux suivants, avec ses affaires |
| **6. Multijoueur** | Des amis rejoignent avec un code et visitent les installations des autres |
| **7. Finitions** | Musique, sons restants, animations, effets, optimisation, tests complets |

La Phase 5 est la plus lourde en décors, la Phase 6 la plus risquée techniquement.

**Deux changements que je vous propose par rapport à votre plan :**

1. **Sauvegarde dès la fin de la Phase 2**, et non en Phase 6. Sinon vous reperdrez vos ordinateurs à chaque test.
2. **Un essai réseau court à la fin de la Phase 2** : deux joueurs dans la même chambre, une lampe et un objet porté.
   Il révélerait tôt un problème qui coûterait cher en Phase 6.

### L'extérieur

Une route est-ouest sépare deux rangées de trois terrains. Le vôtre est au milieu de la rangée nord ; les cinq autres
attendent les futurs joueurs. Chaque terrain a sa façade, son parking et sa zone de livraison. La maison, le parking et
les colis appartiennent à l'espace du joueur (`Espace_Chambre`), la route et le reste au décor commun (`Quartier`) :
c'est ce qui permettra d'installer un joueur par terrain en Phase 6.

La camionnette et les sons ne décident de rien : ils illustrent ce que la partie annonce. Sans eux, les colis arriveraient
exactement au même moment.

## 5. Difficultés du multijoueur

| Difficulté | Solution prévue |
|---|---|
| **Triche** : un client modifié annonce « j'ai 1 million » | Il ne peut envoyer que des demandes. L'hôte vérifie l'argent, la propriété et la distance |
| **L'hôte lui-même peut tricher**, car la partie tourne chez lui | Acceptable entre amis. L'éviter demanderait un serveur dédié, donc payant |
| **Pas de connexion directe** entre box Internet | Unity Relay sert d'intermédiaire ; Lobby fournit le code d'invitation |
| **Deux joueurs prennent le même objet** | L'hôte traite les demandes dans l'ordre : le premier l'obtient, l'autre est prévenu |
| **Délai** entre l'action et le résultat | Déplacements immédiats chez soi, puis lissés chez les autres. Le reste attend l'accord de l'hôte |
| **Des centaines de composants** | Synchroniser des données compactes par ordinateur, pas chaque vis ; n'envoyer que les espaces proches |
| **Arrivée en cours de partie** | L'hôte envoie l'état complet, puis les changements |
| **L'hôte quitte** | La partie se ferme après sauvegarde. Transférer l'hôte est complexe et n'est pas prévu |
| **À qui appartient la sauvegarde ?** | Chez l'hôte, un fichier par joueur. **Question à trancher ensemble avant la Phase 6** : votre progression doit-elle vous suivre d'un hôte à l'autre ? |

Outils prévus : Netcode for GameObjects, Unity Transport, Lobby et Relay. Rien n'est installé pour l'instant.
Lobby et Relay demanderont un compte Unity ; je vérifierai les limites de leur offre gratuite avant de vous le demander.

## 6. Prototype de départ (Phase 1)

Inclus : la chambre meublée, la marche, la course, le saut, le regard, la visée et l'utilisation d'objets, trois lampes,
une multiprise qui coupe réellement ce qui y est branché, un ordinateur qui s'allume, 500 € de départ, les messages,
le menu pause avec la sensibilité de la souris.

Absent à ce stade : boutique, inventaire, watts, température, IA, sauvegarde, sons, niveau de progression.
