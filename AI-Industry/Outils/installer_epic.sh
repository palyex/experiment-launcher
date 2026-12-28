#!/bin/bash
# Ajoute Epic Online Services au projet. Le SDK et les identifiants restent hors du dépôt, qui est public.
#   Outils/installer_epic.sh <dossier>
# <dossier> contient « EOSSDK-Win64-Shipping.dll » (SDK 1.20.1) et « epic.cfg » : celui d'Experiment 09 installé convient.
# Sans cette étape, le jeu compile et se joue en solo ; il annonce que le jeu en ligne n'est pas dans cette version.
set -e
SOURCE="$(cd "${1:?dossier contenant EOSSDK-Win64-Shipping.dll et epic.cfg}" && pwd)"
PROJET="$(cd "$(dirname "$0")/.." && pwd)"; PAQUET="$PROJET/Packages/com.aiindustry.epic-sdk"
CLONE="${EPIC_CLONE:-}" # clone déjà présent de PlayEveryWare/eos_plugin_for_unity, version 6.3.2
if [ -z "$CLONE" ]; then
  CLONE="$(mktemp -d)"
  GIT_LFS_SKIP_SMUDGE=1 git clone -q --depth 1 --branch v6.3.2 https://github.com/PlayEveryWare/eos_plugin_for_unity.git "$CLONE"
fi
rm -rf "$PAQUET"; mkdir -p "$PAQUET/Windows"
cp -r "$CLONE/com.playeveryware.eos/Runtime/EOS_SDK" "$PAQUET/EOS_SDK"
cp "$SOURCE/EOSSDK-Win64-Shipping.dll" "$CLONE/Assets/Plugins/Windows/x64/EOSSDK-Win64-Shipping.dll.meta" "$PAQUET/Windows/"
cat > "$PAQUET/package.json" <<'J'
{ "name": "com.aiindustry.epic-sdk", "displayName": "Epic Online Services (SDK)", "version": "1.20.1", "unity": "6000.3", "description": "SDK C# d'Epic, installé par Outils/installer_epic.sh. Hors du dépôt." }
J
cp "$SOURCE/epic.cfg" "$PROJET/epic.cfg"
echo "SDK Epic installé."
