#!/usr/bin/env bash
# Publie l'exécutable Windows autonome d'ImpotSource (D30) : fichier unique, win-x64, compressé.
#
# Usage : bash tools/publier-exe.sh [-o|--sortie <dossier>]
#   Sortie par défaut : artifacts/publication/ (ignoré par git). Un dossier de sortie qui contient des fichiers suivis par git est refusé.
# Produit dans le dossier de sortie :
#   ImpotSource-<version>-win-x64.exe, <exe>.sha256 (format sha256sum), THIRD-PARTY-NOTICES.txt
# La version est lue de Directory.Build.props (source unique). Sous Linux, la publication est croisée : les ressources de version Win32
# ne sont renseignées que par une publication sous Windows (CI, tools/publier-exe.ps1).
# Prérequis : dotnet (SDK), jq, sha256sum.
set -euo pipefail
trap 'echo "publier-exe : arrêt inattendu ligne $LINENO (commande : $BASH_COMMAND)" >&2' ERR

racine="$(git rev-parse --show-toplevel)"
cd "$racine"
rid="win-x64"
projet="src/ImpotSource.App/ImpotSource.App.csproj"
sortie="artifacts/publication"

while (( $# > 0 )); do
  case "$1" in
    -o|--sortie) [[ $# -ge 2 ]] || { echo "publier-exe : $1 demande un dossier" >&2; exit 2; }; sortie="$2"; shift 2 ;;
    *) echo "publier-exe : option inconnue « $1 » (usage : publier-exe.sh [-o <dossier>])" >&2; exit 2 ;;
  esac
done

for outil in dotnet jq sha256sum; do
  command -v "$outil" >/dev/null || { echo "publier-exe : $outil introuvable" >&2; exit 2; }
done

# Version : une seule source, Directory.Build.props.
version="$(tr -d '\r' < Directory.Build.props | sed -n 's|.*<Version>\([^<]*\)</Version>.*|\1|p' | head -1 | xargs)"
[[ -n "$version" ]] || { echo "publier-exe : <Version> introuvable dans Directory.Build.props" >&2; exit 2; }

# Dossier de sortie : refusé s'il contient des fichiers suivis par git.
mkdir -p "$sortie"
sortie="$(cd "$sortie" && pwd)"
if [[ -n "$(git ls-files -- "$sortie" | head -1)" ]] || [[ "$sortie" == "$racine" ]]; then
  echo "publier-exe : REFUS — le dossier de sortie « $sortie » contient des fichiers suivis par git" >&2
  exit 2
fi

nom_exe="ImpotSource-${version}-win-x64.exe"
staging="$(mktemp -d)"
trap 'rm -rf "$staging"' EXIT

echo "== Publication d'ImpotSource $version ($rid) =="
echo "SDK .NET : $(dotnet --version)"
dotnet publish "$projet" -c Release -r "$rid" --nologo \
  -p:EnableWindowsTargeting=true -p:ContinuousIntegrationBuild=true -p:DebugType=embedded -o "$staging"

mapfile -t publies < <(find "$staging" -type f)
if (( ${#publies[@]} != 1 )) || [[ "$(basename "${publies[0]}")" != "ImpotSource.App.exe" ]]; then
  echo "publier-exe : la publication doit produire exactement ImpotSource.App.exe ; obtenu : ${publies[*]:-aucun fichier}" >&2
  exit 1
fi

# Paquets runtime réellement résolus : versions lues de project.assets.json d'App (downloadDependencies), cache NuGet via packageFolders.
assets="src/ImpotSource.App/obj/project.assets.json"
[[ -f "$assets" ]] || { echo "publier-exe : $assets introuvable" >&2; exit 1; }
chemin_posix() { if command -v cygpath >/dev/null 2>&1; then cygpath -u "$1"; else printf '%s\n' "$1"; fi; }
dossiers_nuget=()
while IFS= read -r d; do
  [[ -n "$d" ]] && dossiers_nuget+=("$(chemin_posix "$d")")
done < <(jq -r '.packageFolders | keys_unsorted[]' "$assets" | tr -d '\r')

# dossier_paquet <id> : affiche le dossier <cache>/<id en minuscules>/<version> du paquet résolu.
dossier_paquet() {
  local id="$1" version_paquet dossier
  version_paquet="$(jq -r --arg id "${id,,}" '[.project.frameworks[].downloadDependencies[]? | select((.name | ascii_downcase) == $id) | .version] | first // empty' "$assets" | tr -d '\r' | sed -E 's/^\[([^, ]+).*/\1/')"
  [[ -n "$version_paquet" ]] || { echo "publier-exe : paquet $id absent des downloadDependencies de $assets" >&2; return 1; }
  for dossier in "${dossiers_nuget[@]}"; do
    if [[ -d "$dossier/${id,,}/$version_paquet" ]]; then printf '%s\n' "$dossier/${id,,}/$version_paquet"; return 0; fi
  done
  echo "publier-exe : $id $version_paquet introuvable dans le cache NuGet" >&2
  return 1
}

# fichier_du_paquet <dossier> <nom sans casse> : affiche le chemin du fichier (LICENSE, LICENSE.TXT, THIRD-PARTY-NOTICES.TXT…).
fichier_du_paquet() {
  local f
  f="$(find "$1" -maxdepth 1 -type f -iname "$2" | head -1)"
  [[ -n "$f" ]] || { echo "publier-exe : $2 introuvable dans $1" >&2; return 1; }
  printf '%s\n' "$f"
}

dir_net="$(dossier_paquet Microsoft.NETCore.App.Runtime.win-x64)"
dir_wd="$(dossier_paquet Microsoft.WindowsDesktop.App.Runtime.win-x64)"
ver_net="$(basename "$dir_net")"
ver_wd="$(basename "$dir_wd")"
lic_net="$(fichier_du_paquet "$dir_net" 'LICENSE*')"
notices_net="$(fichier_du_paquet "$dir_net" 'THIRD-PARTY-NOTICES*')"
lic_wd="$(fichier_du_paquet "$dir_wd" 'LICENSE*')"

mkdir -p "$sortie"
rm -f "$sortie/$nom_exe" "$sortie/$nom_exe.sha256" "$sortie/THIRD-PARTY-NOTICES.txt"
{
  echo "ImpotSource $version : avis et licences des composants tiers embarqués dans $nom_exe"
  echo
  echo "Ce fichier est généré à la publication depuis les paquets runtime réellement embarqués ; les textes ci-dessous sont recopiés tels quels."
  echo "ImpotSource lui-même est publié sous licence MIT (voir « À propos » dans l'application)."
  echo "Composants : Microsoft.NETCore.App.Runtime.win-x64 $ver_net ; Microsoft.WindowsDesktop.App.Runtime.win-x64 $ver_wd."
  echo
  echo "================================================================================"
  echo "Microsoft.NETCore.App.Runtime.win-x64 $ver_net : LICENSE"
  echo "================================================================================"
  tr -d '\r' < "$lic_net"
  echo
  echo "================================================================================"
  echo "Microsoft.WindowsDesktop.App.Runtime.win-x64 $ver_wd : LICENSE"
  echo "================================================================================"
  tr -d '\r' < "$lic_wd"
  echo
  echo "================================================================================"
  echo "Microsoft.NETCore.App.Runtime.win-x64 $ver_net : THIRD-PARTY-NOTICES"
  echo "================================================================================"
  tr -d '\r' < "$notices_net"
  echo
  echo "================================================================================"
  echo "PdfPig 0.1.16 (Apache-2.0 ; inclut une section BSD) : LICENSE amont (D33)"
  echo "================================================================================"
  tr -d '\r' < "$racine/tools/licences-tiers/PdfPig-0.1.16-LICENSE.txt"
} > "$sortie/THIRD-PARTY-NOTICES.txt"

cp "$staging/ImpotSource.App.exe" "$sortie/$nom_exe"
( cd "$sortie" && sha256sum "$nom_exe" > "$nom_exe.sha256" )

octets="$(wc -c < "$sortie/$nom_exe" | tr -d '[:space:]')"
sha="$(cut -d' ' -f1 "$sortie/$nom_exe.sha256")"
mo="$(awk -v o="$octets" 'BEGIN { printf "%.1f", o / 1048576 }')"

echo
echo "== Résultat =="
echo "Dossier           : $sortie"
echo "Exécutable        : $nom_exe"
echo "SDK .NET          : $(dotnet --version)"
echo "Runtime embarqué  : Microsoft.NETCore.App $ver_net ; Windows Desktop $ver_wd"
echo "Taille            : $octets octets ($mo Mo)"
echo "SHA-256           : $sha"
echo "Empreinte         : $sortie/$nom_exe.sha256"
echo "Avis tiers        : $sortie/THIRD-PARTY-NOTICES.txt"
case "$(uname -s)" in
  Linux*|Darwin*) echo "Remarque          : publication croisée (hors Windows) : ressources de version Win32 non renseignées ; exécutable de contrôle seulement." ;;
esac
