# Installation du bundle AROD depuis le .zip telecharge.
#
# A QUOI CA SERT. Un fichier venu d'Internet est marque « bloque » par Windows
# (Mark of the Web). Le marquage se propage aux fichiers extraits, et une DLL
# marquee n'est PAS chargee par AutoCAD : le bundle est en place, le dossier est
# au bon endroit, et pourtant aucune commande n'existe. Aucun message ne le dit.
#
# Ce script fait les quatre gestes dans le bon ordre : debloquer l'archive,
# retirer l'ancienne version, extraire, debloquer ce qui a ete extrait.
#
# USAGE (PowerShell, AutoCAD FERME) :
#     powershell -ExecutionPolicy Bypass -File installer-zip.ps1
#     powershell -ExecutionPolicy Bypass -File installer-zip.ps1 -Zip "C:\chemin\vers\AutoCADExtensions.bundle.zip"
#
# -Tous installe pour tous les comptes de la machine (PowerShell administrateur).

param(
    [string] $Zip = "$HOME\Downloads\AutoCADExtensions.bundle.zip",
    [switch] $Tous
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $Zip)) {
    Write-Host "Archive introuvable : $Zip" -ForegroundColor Red
    Write-Host "Donnez son chemin avec  -Zip ""C:\...\AutoCADExtensions.bundle.zip"""
    exit 1
}

$base = if ($Tous) { "$env:PROGRAMDATA\Autodesk\ApplicationPlugins" }
        else       { "$env:APPDATA\Autodesk\ApplicationPlugins" }
$cible = Join-Path $base "AutoCADExtensions.bundle"

# Les TROIS emplacements qu'AutoCAD balaie. Un bundle installe dans deux d'entre
# eux a la fois, c'est deux ProductCode identiques et une seule copie chargee :
# remplacer la mauvaise ne change rien, et rien ne le dit.
$partout = @(
    "$env:APPDATA\Autodesk\ApplicationPlugins",
    "$env:PROGRAMDATA\Autodesk\ApplicationPlugins",
    "$env:ProgramFiles\Autodesk\ApplicationPlugins",
    "${env:ProgramFiles(x86)}\Autodesk\ApplicationPlugins"
) | Where-Object { $_ } | Select-Object -Unique

$doublons = @()
foreach ($d in $partout) {
    $b = Join-Path $d "AutoCADExtensions.bundle"
    if ((Test-Path -LiteralPath $b) -and ($b -ne $cible)) { $doublons += $b }
}
if ($doublons.Count -gt 0) {
    Write-Host "0. D'autres copies du bundle existent :" -ForegroundColor Yellow
    $doublons | ForEach-Object { Write-Host "     $_" }
    Write-Host "   AutoCAD n'en charge qu'UNE. Elles vont etre retirees."
    foreach ($b in $doublons) {
        try { Remove-Item -LiteralPath $b -Recurse -Force; Write-Host "   retire : $b" }
        catch { Write-Host "   IMPOSSIBLE de retirer $b" -ForegroundColor Red
                Write-Host "   (relancez PowerShell en administrateur)" -ForegroundColor Red }
    }
}

if (Get-Process -Name acad -ErrorAction SilentlyContinue) {
    Write-Host "AutoCAD est OUVERT. Fermez-le : il tient les DLL et la copie" -ForegroundColor Red
    Write-Host "echouerait a moitie, ce qui donne exactement le meme symptome."
    exit 1
}

Write-Host "1. Deblocage de l'archive"
Unblock-File -LiteralPath $Zip

Write-Host "2. Retrait de l'ancienne version"
if (Test-Path -LiteralPath $cible) { Remove-Item -LiteralPath $cible -Recurse -Force }
New-Item -ItemType Directory -Force -Path $base | Out-Null

Write-Host "3. Extraction dans $base"
Expand-Archive -LiteralPath $Zip -DestinationPath $base -Force

Write-Host "4. Deblocage des fichiers extraits"
Get-ChildItem -LiteralPath $cible -Recurse -File | Unblock-File

$xml = Join-Path $cible "PackageContents.xml"
if (-not (Test-Path -LiteralPath $xml)) {
    Write-Host "PackageContents.xml n'est pas a $xml : l'archive s'est extraite" -ForegroundColor Red
    Write-Host "avec un dossier de trop. Deplacez le dossier AutoCADExtensions.bundle"
    Write-Host "pour que ce fichier soit exactement la."
    exit 1
}

$dll = Get-ChildItem -LiteralPath (Join-Path $cible "Contents") -Recurse -Filter *.dll
Write-Host ""
Write-Host "Installe : $cible" -ForegroundColor Green
Write-Host "$($dll.Count) DLL en place. Redemarrez AutoCAD."
Write-Host "Au demarrage, la ligne de commande doit afficher la banniere AROD."
Write-Host "Si elle ne s'affiche pas, tapez APPAUTOLOADER pour voir ce qu'AutoCAD"
Write-Host "a charge, et dites-moi ce qu'il repond."
