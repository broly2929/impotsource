<#
.SYNOPSIS
  Publie l'exécutable Windows autonome d'ImpotSource (D30) : fichier unique, win-x64, compressé. Même comportement que tools/publier-exe.sh.
.DESCRIPTION
  Produit dans le dossier de sortie : ImpotSource-<version>-win-x64.exe, <exe>.sha256 (format sha256sum), THIRD-PARTY-NOTICES.txt.
  La version est lue de Directory.Build.props (source unique). Sous Windows, les ressources de version Win32 sont renseignées.
  Un dossier de sortie qui contient des fichiers suivis par git est refusé. Prérequis : dotnet (SDK), git.
.PARAMETER Sortie
  Dossier de sortie ; par défaut artifacts/publication (ignoré par git), relatif à la racine du dépôt.
#>
[CmdletBinding()]
param(
    [string]$Sortie = 'artifacts/publication'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$racine = (& git rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0) { throw 'publier-exe : racine du dépôt introuvable (git rev-parse)' }
$racine = (Resolve-Path $racine).Path
Set-Location $racine
$rid = 'win-x64'
$projet = 'src/ImpotSource.App/ImpotSource.App.csproj'

# Version : une seule source, Directory.Build.props.
$props = [System.IO.File]::ReadAllText((Join-Path $racine 'Directory.Build.props'))
$m = [regex]::Match($props, '<Version>([^<]+)</Version>')
if (-not $m.Success) { throw 'publier-exe : <Version> introuvable dans Directory.Build.props' }
$version = $m.Groups[1].Value.Trim()

# Dossier de sortie : refusé s'il contient des fichiers suivis par git.
if (-not [System.IO.Path]::IsPathRooted($Sortie)) { $Sortie = Join-Path $racine $Sortie }
New-Item -ItemType Directory -Force -Path $Sortie | Out-Null
$Sortie = (Resolve-Path $Sortie).Path
$suivis = & git ls-files -- $Sortie
if ($LASTEXITCODE -ne 0) { throw 'publier-exe : git ls-files a échoué' }
if ($suivis -or ($Sortie.TrimEnd('\', '/') -eq $racine.TrimEnd('\', '/'))) {
    throw "publier-exe : REFUS - le dossier de sortie '$Sortie' contient des fichiers suivis par git"
}

$nomExe = "ImpotSource-$version-win-x64.exe"
$staging = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $staging | Out-Null
try {
    $sdk = (& dotnet --version)
    Write-Host "== Publication d'ImpotSource $version ($rid) =="
    Write-Host "SDK .NET : $sdk"
    & dotnet publish $projet -c Release -r $rid --nologo `
        -p:EnableWindowsTargeting=true -p:ContinuousIntegrationBuild=true -p:DebugType=embedded -o $staging
    if ($LASTEXITCODE -ne 0) { throw 'publier-exe : dotnet publish a échoué' }

    $publies = @(Get-ChildItem -Path $staging -Recurse -File)
    if ($publies.Count -ne 1 -or $publies[0].Name -ne 'ImpotSource.App.exe') {
        throw ('publier-exe : la publication doit produire exactement ImpotSource.App.exe ; obtenu : ' + (($publies | ForEach-Object { $_.Name }) -join ', '))
    }

    # Paquets runtime réellement résolus : versions lues de project.assets.json d'App (downloadDependencies), cache NuGet via packageFolders.
    $assetsChemin = Join-Path $racine 'src/ImpotSource.App/obj/project.assets.json'
    if (-not (Test-Path $assetsChemin)) { throw "publier-exe : $assetsChemin introuvable" }
    $assets = Get-Content -Raw -Path $assetsChemin | ConvertFrom-Json
    $dossiersNuget = @($assets.packageFolders.PSObject.Properties | ForEach-Object { $_.Name })

    function Get-DossierPaquet([string]$id) {
        $versionPaquet = $null
        foreach ($cadre in $assets.project.frameworks.PSObject.Properties) {
            $deps = $cadre.Value.PSObject.Properties['downloadDependencies']
            if ($null -eq $deps) { continue }
            foreach ($d in $deps.Value) {
                if ($d.name -ieq $id) { $versionPaquet = ([regex]::Match($d.version, '^\[([^, \]]+)')).Groups[1].Value }
            }
        }
        if (-not $versionPaquet) { throw "publier-exe : paquet $id absent des downloadDependencies de $assetsChemin" }
        foreach ($dossier in $dossiersNuget) {
            $candidat = Join-Path (Join-Path $dossier $id.ToLowerInvariant()) $versionPaquet
            if (Test-Path $candidat) { return $candidat }
        }
        throw "publier-exe : $id $versionPaquet introuvable dans le cache NuGet"
    }

    function Get-FichierPaquet([string]$dossier, [string]$motif) {
        $f = Get-ChildItem -Path $dossier -File | Where-Object { $_.Name -like $motif } | Select-Object -First 1
        if ($null -eq $f) { throw "publier-exe : $motif introuvable dans $dossier" }
        return $f.FullName
    }

    function Get-Texte([string]$chemin) {
        return [System.IO.File]::ReadAllText($chemin).Replace("`r", '')
    }

    $dirNet = Get-DossierPaquet 'Microsoft.NETCore.App.Runtime.win-x64'
    $dirWd = Get-DossierPaquet 'Microsoft.WindowsDesktop.App.Runtime.win-x64'
    $verNet = Split-Path -Leaf $dirNet
    $verWd = Split-Path -Leaf $dirWd
    $licNet = Get-FichierPaquet $dirNet 'LICENSE*'
    $noticesNet = Get-FichierPaquet $dirNet 'THIRD-PARTY-NOTICES*'
    $licWd = Get-FichierPaquet $dirWd 'LICENSE*'

    foreach ($f in @($nomExe, "$nomExe.sha256", 'THIRD-PARTY-NOTICES.txt')) {
        Remove-Item -Force -ErrorAction SilentlyContinue -Path (Join-Path $Sortie $f)
    }
    $sep = '=' * 80
    $nl = "`n"
    $texte = "ImpotSource $version : avis et licences des composants tiers embarqués dans $nomExe" + $nl + $nl
    $texte += 'Ce fichier est généré à la publication depuis les paquets runtime réellement embarqués ; les textes ci-dessous sont recopiés tels quels.' + $nl
    $texte += "ImpotSource lui-même est publié sous licence MIT (voir « À propos » dans l'application)." + $nl
    $texte += "Composants : Microsoft.NETCore.App.Runtime.win-x64 $verNet ; Microsoft.WindowsDesktop.App.Runtime.win-x64 $verWd." + $nl + $nl
    $texte += $sep + $nl + "Microsoft.NETCore.App.Runtime.win-x64 $verNet : LICENSE" + $nl + $sep + $nl + (Get-Texte $licNet) + $nl
    $texte += $sep + $nl + "Microsoft.WindowsDesktop.App.Runtime.win-x64 $verWd : LICENSE" + $nl + $sep + $nl + (Get-Texte $licWd) + $nl
    $texte += $sep + $nl + "Microsoft.NETCore.App.Runtime.win-x64 $verNet : THIRD-PARTY-NOTICES" + $nl + $sep + $nl + (Get-Texte $noticesNet) + $nl
    $licPdfPig = Join-Path $racine 'tools/licences-tiers/PdfPig-0.1.16-LICENSE.txt'
    $texte += $sep + $nl + "PdfPig 0.1.16 (Apache-2.0 ; inclut une section BSD) : LICENSE amont (D33)" + $nl + $sep + $nl + (Get-Texte $licPdfPig)
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText((Join-Path $Sortie 'THIRD-PARTY-NOTICES.txt'), $texte, $utf8)

    $exe = Join-Path $Sortie $nomExe
    Copy-Item -Path (Join-Path $staging 'ImpotSource.App.exe') -Destination $exe
    $sha = (Get-FileHash -Algorithm SHA256 -Path $exe).Hash.ToLowerInvariant()
    # Format sha256sum : « <empreinte><2 espaces><nom> », fin de ligne LF, sans BOM.
    [System.IO.File]::WriteAllText("$exe.sha256", "$sha  $nomExe`n", $utf8)

    $octets = (Get-Item $exe).Length
    $mo = ($octets / 1MB).ToString('0.0', [System.Globalization.CultureInfo]::InvariantCulture)
    Write-Host ''
    Write-Host '== Résultat =='
    Write-Host "Dossier           : $Sortie"
    Write-Host "Exécutable        : $nomExe"
    Write-Host "SDK .NET          : $sdk"
    Write-Host "Runtime embarqué  : Microsoft.NETCore.App $verNet ; Windows Desktop $verWd"
    Write-Host "Taille            : $octets octets ($mo Mo)"
    Write-Host "SHA-256           : $sha"
    Write-Host "Empreinte         : $exe.sha256"
    Write-Host "Avis tiers        : $(Join-Path $Sortie 'THIRD-PARTY-NOTICES.txt')"
}
finally {
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue -Path $staging
}
