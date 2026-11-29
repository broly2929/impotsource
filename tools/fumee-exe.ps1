<#
.SYNOPSIS
  Test de fumée de l'exécutable publié (D30) ; Windows seulement (CI, poste de test manuel).
.DESCRIPTION
  Copie l'exécutable dans un dossier temporaire neuf hors du dépôt, prend un instantané de ce dossier et de « git status --porcelain --ignored »,
  lance l'exécutable, attend jusqu'à 60 s une fenêtre principale, vérifie le titre (« ImpotSource <version> » et le millésime) et ProductVersion,
  ferme proprement (CloseMainWindow, puis Kill après délai), puis vérifie que le dossier de l'exécutable ne contient que l'exécutable et que l'état git est inchangé.
  Code de sortie non nul, avec un message clair, au premier échec.
.PARAMETER Exe
  Chemin de ImpotSource-<version>-win-x64.exe.
.PARAMETER VersionAttendue
  Version attendue (celle de Directory.Build.props).
.PARAMETER Millesime
  Millésime attendu dans le titre ; par défaut « Revenus 2025 » (millésime courant). À mettre à jour, avec la CI, à chaque nouveau millésime.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$VersionAttendue,
    [string]$Millesime = 'Revenus 2025'   # valeur par défaut : millésime courant de l'application ; la CI le passe explicitement
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$script:echecs = New-Object System.Collections.Generic.List[string]
function Echec([string]$message) {
    Write-Host "ECHEC  $message"
    $script:echecs.Add($message)
}
function Ok([string]$message) { Write-Host "OK     $message" }

if (-not (Test-Path -LiteralPath $Exe)) {
    Write-Host "fumee-exe : exécutable introuvable : $Exe"
    exit 2
}
$racine = (& git rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0) { Write-Host 'fumee-exe : racine du dépôt introuvable'; exit 2 }
$racine = (Resolve-Path $racine).Path

function Get-EtatGit {
    $etat = @(& git -C $racine status --porcelain --ignored)
    if ($LASTEXITCODE -ne 0) { throw "fumee-exe : git status a échoué (code $LASTEXITCODE)" }
    return ($etat -join "`n")
}
function Get-Instantane([string]$dossier) {
    return (@(Get-ChildItem -LiteralPath $dossier -Recurse -Force | Sort-Object FullName |
        ForEach-Object { '{0}|{1}' -f $_.FullName.Substring($dossier.Length), $(if ($_.PSIsContainer) { 'dossier' } else { $_.Length }) }) -join "`n")
}

# Dossier temporaire neuf, hors du dépôt.
$dossier = Join-Path ([System.IO.Path]::GetTempPath()) ('fumee-impotsource-' + [System.Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dossier | Out-Null
$copie = Join-Path $dossier (Split-Path -Leaf $Exe)
Copy-Item -LiteralPath $Exe -Destination $copie

$gitAvant = Get-EtatGit
$dossierAvant = Get-Instantane $dossier
$processus = $null
try {
    $processus = Start-Process -FilePath $copie -PassThru
    $fin = (Get-Date).AddSeconds(60)
    $titre = ''
    while ((Get-Date) -lt $fin) {
        $processus.Refresh()
        if ($processus.HasExited) { break }
        # Fenêtre prête : handle non nul ET titre renseigné (le titre est posé par la liaison après le handle).
        if ($processus.MainWindowHandle -ne [IntPtr]::Zero -and $processus.MainWindowTitle) { $titre = $processus.MainWindowTitle; break }
        Start-Sleep -Milliseconds 500
    }

    if ($processus.HasExited) {
        Echec "l'exécutable s'est arrêté avant d'afficher sa fenêtre (code de sortie $($processus.ExitCode))"
    }
    elseif (-not $titre) {
        Echec "aucune fenêtre principale en 60 s (MainWindowHandle nul)"
    }
    else {
        Ok "fenêtre principale affichée, titre : $titre"
        if ($titre.Contains("ImpotSource $VersionAttendue")) { Ok "le titre contient « ImpotSource $VersionAttendue »" }
        else { Echec "le titre « $titre » ne contient pas « ImpotSource $VersionAttendue »" }
        if ($titre.Contains($Millesime)) { Ok "le titre contient le millésime « $Millesime »" }
        else { Echec "le titre « $titre » ne contient pas le millésime « $Millesime »" }
    }

    $produit = (Get-Item -LiteralPath $copie).VersionInfo.ProductVersion
    if ($produit -and $produit.StartsWith($VersionAttendue)) { Ok "ProductVersion = $produit" }
    else { Echec "ProductVersion « $produit » ne commence pas par « $VersionAttendue »" }
}
finally {
    if ($null -ne $processus -and -not $processus.HasExited) {
        [void]$processus.CloseMainWindow()
        if (-not $processus.WaitForExit(10000)) {
            Write-Host 'fermeture propre sans effet après 10 s : arrêt forcé'
            $processus.Kill()
            [void]$processus.WaitForExit(10000)
        }
    }
}

# Après fermeture : rien d'autre que l'exécutable à côté de lui, état git inchangé.
Start-Sleep -Seconds 1
$dossierApres = Get-Instantane $dossier
if ($dossierApres -eq $dossierAvant) { Ok "le dossier de l'exécutable ne contient que l'exécutable" }
else { Echec "le dossier de l'exécutable a changé :`n$dossierApres" }
$gitApres = Get-EtatGit
if ($gitApres -eq $gitAvant) { Ok "état git inchangé (status --porcelain --ignored)" }
else { Echec "l'état git a changé :`navant :`n$gitAvant`naprès :`n$gitApres" }

Remove-Item -Recurse -Force -ErrorAction SilentlyContinue -LiteralPath $dossier

if ($script:echecs.Count -gt 0) {
    Write-Host ''
    Write-Host "fumee-exe : $($script:echecs.Count) échec(s)."
    exit 1
}
Write-Host 'fumee-exe : OK'
exit 0
