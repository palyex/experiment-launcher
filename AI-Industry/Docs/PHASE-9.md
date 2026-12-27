# Jouer avec ses amis, des clients et un style à soi (version 0.9.0)

![Un ami en visite, le panneau de la partie, un garage personnalisé et l'application Personnaliser](captures/amis.jpg)

Rien de nouveau à installer. Votre partie est conservée.

## Ce que vous pouvez vérifier

1. **Personnaliser** (application du bureau) : votre PC principal, une bande lumineuse sous le bureau, la chaise, les murs,
   le sol, la façade, la porte et une guirlande. On voit le résultat avant d'acheter, et on peut remettre l'aspect d'origine.
2. **Clients** : dès que votre IA a une version, des clients proposent des contrats, avec un travail à fournir et un délai.
   Un contrat livré paie d'un coup et augmente la confiance ; un contrat en retard la fait baisser.
3. **Le bureau du PC** : un résumé de votre activité, six fonds d'écran, l'énergie et l'heure dans la barre.
4. **Jouer avec des amis** : touche **J**, ou menu **Échap**.

## Jouer à plusieurs, pas à pas

1. Appuyez sur **J**, choisissez votre nom, puis **Ouvrir ma partie**. Un code de cinq lettres s'affiche.
2. Si Windows demande l'autorisation du pare-feu, acceptez-la pour les réseaux privés.
3. Votre ami appuie sur **J**. Sur le même réseau, votre partie apparaît toute seule : il clique dessus et tape le code.
4. S'il habite ailleurs, il tape votre adresse. Votre box doit alors laisser entrer le port **27960** en TCP
   (« redirection de port »), et l'adresse à donner est celle de votre connexion internet, pas celle affichée dans le jeu.

Epic Online Services supprimera cette dernière contrainte : le code suffira partout. Il demande un compte développeur gratuit.

À quatre joueurs au maximum :

- chacun a sa rue, son argent, son local et son IA ;
- **Rendre visite** vous emmène chez un ami. Vous regardez, vous ne touchez à rien ;
- **Offrir** envoie de l'argent, à partir du niveau 3 ;
- le tchat s'ouvre avec **J**, et l'hôte peut exclure quelqu'un ;
- la progression d'un invité est gardée chez l'hôte. Chez un nouvel hôte, on commence de zéro. La partie solo ne bouge jamais.

Les deux joueurs doivent avoir la même version du jeu. Les outils de test (**F1**) sont absents à plusieurs.

## Où se règle quoi

| Réglage | Fichier |
|---|---|
| Styles en vente, prix, niveaux | `Scripts/Core/Style/StyleCatalog.cs` |
| Apparence de chaque style | `Scripts/Editor/StyleBuilder.cs`, puis **AI Industry → Reconstruire le jeu** |
| Clients, paies, délais, confiance | `Scripts/Core/Clients/` |
| Règles de la partie à plusieurs | `Scripts/Core/Reseau/HostServer.cs` |
| Connexion, port, parties du réseau | `Scripts/Gameplay/Reseau/TcpTransport.cs`, `LanDiscovery.cs` |
| Panneau « Jouer avec des amis » | `Scripts/UI/FriendsPanelView.cs` |
| Personnage des amis | `Outils/blender/personnages.py`, avec Blender |

## Limites connues

- Les échanges ne sont pas chiffrés : n'écrivez rien de privé dans le tchat.
- Si l'hôte quitte, la partie se ferme pour tout le monde, après sauvegarde.
- N'ouvrez votre port internet que le temps de jouer.
