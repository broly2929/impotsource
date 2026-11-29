#!/usr/bin/env bash
# Test de tools/garde-donnees.sh pour les PDF (D32, J13) : chaque refus et l'acceptation d'une fixture marquée, dans un dépôt git TEMPORAIRE
# créé hors du dépôt (rien n'est écrit dans le dépôt de travail).
# Usage : bash tools/tests/garde-donnees-pdf.sh [script-à-tester]
# Sans argument : tools/garde-donnees.sh. Exit 0 si tous les scénarios sont conformes. Non branché à la CI.
set -Eeuo pipefail

racine="$(git rev-parse --show-toplevel)"
script="$(realpath "${1:-$racine/tools/garde-donnees.sh}")"
dossier="tests/ImpotSource.Presentation.Tests/Import/PdfFictifs"
fixture="$racine/$dossier/declaration-2025-principale.pdf"
[[ -f "$fixture" ]] || { echo "fixture modèle absente : $fixture" >&2; exit 2; }

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
echec=0

# nouveau_depot : dépôt vide, script copié à sa place (le script se place à la racine du dépôt où il s'exécute).
nouveau_depot() {
  local d="$tmp/depot-$1"
  mkdir -p "$d/tools"
  cp "$script" "$d/tools/garde-donnees.sh"
  git -C "$d" init -q
  git -C "$d" config user.email "1+test@users.noreply.github.com"
  git -C "$d" config user.name "test"
  printf '%s' "$d"
}

# placer <dépôt> <chemin relatif> <source> : copie la source (fichier) au chemin et l'indexe.
placer() {
  mkdir -p "$1/$(dirname "$2")"
  cp "$3" "$1/$2"
  git -C "$1" add -- "$2"
}

# scenario <nom> <code attendu> <motif attendu (ou vide)> <dépôt> [option du script]
verifier() {
  local nom="$1" attendu="$2" motif="$3" d="$4" option="${5:-}" code=0 sortie
  sortie="$(cd "$d" && bash tools/garde-donnees.sh $option 2>&1)" || code=$?
  if [[ "$code" == "$attendu" ]] && { [[ -z "$motif" ]] || grep -q -- "$motif" <<<"$sortie"; }; then
    echo "CONFORME  $nom (exit $code)"
  else
    echo "NON CONFORME  $nom : exit $code (attendu $attendu), motif « $motif »" >&2
    tail -3 <<<"$sortie" >&2
    echec=1
  fi
}

sans_marqueur="$tmp/sans-marqueur.pdf"
printf '%%PDF-1.4\n%% un PDF quelconque sans marqueur\n%%%%EOF\n' > "$sans_marqueur"

# --- Refus ---
d="$(nouveau_depot docs)";            placer "$d" docs/exemple.pdf "$fixture";                         verifier "PDF sous docs/ (même marqué)" 1 "PDF hors de" "$d"
d="$(nouveau_depot racine)";          placer "$d" declaration.pdf "$fixture";                           verifier "PDF à la racine" 1 "PDF hors de" "$d"
d="$(nouveau_depot tests)";           placer "$d" tests/autre/declaration.pdf "$fixture";               verifier "PDF dans un autre dossier de tests" 1 "PDF hors de" "$d"
d="$(nouveau_depot voisin)";          placer "$d" "tests/ImpotSource.Presentation.Tests/Import/declaration.pdf" "$fixture"; verifier "PDF dans le dossier parent" 1 "PDF hors de" "$d"
d="$(nouveau_depot majuscules)";      placer "$d" docs/EXEMPLE.PDF "$fixture";                          verifier "extension en majuscules hors dossier" 1 "PDF hors de" "$d"
d="$(nouveau_depot casse)";           placer "$d" "TESTS/ImpotSource.Presentation.Tests/Import/PdfFictifs/a.pdf" "$fixture"; verifier "dossier à la casse différente" 1 "PDF hors de" "$d"
d="$(nouveau_depot imbrique)";        placer "$d" "$dossier/sous-dossier/a.pdf" "$fixture";             verifier "sous-dossier du dossier des PDF fictifs" 1 "PDF hors de" "$d"
d="$(nouveau_depot avis-dossier)";    placer "$d" "$dossier/avis-2025.pdf" "$fixture";                  verifier "avis*.pdf dans le dossier des PDF fictifs" 1 "avis d'imposition" "$d"
d="$(nouveau_depot avis-docs)";       placer "$d" docs/avis-impot.pdf "$fixture";                       verifier "avis*.pdf sous docs/" 1 "avis d'imposition" "$d"
d="$(nouveau_depot avis-majuscules)"; placer "$d" "$dossier/AVIS.PDF" "$fixture";                       verifier "AVIS.PDF en majuscules" 1 "avis d'imposition" "$d"
d="$(nouveau_depot sans-marqueur)";   placer "$d" "$dossier/a.pdf" "$sans_marqueur";                    verifier "PDF du dossier sans marqueur" 1 "sans le marqueur" "$d"

# Marqueur présent dans la copie de travail seulement : c'est le contenu indexé qui compte.
d="$(nouveau_depot index)";           placer "$d" "$dossier/a.pdf" "$sans_marqueur"; cp "$fixture" "$d/$dossier/a.pdf"
verifier "marqueur seulement dans la copie de travail (index sans marqueur)" 1 "sans le marqueur" "$d"

# Mode --indexes (hook pre-commit) : mêmes refus.
d="$(nouveau_depot hook-refus)";      placer "$d" docs/exemple.pdf "$fixture";                          verifier "--indexes : PDF sous docs/" 1 "PDF hors de" "$d" --indexes
d="$(nouveau_depot hook-marqueur)";   placer "$d" "$dossier/a.pdf" "$sans_marqueur";                    verifier "--indexes : PDF sans marqueur" 1 "sans le marqueur" "$d" --indexes

# --- Acceptation ---
d="$(nouveau_depot accepte)";         placer "$d" "$dossier/declaration-2025-principale.pdf" "$fixture";       verifier "fixture marquée dans le dossier des PDF fictifs" 0 "OK" "$d"
d="$(nouveau_depot accepte-hook)";    placer "$d" "$dossier/declaration-2025-principale.pdf" "$fixture";       verifier "--indexes : fixture marquée" 0 "OK" "$d" --indexes
d="$(nouveau_depot accepte-tous)"
for f in "$racine/$dossier"/*.pdf; do placer "$d" "$dossier/$(basename "$f")" "$f"; done
verifier "toutes les fixtures versionnées du dépôt" 0 "OK" "$d"

exit "$echec"
