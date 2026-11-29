#!/usr/bin/env bash
# Garde des données utilisateur : aucune donnée fiscale réelle ne doit entrer dans le dépôt.
#
# Usage :
#   bash tools/garde-donnees.sh            # contrôle tous les fichiers suivis/indexés (index git)
#   bash tools/garde-donnees.sh --indexes  # contrôle uniquement les fichiers indexés pour le commit (hook pre-commit)
#
# Échoue (code 1) si un fichier contrôlé :
#   - correspond à *.impotsource, *.impotsource.bak, *.impotsource.tmp, donnees-utilisateur/, avis*.pdf, ou *.pdf hors docs/ ;
#   - se trouve sous tests/**/Golden/ sans le marqueur "FoyerFictif": true ;
#   - (mode --indexes seulement) l'auteur du commit en cours n'a pas une adresse noreply GitHub
#     de la forme <id>+<login>@users.noreply.github.com.
set -euo pipefail

racine="$(git rev-parse --show-toplevel)"
cd "$racine"

mode="tous"
case "${1:-}" in
  "") ;;
  --indexes) mode="indexes" ;;
  *) echo "garde-donnees : option inconnue « $1 »" >&2; exit 2 ;;
esac

if [[ "$mode" == "indexes" ]]; then
  # Fichiers ajoutés, copiés, modifiés ou renommés dans l'index.
  liste() { git diff --cached --name-only -z --diff-filter=ACMR; }
else
  # Contenu de l'index = fichiers suivis + fichiers indexés.
  liste() { git ls-files -z --cached; }
fi

shopt -s nocasematch
erreurs=0
signaler() {
  echo "garde-donnees : REFUS — $1 : $2" >&2
  erreurs=$((erreurs + 1))
}

# Auteur du commit en cours : uniquement l'adresse noreply GitHub (aucune adresse personnelle publiée).
if [[ "$mode" == "indexes" ]]; then
  if ! identite="$(git var GIT_AUTHOR_IDENT 2>/dev/null)"; then
    signaler "auteur" "identité git introuvable (user.name / user.email)"
  elif [[ ! "$identite" =~ \<[0-9]+\+[A-Za-z0-9-]+@users\.noreply\.github\.com\>\ [0-9] ]]; then
    adresse="${identite#*<}"; adresse="${adresse%%>*}"
    signaler "auteur" "adresse « ${adresse} » hors noreply GitHub (<id>+<login>@users.noreply.github.com)"
  fi
fi

while IFS= read -r -d '' fichier; do
  nom="${fichier##*/}"

  case "$fichier" in
    *.impotsource|*.impotsource.bak|*.impotsource.tmp)
      signaler "$fichier" "fichier de dossier utilisateur (*.impotsource)" ;;
  esac

  case "/$fichier" in
    */donnees-utilisateur/*)
      signaler "$fichier" "répertoire donnees-utilisateur/" ;;
  esac

  if [[ "$nom" == avis*.pdf ]]; then
    signaler "$fichier" "avis d'imposition (avis*.pdf)"
  elif [[ "$nom" == *.pdf && "$fichier" != docs/* ]]; then
    signaler "$fichier" "PDF hors docs/"
  fi

  case "$fichier" in
    tests/*/Golden/*)
      # Contenu tel qu'il sera commité (index), pas la copie de travail.
      if ! git show ":$fichier" 2>/dev/null | grep -Eq '"FoyerFictif"[[:space:]]*:[[:space:]]*true'; then
        signaler "$fichier" "golden sans le marqueur \"FoyerFictif\": true"
      fi ;;
  esac
done < <(liste)

if (( erreurs > 0 )); then
  echo "garde-donnees : $erreurs problème(s). Aucune donnée utilisateur réelle dans le dépôt (voir CLAUDE.md)." >&2
  exit 1
fi

echo "garde-donnees : OK ($mode)"
