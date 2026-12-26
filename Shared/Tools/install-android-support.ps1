# Project GF — One-Command Unity 6 (6000.7.1f1) Android Build Support Installer
# Installs official Unity modules:
#   - android (Android Build Support)
#   - android-open-jdk-17.0.21.1+2 (OpenJDK 17)
#   - android-sdk-ndk-tools (NDK r27c, CMake, Build Tools 36.0.0, Platform Tools, Platforms 34/36/37, Command Line Tools)
# Cost: ₹0 (Free official Unity modules) | Download: ~2.98 GB | Disk: ~10.6 GB

param(
    [string]$EditorVersion = "6000.7.1f1",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

$Candidates = @(
    "$env:LOCALAPPDATA\Unity\bin\unity.exe",
    "$env:LOCALAPPDATA\Packages\UnityTechnologies.UnityHub_2vrhnee42bhxm\LocalCache\Local\Unity\bin\unity.exe"
)

$UnityCli = $Candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $UnityCli) {
    $Found = Get-ChildItem "$env:LOCALAPPDATA\Packages\*Unity*" -ErrorAction SilentlyContinue | ForEach-Object {
        Get-ChildItem "$($_.FullName)\LocalCache\Local" -Recurse -Filter "unity.exe" -ErrorAction SilentlyContinue
    } | Select-Object -First 1
    if ($Found) { $UnityCli = $Found.FullName }
}

if (-not $UnityCli) {
    Write-Error "Unity CLI (unity.exe) not found. Please open Unity Hub -> Installs -> 6000.7.1f1 (Gear Icon) -> Add modules -> Android Build Support."
    exit 1
}

Write-Host "Using Unity CLI: $UnityCli" -ForegroundColor Cyan

$RunningEditors = Get-Process -Name "Unity" -ErrorAction SilentlyContinue
if ($RunningEditors) {
    Write-Warning "Unity Editor is currently open (PID(s): $($RunningEditors.Id -join ', ')). Please save and close open Unity Editor windows before or immediately after installing modules so AndroidPlayer loads cleanly."
}

$ArgsList = @(
    "install-modules",
    "--editor-version", $EditorVersion,
    "-m", "android",
    "--cm",
    "--accept-eula",
    "-y",
    "--no-color"
)

if ($DryRun) {
    $ArgsList += "--dry-run"
    Write-Host "Running dry-run check for Unity $EditorVersion Android Build Support..." -ForegroundColor Yellow
} else {
    Write-Host "Installing Android Build Support + OpenJDK + Android SDK/NDK for Unity $EditorVersion..." -ForegroundColor Green
    Write-Host "NOTE: Windows may show a UAC Administrator prompt when deploying to C:\Program Files\Unity\Hub\Editor\$EditorVersion." -ForegroundColor Yellow
}

& $UnityCli @ArgsList
exit $LASTEXITCODE
