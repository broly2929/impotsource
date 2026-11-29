#!/usr/bin/env bash
# Vérifie la licence de chaque paquet NuGet restauré (directs et transitifs)
# contre la liste blanche tools/licences-autorisees.txt.
#
# Prérequis : restauration effectuée (dotnet restore / build) ; jq installé.
# Usage : bash tools/verif-licences.sh
# Source : fichiers obj/project.assets.json de src/, tests/ et tools/ (outils compris, D32), puis .nuspec du cache NuGet. Contrôle aussi les downloadDependencies
# (paquets runtime, hôte, refs téléchargés par une publication autonome, D30), avec la même logique.
set -Eeuo pipefail
trap 'echo "verif-licences : arrêt inattendu ligne $LINENO (commande : $BASH_COMMAND)" >&2' ERR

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

mapfile -t fichiers_assets < <(find src tests tools -path '*/obj/project.assets.json' 2>/dev/null | sort)
if (( ${#fichiers_assets[@]} == 0 )); then
  echo "verif-licences : aucun project.assets.json — lancer dotnet restore d'abord" >&2
  exit 2
fi

erreurs=0
declare -A vus=()

for assets in "${fichiers_assets[@]}"; do
  # Les sorties de jq sont capturées par des commandes dont le code de retour est vérifié
  # (une substitution de processus ignorerait l'échec de jq).
  # packageFolders : tous les dossiers, dans l'ordre du fichier (keys_unsorted ; `keys` trierait
  # et placerait un dossier de repli Visual Studio avant le cache utilisateur sous Windows).
  dossiers_bruts="$(jq -r '.packageFolders | keys_unsorted[]' "$assets")" \
    || { echo "verif-licences : jq a échoué sur $assets (packageFolders)" >&2; exit 2; }
  dossiers_paquets=()
  while IFS= read -r d; do
    [[ -z "$d" ]] && continue
    dossiers_paquets+=("$(chemin_posix "$d")")
  done <<<"$(tr -d '\r' <<<"$dossiers_bruts")"
  # Paquets de .libraries, puis paquets téléchargés hors graphe (downloadDependencies : paquets runtime embarqués par une publication autonome, hôte, refs ; D30).
  # Leur version est de la forme « [10.0.15, 10.0.15] » ; chemin dans le cache : <id en minuscules>/<version>.
  liste_paquets="$(jq -r '(.libraries | to_entries[] | select(.value.type == "package") | [.key, .value.path] | @tsv),
      ([.project.frameworks[]?.downloadDependencies[]? | (.version | capture("^\\[(?<v>[^, \\]]+)").v) as $v | [(.name + "/" + $v), ((.name | ascii_downcase) + "/" + $v)]] | .[] | @tsv)' "$assets")" \
    || { echo "verif-licences : jq a échoué sur $assets (libraries, downloadDependencies)" >&2; exit 2; }
  liste_paquets="$(tr -d '\r' <<<"$liste_paquets")"
  while IFS=$'\t' read -r nom chemin; do
    [[ -z "$nom" ]] && continue   # <<<"" produit une ligne vide quand il n'y a aucun paquet
    cle="${nom,,}"
    [[ -n "${vus[$cle]:-}" ]] && continue
    vus[$cle]=1

    id="${cle%%/*}"; version="${cle#*/}"
    nuspec=""
    for dossier in "${dossiers_paquets[@]}"; do
      nuspec="$({ find "$dossier/${chemin,,}" -maxdepth 1 -iname '*.nuspec' 2>/dev/null || true; } | head -1)"
      [[ -n "$nuspec" ]] && break
    done
    if [[ -z "$nuspec" ]]; then
      echo "KO  $id@$version : .nuspec introuvable (${#dossiers_paquets[@]} dossier(s) parcouru(s))" >&2; erreurs=$((erreurs + 1)); continue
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
  done <<<"$liste_paquets"
done

if (( ${#vus[@]} == 0 )); then
  echo "verif-licences : aucun paquet vérifié (project.assets.json vides ou illisibles)" >&2
  exit 2
fi

if (( erreurs > 0 )); then
  echo "verif-licences : $erreurs paquet(s) refusé(s)." >&2
  exit 1
fi
echo "verif-licences : OK (${#vus[@]} paquets)"
