# Phase 1 : guide

## Ouvrir le projet dans Unity

1. Installez **Unity Hub** depuis <https://unity.com/download> et connectez-vous (la licence « Personal » est gratuite).
2. Onglet **Installs → Install Editor** : choisissez **Unity 6.3 LTS**. Version utilisée ici : `6000.3.10f1`. Une version
   `6000.3` plus récente convient ; Unity proposera de convertir le projet, acceptez.
3. Onglet **Projects → Add → Add project from disk** : choisissez le dossier **`AI-Industry`** (celui qui contient `Assets`).
4. Ouvrez-le. La première ouverture prend plusieurs minutes.
5. Dans la fenêtre **Project**, ouvrez `Assets/AIIndustry/Scenes/Jeu`, puis appuyez sur **▶** en haut.

Aucun asset ni plugin à acheter ou à télécharger : Unity récupère seul les siens (URP, Input System, Test Framework).

## Commandes

| Touche (clavier français) | Action |
|---|---|
| Z Q S D | Se déplacer |
| Maj | Courir (en avançant) |
| Espace | Sauter |
| E | Utiliser l'objet visé |
| Échap | Menu : sensibilité, commandes, quitter |
| F1 | Outil de test : gagner ou dépenser de l'argent (absent de la version finale) |

Les touches sont repérées par leur position : sur un clavier QWERTY, ce sera WASD.

## Ce que vous pouvez vérifier

1. Marchez, courez et sautez : on ne traverse ni les murs ni les meubles.
2. Interrupteur près de la porte : il allume le plafonnier.
3. Allumez l'ordinateur, puis coupez la multiprise au sol : l'écran s'éteint.
4. Essayez de rallumer l'ordinateur sans courant : un message explique pourquoi c'est impossible.
5. Allumez la lampe de bureau, coupez puis remettez la multiprise : la lampe revient, l'ordinateur non.
6. F1 : gagnez 100 €, puis dépensez jusqu'au refus. Le solde ne devient jamais négatif.
7. Échap : changez la sensibilité et reprenez. Le réglage est conservé au prochain lancement.

## Ce qu'il y a dans la scène `Jeu`

Tout est déjà relié. Voici de quoi vous repérer :

| GameObject | Composants | Références dans l'Inspector |
|---|---|---|
| `Espace_Chambre` (prefab) | `PlayerSpaceView` | Display Name, Spawn Point → `Point_Depart` |
| `Demarrage` | `GameBootstrap` | Config → `ReglagesPartie`, Player Prefab → `Joueur`, Space → `Espace_Chambre` |
| `Interface` | `UIDocument`, `GameUI` | Panel Settings → `ReglagesInterface`, Source Asset → `Interface`, Bootstrap → `Demarrage` |
| `Rendu_Image` | `Volume` | Profile → `Rendu_Image` |
| `Joueur` (prefab, créé au lancement) | `CharacterController`, `PlayerRig`, `PlayerInputReader`, `PlayerMotor`, `PlayerLook`, `PlayerInteractor`, `InteractionHighlighter` | Réglages → `ReglagesJoueur`, Actions → `Commandes`, Head et View Point → `Tete` |

## Modifier sans coder

- **Argent de départ** : `Settings/Jeu/ReglagesPartie`
- **Vitesses, saut, portée** : `Settings/Jeu/ReglagesJoueur`
- **Touches** : `Settings/Jeu/Commandes` (double-clic)
- **Couleurs et tailles de l'interface** : `UI/Interface.uss`

### Ajouter une lampe

1. Placez votre objet 3D **dans** `Espace_Chambre` et ajoutez-lui un **Box Collider**.
2. Ajoutez `DeviceView`. Remplissez **Display Name** (« Lampe rouge ») et **Device Id** (`lampe-rouge`, unique).
   Pour la brancher sur la multiprise, glissez l'objet `Multiprise` dans **Power Source**.
3. Ajoutez une lumière en enfant (clic droit → Light → Point Light).
4. Ajoutez `LightDeviceVisual` : glissez votre objet dans **Device** et la lumière dans **Lights**.

> Le menu **AI Industry → Reconstruire la chambre** recrée la scène et les prefabs à partir du code.
> Il demande confirmation, car vos modifications manuelles dans la chambre seraient perdues. Vous n'en avez pas besoin pour jouer.

