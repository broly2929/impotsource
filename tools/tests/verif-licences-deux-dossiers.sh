#!/usr/bin/env bash
# Test de capture de tools/verif-licences.sh : project.assets.json à plusieurs packageFolders
# (cas du repli Visual Studio trié avant le cache utilisateur sous Windows, CI du 2026-11-29).
# Prérequis : restauration faite (un project.assets.json réel sert de modèle) ; jq.
# Usage : bash tools/tests/verif-licences-deux-dossiers.sh [script-à-tester]
# Sans argument : tools/verif-licences.sh. Exit 0 si tous les scénarios sont conformes.
# Non branché à la CI.
set -Eeuo pipefail

racine="$(git rev-parse --show-toplevel)"
script="$(realpath "${1:-$racine/tools/verif-licences.sh}")"
modele="$(find "$racine/tests" -path '*/obj/project.assets.json' | sort | head -1)"
[[ -n "$modele" ]] || { echo "aucun project.assets.json modèle : restaurer d'abord" >&2; exit 2; }
cache="$(jq -r '.packageFolders | keys_unsorted[0]' "$modele" | tr -d '\r')"

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
# Chemin relatif au dossier de l'arbre factice : « ../ » commence par « . » (46), qui se trie avant
# « / » (47) : ce dossier vide précède donc tout cache absolu dans l'ordre de `keys`.
mkdir -p "$tmp/A-repli-vide"
vide="../A-repli-vide/"

arbre="$tmp/arbre"
mkdir -p "$arbre/tools" "$arbre/src/X/obj"
cp "$script" "$arbre/tools/verif-licences.sh"
cp "$racine/tools/licences-autorisees.txt" "$arbre/tools/"
git -C "$arbre" init -q

echec=0
# scenario <nom> <code attendu> <motif attendu en sortie> <objet packageFolders JSON>
scenario() {
  local nom="$1" attendu="$2" motif="$3" dossiers="$4" code=0 sortie
  jq --argjson d "$dossiers" '.packageFolders = $d' "$modele" > "$arbre/src/X/obj/project.assets.json"
  sortie="$(cd "$arbre" && bash tools/verif-licences.sh 2>&1)" || code=$?
  if [[ "$code" == "$attendu" ]] && grep -q -- "$motif" <<<"$sortie"; then
    echo "CONFORME  $nom (exit $code)"
  else
    echo "NON CONFORME  $nom : exit $code (attendu $attendu), motif « $motif »" >&2
    tail -3 <<<"$sortie" >&2
    echec=1
  fi
}

scenario "cache d'abord, repli vide trié avant" 0 "verif-licences : OK" \
  "$(jq -n --arg c "$cache" --arg v "$vide" '{($c):{}, ($v):{}}')"
scenario "repli vide d'abord dans le fichier" 0 "verif-licences : OK" \
  "$(jq -n --arg c "$cache" --arg v "$vide" '{($v):{}, ($c):{}}')"
scenario "dossier unique" 0 "verif-licences : OK" \
  "$(jq -n --arg c "$cache" '{($c):{}}')"
scenario "paquet absent de tous les dossiers" 1 "nuspec introuvable" \
  "$(jq -n --arg v "$vide" '{($v):{}}')"

exit "$echec"
