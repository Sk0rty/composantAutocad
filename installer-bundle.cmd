@echo off
setlocal enabledelayedexpansion
rem ---------------------------------------------------------------------------
rem  Installe l'extension en CHARGEMENT AUTOMATIQUE : plus besoin de NETLOAD.
rem
rem  Compile les trois socles, assemble le bundle, et le copie dans le dossier
rem  des plugins d'AutoCAD. Au prochain demarrage, AutoCAD choisit tout seul la
rem  DLL qui correspond a sa version -- il n'y a plus rien a choisir.
rem
rem  Usage : installer-bundle.cmd            (pour toi seul,  %APPDATA%)
rem          installer-bundle.cmd machine    (tous les comptes, %PROGRAMDATA%,
rem                                           demande les droits administrateur)
rem ---------------------------------------------------------------------------
cd /d "%~dp0"

set "PORTEE=%~1"
if /I "%PORTEE%"=="machine" (
    set "CIBLE=%PROGRAMDATA%\Autodesk\ApplicationPlugins"
) else (
    set "CIBLE=%APPDATA%\Autodesk\ApplicationPlugins"
)

echo.
echo === 1/3  Compilation des trois socles ===
echo.
where dotnet >nul 2>&1
if not %ERRORLEVEL%==0 (
    echo Le SDK .NET est introuvable. Installe-le ^(https://dotnet.microsoft.com/download^)
    echo ou utilise build.cmd, qui sait retomber sur Visual Studio.
    goto :fin
)
dotnet build AutoCADExtensions\AutoCADExtensions.csproj -c Release
if not %ERRORLEVEL%==0 (
    echo.
    echo === ECHEC de la compilation : rien n'a ete installe ===
    goto :fin
)

echo.
echo === 2/3  Assemblage du bundle ===
echo.
set "SRC=%~dp0AutoCADExtensions.bundle"
set "BIN=%~dp0AutoCADExtensions\bin\Release"

for %%D in (net48 net8 net10) do (
    if exist "%SRC%\Contents\%%D" rmdir /s /q "%SRC%\Contents\%%D"
    mkdir "%SRC%\Contents\%%D"
)
copy /y "%BIN%\net48\AutoCADExtensions.dll"                 "%SRC%\Contents\net48\"  >nul
copy /y "%BIN%\net8.0-windows\AutoCADExtensions.dll"        "%SRC%\Contents\net8\"   >nul
copy /y "%BIN%\net8.0-windows\AutoCADExtensions.deps.json"  "%SRC%\Contents\net8\"   >nul
copy /y "%BIN%\net10.0-windows\AutoCADExtensions.dll"       "%SRC%\Contents\net10\"  >nul
copy /y "%BIN%\net10.0-windows\AutoCADExtensions.deps.json" "%SRC%\Contents\net10\"  >nul
echo   Contents\net48, Contents\net8, Contents\net10 remplis.

echo.
echo === 3/3  Installation dans %CIBLE% ===
echo.
if not exist "%CIBLE%" mkdir "%CIBLE%" 2>nul
if not exist "%CIBLE%" (
    echo Impossible de creer "%CIBLE%".
    echo Avec l'option "machine", relance ce script en tant qu'administrateur.
    goto :fin
)

rem On remplace une installation precedente plutot que de la fusionner : un
rem Contents\ qui garde une DLL d'une ancienne compilation est un piege.
if exist "%CIBLE%\AutoCADExtensions.bundle" rmdir /s /q "%CIBLE%\AutoCADExtensions.bundle"
xcopy "%SRC%" "%CIBLE%\AutoCADExtensions.bundle" /e /i /y /q >nul
if not %ERRORLEVEL%==0 (
    echo La copie a echoue.
    goto :fin
)

echo   Installe : %CIBLE%\AutoCADExtensions.bundle
echo.
echo === Termine ===
echo.
echo Redemarre AutoCAD : l'extension se charge toute seule, tape AIDE.
echo Pour desinstaller, supprime ce dossier :
echo   %CIBLE%\AutoCADExtensions.bundle

:fin
echo.
pause