## Tous les scripts

Emplacement : `Assets/AIIndustry/Scripts/`

| Fichier | Rôle |
|---|---|
| **Core/** | **Règles, sans Unity** |
| `Commun/PlayerId.cs` | Identifiant d'un joueur |
| `Commun/CommandResult.cs` | Demande acceptée, ou refusée avec sa raison |
| `Economie/Money.cs` | Montant en centimes entiers et affichage « 1 250 € » |
| `Economie/Transaction.cs` | Un mouvement d'argent et son origine |
| `Economie/Wallet.cs` | Solde et historique, jamais négatif |
| `Espaces/DeviceDefinition.cs` | Description et état d'un appareil |
| `Espaces/PlayerSpace.cs` | Appareils d'un joueur, qui alimente quoi |
| `Joueurs/PlayerProfile.cs` | Toutes les données d'un joueur |
| `Session/IGameCommand.cs` | Modèle d'une demande |
| `Session/GameEvents.cs` | Annonces : argent changé, appareil changé |
| `Session/GameSession.cs` | La partie : seule source de vérité |
| `Session/IGameGateway.cs`, `LocalGameGateway.cs` | Porte d'entrée vers la partie, version solo |
| `Commandes/ToggleDeviceCommand.cs` | Allumer ou éteindre |
| `Commandes/DebugAdjustMoneyCommand.cs` | Argent de test (F1) |
| **Gameplay/** | **Monde 3D** |
| `Configuration/GameConfig.cs`, `PlayerConfig.cs` | Réglages modifiables dans l'Inspector |
| `Configuration/LocalPreferences.cs` | Sensibilité de la souris, propre à votre PC |
| `Session/GameBootstrap.cs` | Démarre et assemble la partie |
| `Joueur/PlayerRig.cs` | Active commandes et caméra du joueur local seulement |
| `Joueur/PlayerInputReader.cs` | Lit le clavier et la souris |
| `Joueur/PlayerMotor.cs`, `PlayerLook.cs` | Déplacement et regard |
| `Interaction/Interactable.cs` | Base de tout objet utilisable |
| `Interaction/PlayerInteractor.cs` | Trouve l'objet visé |
| `Interaction/InteractionHighlighter.cs` | Éclaircit l'objet visé |
| `Interaction/InfoInteractable.cs` | Objet qui affiche un message (la porte) |
| `Interaction/NotificationChannel.cs` | Transmet les messages à l'interface |
| `Espaces/PlayerSpaceView.cs` | Relie la chambre 3D aux données du joueur |
| `Espaces/DeviceView.cs` | Appareil 3D utilisable |
| `Espaces/DeviceVisual.cs` et `Light…`, `Material…`, `RockerDeviceVisual.cs` | Effets visibles : lumière, voyant, bouton |
| **UI/** | **Interface** |
| `GameUI.cs` | Crée les vues, gère les menus ouverts |
| `HudView.cs` | Argent, viseur, invite « E » |
| `NotificationView.cs`, `RejectionTexts.cs` | Messages et textes de refus |
| `PauseMenuView.cs`, `DebugPanelView.cs` | Menu Échap et outil F1 |
| **Editor/** | **Outils, absents du jeu** |
| `ProjectBuilder.cs` | Menu « AI Industry » |
| `BedroomBuilder.cs`, `MeshFactory.cs`, `ArtLibrary.cs`, `Wiring.cs` | Fabriquent la chambre |

## Tests automatiques

Dans Unity : **Window → General → Test Runner**, onglet **EditMode** puis **PlayMode**, bouton **Run All**.

- 25 tests des règles : argent, courant, séparation des joueurs, refus.
- 18 tests dans la vraie scène, clavier et souris simulés.

## Créer un .exe

**AI Industry → Créer le jeu pour Windows**. Le résultat est dans `Builds/Windows`. Pour le partager, envoyez tout le
dossier, pas seulement le `.exe`. Unity doit avoir le module **Windows Build Support (Mono)**, présent d'office sous Windows.

## Ressources

Modèles 3D et textures créés pour ce projet (`Outils/generer_textures.py` pour les textures).
Seule ressource externe : la police Manrope, sous licence libre OFL (`UI/Polices/LICENCE_Manrope.txt`).
