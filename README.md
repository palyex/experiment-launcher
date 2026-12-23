# Experiment Launcher

Launcher Windows du jeu EXPERIMENT 09 : installation, mises à jour, comptes et espace admin.

- `app/` : le launcher (Electron)
- `docs/` : le site de téléchargement (GitHub Pages)
- `supabase/schema.sql` : comptes, contenu et versions, avec leurs règles d'accès
- `tests/` : tests du moteur et essai complet du launcher

```bash
cd app && npm ci && npm test && npm run dist
```
