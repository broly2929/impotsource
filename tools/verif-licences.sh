#!/usr/bin/env bash
# Vérifie la licence de chaque paquet NuGet restauré (directs et transitifs)
# contre la liste blanche tools/licences-autorisees.txt.
#
# Prérequis : restauration effectuée (dotnet restore / build) ; jq installé.
# Usage : bash tools/verif-licences.sh
# Source : fichiers obj/project.assets.json de src/ et tests/, puis .nuspec du cache NuGet.
set -euo pipefail

racine="$(git rev-parse --show-toplevel)"
cd "$racine"
liste_blanche="tools/licences-autorisees.txt"

command -v jq >/dev/null || { echo "verif-licences : jq introuvable" >&2; exit 2; }

# Convertit un chemin Windows (CI) en chemin POSIX si nécessaire.
chemin_posix() {
  if command -v cygpath >/dev/null 2>&1; then cygpath -u "$1"; else printf '%s\n' "$1"; fi
}

mapfile -t licences < <(grep -vE '^[[:space:]]*(#|$|paquet:)' "$liste_blanche" | tr -d '\r' | sed 's/[[:space:]]//g')

licence_autorisee() {
  local l
  for l in "${licences[@]}"; do [[ "$1" == "$l" ]] && return 0; done
  return 1
}

# Expression SPDX simple : "A OR B" (une suffit), "A AND B" (toutes requises).
expression_autorisee() {
  local expr="${1//[()]/}" alternative terme ok
  local IFS=$'\n'
  for alternative in $(sed 's/ OR /\n/g' <<<"$expr"); do
    ok=1
    for terme in $(sed 's/ AND /\n/g' <<<"$alternative"); do
      terme="$(xargs <<<"$terme")"
      licence_autorisee "$terme" || ok=0
    done
    (( ok )) && return 0
  done
  return 1
}

mapfile -t fichiers_assets < <(find src tests -path '*/obj/project.assets.json' 2>/dev/null | sort)
if (( ${#fichiers_assets[@]} == 0 )); then
  echo "verif-licences : aucun project.assets.json — lancer dotnet restore d'abord" >&2
  exit 2
fi

erreurs=0
declare -A vus=()

for assets in "${fichiers_assets[@]}"; do
  dossier_paquets="$(chemin_posix "$(jq -r '.packageFolders | keys[0]' "$assets")")"
  while IFS=$'\t' read -r nom chemin; do
    cle="${nom,,}"
    [[ -n "${vus[$cle]:-}" ]] && continue
    vus[$cle]=1

    id="${cle%%/*}"; version="${cle#*/}"
    nuspec="$(find "$dossier_paquets/${chemin,,}" -maxdepth 1 -iname '*.nuspec' 2>/dev/null | head -1)"
    if [[ -z "$nuspec" ]]; then
      echo "KO  $id@$version : .nuspec introuvable" >&2; erreurs=$((erreurs + 1)); continue
    fi

    expression="$(tr -d '\r' < "$nuspec" | grep -oE '<license type="expression">[^<]*' | sed 's/.*>//' || true)"
    if [[ -n "$expression" ]]; then
      if expression_autorisee "$expression"; then
        echo "OK  $id@$version : $expression"
      else
        echo "KO  $id@$version : licence « $expression » hors liste blanche" >&2; erreurs=$((erreurs + 1))
      fi
      continue
    fi

    manuel="$(tr -d '\r' < "$liste_blanche" | grep -iE "^paquet:[[:space:]]*${id//./\\.}@${version//./\\.}[[:space:]]*=" | head -1 || true)"
    if [[ -n "$manuel" ]]; then
      licence="$(sed -E 's/^[^=]*=[[:space:]]*([^ ;]+).*/\1/' <<<"$manuel")"
      if licence_autorisee "$licence"; then
        echo "OK  $id@$version : $licence (vérification manuelle)"
        continue
      fi
    fi
    echo "KO  $id@$version : aucune expression SPDX et aucune vérification manuelle dans $liste_blanche" >&2
    erreurs=$((erreurs + 1))
  done < <(jq -r '.libraries | to_entries[] | select(.value.type == "package") | [.key, .value.path] | @tsv' "$assets")
done

if (( erreurs > 0 )); then
  echo "verif-licences : $erreurs paquet(s) refusé(s)." >&2
  exit 1
fi
echo "verif-licences : OK (${#vus[@]} paquets)"
