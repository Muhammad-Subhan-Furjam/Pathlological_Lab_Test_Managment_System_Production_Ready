@echo off
title Pasha Lab - Laboratory Management System
echo ============================================================
echo Starting Pasha Lab Diagnostic ^& Laboratory Management System...
echo ============================================================

if exist "%~dp0dist\PashaLabsPro.exe" (
    cd /d "%~dp0dist"
    start "" "PashaLabsPro.exe"
    exit /b 0
)

if exist "%~dp0dist\PathoLabPro.exe" (
    cd /d "%~dp0dist"
    start "" "PathoLabPro.exe"
    exit /b 0
)

if exist "C:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist\PashaLabsPro.exe" (
    cd /d "C:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist"
    start "" "PashaLabsPro.exe"
    exit /b 0
)

cd /d "C:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\PathoLabProCSharp\bin\Debug\net10.0-windows"
if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" (
    start "" "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" "PathoLabPro.dll"
    exit /b 0
)

start "" dotnet "PathoLabPro.dll"
