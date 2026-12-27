# Un menu d'accueil et un montage plus vivant (version 0.10.0)

![Le menu d'accueil, le montage, le bureau du PC et un ami](captures/accueil.jpg)

Rien de nouveau à installer. Votre partie est conservée.

## Ce que vous pouvez vérifier

1. **Le menu d'accueil** s'ouvre devant votre maison, à l'heure et par le temps qu'il fait dans votre partie. Le temps du jeu
   y est arrêté.
   - **Continuer en solo** fonctionne sans internet.
   - **Jouer à plusieurs** demande une connexion et reprend la même partie.
   - Pendant le jeu, **Échap** puis **Menu principal** enregistre et vous y ramène.
2. **Le montage** : chaque pièce a son geste. La carte mère se présente de biais, la mémoire s'enclenche d'un côté puis de
   l'autre, la carte graphique s'enfonce en deux temps. Chaque pièce a son propre son, quelques éclats et une note plus haute
   que la précédente. Un bouquet final salue le PC terminé.
3. **L'avancement**, en haut de l'écran, devant un PC en chantier : ce qui est monté, la pièce suivante et la puissance gagnée.
4. **Le bureau du PC** : des icônes une fois et demie plus grandes, rangées en trois groupes.
5. **Les personnages** des autres joueurs : ronds, d'une seule couleur, avec deux yeux en points.

## Une seule partie, seul ou à plusieurs

Chacun entre chez son ami avec sa propre partie : son argent, son local, ses PC et son IA. Tout ce qu'il gagne reste à lui et
s'enregistre sur son ordinateur. L'hôte ne garde rien.

L'ordinateur de l'hôte contrôle cette partie avant d'ouvrir la porte : texte bien formé, valeurs possibles, puis un essai à part.
Il ne peut pas prouver qu'elle n'a pas été modifiée. Entre amis, l'effet reste limité au local de son propriétaire et à l'argent
qu'il offre.

Les progressions que la 0.9.0 gardait chez l'hôte (dossier `amis`) ne sont plus lues.

## Préparer les parties par internet

Aujourd'hui, on se rejoint sur le même réseau, ou par l'adresse de l'hôte. Pour que le code suffise partout, il faut un compte
développeur Epic, gratuit :

1. Ouvrez https://dev.epicgames.com/portal et connectez-vous avec un compte Epic.
2. Créez une organisation, puis un produit nommé « AI Industry ».
3. Dans **Product Settings**, onglet **Clients**, créez une politique de type « Peer2Peer », puis un client qui l'utilise.
4. Notez les identifiants de l'onglet **SDK Download & Credentials** : Product ID, Sandbox ID, Deployment ID, Client ID et
   Client Secret.

N'écrivez jamais le Client Secret dans ce dépôt : il est public.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Menu d'accueil | `Scripts/UI/TitleView.cs`, `Scripts/Gameplay/Session/TitleCamera.cs` |
| Geste et son de chaque pièce | `Scripts/Gameplay/Materiel/PartGesture.cs` |
| Éclats et lueur | `Scripts/Gameplay/Materiel/AssemblySparkle.cs`, `Scripts/Editor/HardwareBuilder.cs` |
| Avancement du montage | `Scripts/UI/AssemblyStripView.cs` |
| Groupes d'applications | `Scripts/UI/Bureau/DesktopView.cs` |
| Sons du montage | `Outils/monter_sons.py`, sources dans `Audio/SOURCES.md` |
| Personnages | `Outils/blender/personnages.py` |
| Contrôle d'une partie reçue | `Scripts/Core/Reseau/SafeJson.cs`, `SharedGame.CanRead` |
