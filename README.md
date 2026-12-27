# VYRA

VYRA (anciennement Experiment Launcher) est le launcher Windows des jeux EXPERIMENT 09 et AI INDUSTRY. Au démarrage, on choisit son jeu ; chacun a son espace, son dossier et ses mises à jour, avec un seul compte.

- `app/` : le launcher (Electron)
- `AI-Industry/` : le projet Unity d'AI INDUSTRY, publié avec `outils/envoyer-jeu.js` (voir `AI-Industry/Publication/LISEZMOI.md`)
- `docs/` : le site de téléchargement (GitHub Pages)
- `supabase/schema.sql` : comptes, contenu et versions, avec leurs règles d'accès
- `tests/` : tests du moteur et essai complet du launcher

```bash
cd app && npm ci && npm test && npm run dist
```
