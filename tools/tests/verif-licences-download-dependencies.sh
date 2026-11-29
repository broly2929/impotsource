#!/usr/bin/env bash
# Test de capture de tools/verif-licences.sh : les paquets de .project.frameworks[].downloadDependencies (paquets runtime, hôte, refs d'une publication
# autonome, D30) sont contrôlés comme les autres. Prérequis : publication faite (bash tools/publier-exe.sh) pour que l'assets d'App contienne les paquets runtime ; jq.
# Usage : bash tools/tests/verif-licences-download-dependencies.sh [script-à-tester]
# Sans argument : tools/verif-licences.sh. Exit 0 si tous les scénarios sont conformes. Non branché à la CI.
set -Eeuo pipefail

racine="$(git rev-parse --show-toplevel)"
script="$(realpath "${1:-$racine/tools/verif-licences.sh}")"
modele="$racine/src/ImpotSource.App/obj/project.assets.json"
[[ -f "$modele" ]] || { echo "assets d'App introuvable : restaurer d'abord" >&2; exit 2; }
jq -e '[.project.frameworks[].downloadDependencies[]? | select(.name | test("Runtime.win-x64"))] | length > 0' "$modele" >/dev/null \
  || { echo "l'assets d'App ne contient pas de paquet runtime : lancer bash tools/publier-exe.sh d'abord" >&2; exit 2; }

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
arbre="$tmp/arbre"
mkdir -p "$arbre/tools" "$arbre/src/X/obj"
cp "$script" "$arbre/tools/verif-licences.sh"
git -C "$arbre" init -q

echec=0
# scenario <nom> <code attendu> <motif attendu> <filtre jq appliqué à l'assets> <liste blanche : « complete » ou « sans-mit »>
scenario() {
  local nom="$1" attendu="$2" motif="$3" filtre="$4" liste="$5" code=0 sortie
  jq "$filtre" "$modele" > "$arbre/src/X/obj/project.assets.json"
  if [[ "$liste" == "sans-mit" ]]; then
    grep -vE '^MIT$' "$racine/tools/licences-autorisees.txt" > "$arbre/tools/licences-autorisees.txt"
  else
    cp "$racine/tools/licences-autorisees.txt" "$arbre/tools/licences-autorisees.txt"
  fi
  sortie="$(cd "$arbre" && bash tools/verif-licences.sh 2>&1)" || code=$?
  if [[ "$code" == "$attendu" ]] && grep -q -- "$motif" <<<"$sortie"; then
    echo "CONFORME  $nom (exit $code)"
  else
    echo "NON CONFORME  $nom : exit $code (attendu $attendu), motif « $motif »" >&2
    tail -3 <<<"$sortie" >&2
    echec=1
  fi
}

scenario "paquets runtime réels, liste blanche complète" 0 "OK  microsoft.netcore.app.runtime.win-x64@" '.' complete
scenario "paquet téléchargé absent du cache" 1 "faux.paquet.runtime@1.2.3 : .nuspec introuvable" \
  '.project.frameworks |= map_values(.downloadDependencies += [{"name":"Faux.Paquet.Runtime","version":"[1.2.3, 1.2.3]"}])' complete
scenario "licence du paquet runtime hors liste blanche" 1 "microsoft.netcore.app.runtime.win-x64@.* hors liste blanche" '.' sans-mit

exit "$echec"
