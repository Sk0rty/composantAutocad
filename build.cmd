@echo off
setlocal enabledelayedexpansion
rem ---------------------------------------------------------------------------
rem  Compile l'extension AutoCAD pour LES TROIS socles .NET, et rappelle quelle
rem  DLL donner a NETLOAD selon ta version d'AutoCAD.
rem
rem  AutoCAD a change de socle en cours de route. Un plugin compile pour le
rem  mauvais socle NE SE CHARGE PAS, souvent sans message clair :
rem
rem      AutoCAD 2021 a 2024   -> .NET Framework 4.8  -> net48
rem      AutoCAD 2025 et 2026  -> .NET 8              -> net8.0-windows
rem      AutoCAD 2027          -> .NET 10             -> net10.0-windows
rem
rem  Ta version : dans AutoCAD, tape sur la ligne de commande
rem      (getvar "ACADVER")
rem  24.0-24.3 = 2021-2024   25.0 = 2025   25.1 = 2026   26.0 = 2027
rem
rem  Plus simple que tout ca : installer-bundle.cmd installe l'extension en
rem  chargement automatique, et c'est AutoCAD qui choisit la bonne DLL.
rem
rem  Usage : build.cmd [Debug|Release] ["C:\Program Files\Autodesk\AutoCAD 2024\"]
rem  Le second argument force une installation locale au lieu des assemblies NuGet.
rem ---------------------------------------------------------------------------
cd /d "%~dp0"

set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Release"
set "ACAD=%~2"

set "ARGS=-c %CONFIG%"
if not "%ACAD%"=="" set "ARGS=%ARGS% -p:AcadDir=%ACAD%"

echo.
echo === Compilation (%CONFIG%) : net48 + net8.0-windows + net10.0-windows ===
echo.

where dotnet >nul 2>&1
if %ERRORLEVEL%==0 (
    dotnet build AutoCADExtensions\AutoCADExtensions.csproj %ARGS%
    goto :apres
)

rem Pas de SDK .NET : on retombe sur le MSBuild de Visual Studio.
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" (
    echo Ni "dotnet" ni Visual Studio n'ont ete trouves.
    echo Installe le SDK .NET ^(https://dotnet.microsoft.com/download^) ou Visual Studio,
    echo puis relance ce script.
    goto :fin
)
for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do set "MSBUILD=%%i"
if "%MSBUILD%"=="" (
    echo MSBuild introuvable dans l'installation Visual Studio detectee.
    goto :fin
)
"%MSBUILD%" AutoCADExtensions\AutoCADExtensions.csproj -restore %ARGS%

:apres
if not %ERRORLEVEL%==0 (
    echo.
    echo === ECHEC de la compilation ===
    goto :fin
)

echo.
echo === Compilation reussie ===
echo.
echo Dans AutoCAD : commande NETLOAD, puis le fichier correspondant a TA version.
echo Si tu ne la connais pas : tape (getvar "ACADVER") dans AutoCAD.
echo.
echo   AutoCAD 2021-2024  (ACADVER 24.0 a 24.3) :
echo      %~dp0AutoCADExtensions\bin\%CONFIG%\net48\AutoCADExtensions.dll
echo.
echo   AutoCAD 2025 et 2026 (ACADVER 25.0 ou 25.1) :
echo      %~dp0AutoCADExtensions\bin\%CONFIG%\net8.0-windows\AutoCADExtensions.dll
echo.
echo   AutoCAD 2027       (ACADVER 26.0) :
echo      %~dp0AutoCADExtensions\bin\%CONFIG%\net10.0-windows\AutoCADExtensions.dll
echo.
echo Puis tape AIDE pour la liste des commandes.

:fin
echo.
pause
