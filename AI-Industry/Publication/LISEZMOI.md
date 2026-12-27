# Publier une version dans Experiment Launcher

1. Changer `bundleVersion` (Project Settings, Player, Version). Le numéro doit toujours augmenter.
2. Mettre à jour `page.json` : c'est le texte de l'espace AI INDUSTRY du launcher.
3. Construire : menu « AI Industry », version Windows. Résultat dans `Builds/Windows`.
4. À la racine d'un clone du dépôt :

```bash
JEU=ai-industry node outils/envoyer-jeu.js AI-Industry/Builds/Windows 0.2.0 "Nouveautés de la version"
```

La suite est automatique (`.github/workflows/ai-industry.yml`) : les fichiers modifiés partent dans une release
`ai-industry-<version>`, le jeu est installé et lancé sur un Windows de test, puis `docs/ai-industry.json` est mis à
jour. Les joueurs reçoivent alors la version. Si l'essai Windows échoue, rien ne change pour eux.
