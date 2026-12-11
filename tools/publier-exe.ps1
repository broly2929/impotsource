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

# --- Captures d'écran (J42) : après la fabrication de l'exécutable, hors du try/finally de la publication. ---
# Un échec des captures, ou un dépassement de délai, n'empêche jamais l'exécutable d'être fabriqué : ce bloc ne lève rien et ne change pas le code de sortie du script.
# Une seule ligne « Captures : » est écrite. Le dossier artifacts/captures (ignoré par git) est vidé à chaque passage ; l'outil n'ouvre que les foyers fictifs du catalogue
# et les PDF fictifs du dépôt, jamais un fichier de l'utilisateur. La compilation de l'outil (600 s) et son exécution (300 s) ont chacune leur délai ;
# le journal des deux (sortie et erreurs) est conservé dans artifacts/captures/journal.txt.
$delaiCompilation = 600
$delaiCaptures = 300
$sortieCaptures = Join-Path $racine 'artifacts/captures'
$assetsApp = Join-Path $racine 'src/ImpotSource.App/obj/project.assets.json'
$copieAssets = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid().ToString('N') + '.assets.json')
$journalTemp = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid().ToString('N') + '.captures.log')
$journalCompilation = $journalTemp + '.build'
$journalExecution = $journalTemp + '.run'
$raisonCaptures = ''
try {
    # La restauration de l'outil réécrit les assets d'App sans RID : on garde ceux de la publication (paquets runtime win-x64), que le contrôle des licences runtime relit ensuite.
    if (Test-Path $assetsApp) { Copy-Item -Force -Path $assetsApp -Destination $copieAssets }
    New-Item -ItemType Directory -Force -Path $sortieCaptures | Out-Null
    Get-ChildItem -Path $sortieCaptures -Force | Remove-Item -Recurse -Force
    $pdfFictifs = Join-Path $racine 'tests/ImpotSource.Presentation.Tests/Import/PdfFictifs'

    # Étape 1 : compilation de l'outil, avec son propre délai.
    $argumentsCompilation = 'build tools/captures/ImpotSource.OutilCaptures.csproj -c Release --nologo -p:EnableWindowsTargeting=true'
    $compilation = Start-Process -FilePath 'dotnet' -ArgumentList $argumentsCompilation -WorkingDirectory $racine -NoNewWindow -PassThru -RedirectStandardOutput $journalCompilation -RedirectStandardError ($journalCompilation + '.err')
    $null = $compilation.Handle
    if (-not $compilation.WaitForExit($delaiCompilation * 1000)) {
        Start-Process -FilePath 'taskkill' -ArgumentList "/PID $($compilation.Id) /T /F" -NoNewWindow -Wait
        Write-Error "compilation de l'outil : délai de $delaiCompilation s dépassé" -ErrorAction Stop
    }
    if ($compilation.ExitCode -ne 0) { Write-Error "compilation de l'outil : code $($compilation.ExitCode)" -ErrorAction Stop }

    # Étape 2 : exécution de l'outil compilé, avec son propre délai.
    $argumentsCaptures = "run --no-build --project tools/captures/ImpotSource.OutilCaptures.csproj -c Release --nologo -p:EnableWindowsTargeting=true -- --sortie `"$sortieCaptures`" --pdf `"$pdfFictifs`""
    $outil = Start-Process -FilePath 'dotnet' -ArgumentList $argumentsCaptures -WorkingDirectory $racine -NoNewWindow -PassThru -RedirectStandardOutput $journalExecution -RedirectStandardError ($journalExecution + '.err')
    $null = $outil.Handle
    if (-not $outil.WaitForExit($delaiCaptures * 1000)) {
        Start-Process -FilePath 'taskkill' -ArgumentList "/PID $($outil.Id) /T /F" -NoNewWindow -Wait
        Write-Error "délai de $delaiCaptures s dépassé" -ErrorAction Stop
    }
    if ($outil.ExitCode -ne 0) { Write-Error "code de sortie $($outil.ExitCode)" -ErrorAction Stop }
    $nombreCaptures = @(Get-ChildItem -Path $sortieCaptures -Filter '*.png' -File).Count
    $ligneCaptures = "Captures : $nombreCaptures images dans $sortieCaptures"
    $indexCaptures = Join-Path $sortieCaptures 'index.txt'
    if (Test-Path $indexCaptures) {
        $nombreEchecs = @(Get-Content -Path $indexCaptures | Where-Object { $_ -like 'ECHEC *' }).Count
        if ($nombreEchecs -gt 0) { $ligneCaptures += " ($nombreEchecs échecs, voir index.txt)" }
    }
    Write-Host $ligneCaptures
}
catch {
    $raisonCaptures = ($_.Exception.Message -split "`r?`n")[0]
    # Première ligne utile du journal d'erreurs (ou, à défaut, de la sortie) : la plus parlante pour comprendre l'échec.
    foreach ($fichierJournal in @(($journalExecution + '.err'), ($journalCompilation + '.err'), $journalExecution, $journalCompilation)) {
        if (Test-Path $fichierJournal) {
            $utile = Get-Content -Path $fichierJournal -ErrorAction SilentlyContinue | Where-Object { $_ -match 'error|erreur|exception' } | Select-Object -First 1
            if (-not $utile) { $utile = Get-Content -Path $fichierJournal -ErrorAction SilentlyContinue | Where-Object { $_.Trim().Length -gt 0 } | Select-Object -First 1 }
            if ($utile) { $raisonCaptures = $raisonCaptures + ' : ' + $utile.Trim(); break }
        }
    }
    if ($raisonCaptures.Length -gt 200) { $raisonCaptures = $raisonCaptures.Substring(0, 200) }
    Write-Host "Captures : échec ($raisonCaptures) ; l'exécutable est fabriqué normalement ; journal : artifacts/captures/journal.txt"
}
# Journal conservé (compilation puis exécution, sortie puis erreurs) ; chaque commande ignore ses erreurs : l'écriture du journal ne peut rien faire échouer.
New-Item -ItemType Directory -Force -ErrorAction SilentlyContinue -Path $sortieCaptures | Out-Null
$fichiersJournal = @($journalCompilation, ($journalCompilation + '.err'), $journalExecution, ($journalExecution + '.err')) | Where-Object { Test-Path $_ }
if ($fichiersJournal) { Get-Content -Path $fichiersJournal -ErrorAction SilentlyContinue | Set-Content -Path (Join-Path $sortieCaptures 'journal.txt') -Encoding UTF8 -ErrorAction SilentlyContinue }
if (Test-Path $copieAssets) { Copy-Item -Force -ErrorAction SilentlyContinue -Path $copieAssets -Destination $assetsApp }
Remove-Item -Force -ErrorAction SilentlyContinue -Path $copieAssets, $journalCompilation, ($journalCompilation + '.err'), $journalExecution, ($journalExecution + '.err')
