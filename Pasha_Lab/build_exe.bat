@echo off
setlocal enabledelayedexpansion

echo ============================================================
echo PashaLabsPro - C# Latest (.NET 10) Windows Standalone Builder
echo ============================================================
echo.
echo Select build profile:
echo   [1] Full installer of Pasha Lab     (all tests)
echo   [2] Health test Pasha installer     (29 selected tests)
echo   [3] Full installer of Faseeh Lab    (all tests)
echo   [4] Health test Faseeh installer    (29 selected tests)
echo.
set /p BUILD_CHOICE="Enter choice [1/2/3/4]: "

if "%BUILD_CHOICE%"=="1" (
    set "PROFILE=full"
    set "BRAND=pasha"
    set "TARGET_DIR=PashaLabPro"
    set "APP_EXE_NAME=PashaLabPro"
    set "INSTALLER_NAME=PashaLabPro_Setup.exe"
) else if "%BUILD_CHOICE%"=="2" (
    set "PROFILE=health"
    set "BRAND=pasha"
    set "TARGET_DIR=PashaLabHealth"
    set "APP_EXE_NAME=PashaLabHealth"
    set "INSTALLER_NAME=PashaLabHealth_Setup.exe"
) else if "%BUILD_CHOICE%"=="3" (
    set "PROFILE=full"
    set "BRAND=faseeh"
    set "TARGET_DIR=FaseehLabPro"
    set "APP_EXE_NAME=FaseehLabPro"
    set "INSTALLER_NAME=FaseehLabPro_Setup.exe"
) else if "%BUILD_CHOICE%"=="4" (
    set "PROFILE=health"
    set "BRAND=faseeh"
    set "TARGET_DIR=FaseehLabHealth"
    set "APP_EXE_NAME=FaseehLabHealth"
    set "INSTALLER_NAME=FaseehLabHealth_Setup.exe"
) else (
    echo.
    echo [ERROR] Invalid choice. Please run again and enter 1, 2, 3, or 4.
    pause
    exit /b 1
)

set "PUB_DIR=%~dp0Published_Application\%TARGET_DIR%"
set "SETUP_DIR=%~dp0Setup_Package\%TARGET_DIR%"
if not exist "%PUB_DIR%" mkdir "%PUB_DIR%"
if not exist "%SETUP_DIR%" mkdir "%SETUP_DIR%"

echo.
echo ============================================================
echo Building brand:   %BRAND%
echo Building profile: %PROFILE%
echo App executable:   %APP_EXE_NAME%.exe
echo Publish dir:      %PUB_DIR%
echo Setup dir:        %SETUP_DIR%
echo Installer name:   %INSTALLER_NAME%
echo ============================================================

REM Auto-detect dotnet if not in current shell PATH yet
where dotnet >nul 2>&1
if %errorlevel% neq 0 (
    if exist "C:\Program Files\dotnet\dotnet.exe" (
        set "PATH=C:\Program Files\dotnet;!PATH!"
    ) else if exist "%ProgramFiles%\dotnet\dotnet.exe" (
        set "PATH=%ProgramFiles%\dotnet;!PATH!"
    ) else if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" (
        set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;!PATH!"
    )
)

echo.
echo [1/5] Checking .NET SDK Installation...
dotnet --version
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] .NET SDK is not installed or not found in PATH!
    echo Please install the .NET SDK from: https://dotnet.microsoft.com/download
    echo.
    pause
    exit /b %errorlevel%
)

echo.
echo [2/5] Restoring Solution NuGet Packages...
cd /d "%~dp0"
dotnet restore PathoLabPro.sln
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Failed to restore NuGet dependencies!
    pause
    exit /b %errorlevel%
)

echo.
echo Closing any running instances of %APP_EXE_NAME%.exe / PashaLabsPro.exe / PathoLabPro.exe...
taskkill /F /IM %APP_EXE_NAME%.exe >nul 2>&1
taskkill /F /IM PashaLabsPro.exe >nul 2>&1
taskkill /F /IM PathoLabPro.exe >nul 2>&1
timeout /t 1 /nobreak >nul 2>&1

echo.
echo [3/5] Publishing Standalone Application into %PUB_DIR% (%PROFILE%)...
dotnet publish PathoLabProCSharp\PathoLabProCSharp.csproj -c Release -r win-x64 --self-contained true -p:AssemblyName=%APP_EXE_NAME% -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "%PUB_DIR%"
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Application build and publish failed!
    pause
    exit /b %errorlevel%
)

REM ------------------------------------------------------------
REM Write profile.txt and brand.txt into %PUB_DIR% so
REM the installed app knows its test profile ("full"/"health")
REM and lab letterhead brand ("pasha"/"faseeh").
REM ------------------------------------------------------------
echo.
echo Writing profile.txt and brand.txt to %PUB_DIR%...
>"%PUB_DIR%\profile.txt" echo %PROFILE%
>"%PUB_DIR%\brand.txt" echo %BRAND%

REM ------------------------------------------------------------
REM For the health profile, remove any stale patholab.db from the
REM payload so the app creates a fresh DB and prunes it on first
REM launch. If you want to keep an existing DB, comment out the
REM lines below.
REM ------------------------------------------------------------
if /i "%PROFILE%"=="health" (
    if exist "%PUB_DIR%\patholab.db" (
        echo Removing existing patholab.db for health profile...
        del /F /Q "%PUB_DIR%\patholab.db" >nul 2>&1
    )
)

echo.
echo [4/5] Packaging Payload into Installer_Builder\payload.zip...
powershell -NoProfile -Command "$pub = '%PUB_DIR%'; $rootSetup = '%~dp0Setup_Package'; $zip = '%~dp0Installer_Builder\payload.zip'; if (Test-Path $zip) { Remove-Item $zip -Force }; $items = @((Join-Path $pub '%APP_EXE_NAME%.exe'), (Join-Path $pub 'profile.txt'), (Join-Path $pub 'brand.txt'), (Join-Path $pub 'patholab.db'), (Join-Path $pub 'letterhead_bg.jpg'), (Join-Path $pub 'letterhead_bg_faseeh.jpg'), (Join-Path $pub 'hba1c_chart.png'), (Join-Path $pub 'pasha_logo.png'), (Join-Path $rootSetup 'README_CLIENT.md')) | Where-Object { Test-Path $_ }; Compress-Archive -Path $items -DestinationPath $zip -Force"
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Failed to build payload.zip!
    pause
    exit /b %errorlevel%
)

echo.
echo [5/5] Building Installer into %SETUP_DIR%...
dotnet publish Installer_Builder\PashaLabInstaller.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "%SETUP_DIR%"
if %errorlevel% neq 0 (
    echo.
    echo [WARNING] Installer build encountered an error, but %APP_EXE_NAME%.exe is ready in %PUB_DIR%.
)

REM Rename installer output to profile/brand-specific name in its dedicated directory.
if exist "%SETUP_DIR%\PashaLab_Setup.exe" (
    if exist "%SETUP_DIR%\%INSTALLER_NAME%" del /F /Q "%SETUP_DIR%\%INSTALLER_NAME%" >nul 2>&1
    move /Y "%SETUP_DIR%\PashaLab_Setup.exe" "%SETUP_DIR%\%INSTALLER_NAME%" >nul
)

echo.
echo ============================================================
echo Build Successful!
echo Brand:   %BRAND%
echo Profile: %PROFILE%
echo.
echo 1. Standalone Application: "%PUB_DIR%\%APP_EXE_NAME%.exe"
echo 2. Client Setup Package:   "%SETUP_DIR%\%INSTALLER_NAME%"
echo ============================================================
echo.
pause