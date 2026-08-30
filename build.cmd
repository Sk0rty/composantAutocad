@echo off
setlocal enabledelayedexpansion
rem ---------------------------------------------------------------------------
rem  Compile l'extension AutoCAD et rappelle le chemin a donner a NETLOAD.
rem  Double-clic, ou depuis une invite de commandes : build.cmd [Debug|Release]
rem
rem  Le .csproj detecte tout seul l'installation d'AutoCAD (2021 a 2026). Si la
rem  tienne est ailleurs, passe le chemin (barre finale comprise) :
rem      build.cmd Release "D:\Autodesk\AutoCAD 2024\"
rem ---------------------------------------------------------------------------
cd /d "%~dp0"

set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Release"
set "ACAD=%~2"

set "ARGS=-c %CONFIG%"
if not "%ACAD%"=="" set "ARGS=%ARGS% -p:AcadDir=%ACAD%"

echo.
echo === Compilation (%CONFIG%) ===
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

set "DLL=%~dp0AutoCADExtensions\bin\%CONFIG%\net48\AutoCADExtensions.dll"
echo.
echo === Compilation reussie ===
echo.
echo Dans AutoCAD : commande NETLOAD, puis ce fichier :
echo    %DLL%
echo.
echo Puis tape AIDE pour la liste des commandes.

:fin
echo.
pause
