# Project GF — Headless Unity 6 CLI Verifier & Builder for Game-001 (Prism Ricochet)
# Usage:
#   .\Shared\Tools\build-game-001.ps1 -Action Bootstrap
#   .\Shared\Tools\build-game-001.ps1 -Action Test
#   .\Shared\Tools\build-game-001.ps1 -Action Apk
#   .\Shared\Tools\build-game-001.ps1 -Action Aab

param(
    [ValidateSet("Bootstrap", "Test", "Apk", "Aab")]
    [string]$Action = "Test",
    [string]$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$ProjectPath = "C:\Project-GF\Games\Game-001"
$StateDir = "C:\Project-GF\GameFactory\state"
if (-not (Test-Path $StateDir)) { New-Item -ItemType Directory -Path $StateDir | Out-Null }

if (-not (Test-Path $UnityExe)) {
    Write-Error "Unity 6000.7.1f1 executable not found at: $UnityExe"
    exit 1
}

$LogFile = Join-Path $StateDir "unity-game001-$($Action.ToLower()).log"
if (Test-Path $LogFile) { Remove-Item $LogFile -Force -ErrorAction SilentlyContinue }

$UnityArgs = @()

switch ($Action) {
    "Bootstrap" {
        Write-Host "[Project GF] Bootstrapping Game-001 ProjectSettings + MainScene.unity..." -ForegroundColor Cyan
        $UnityArgs = @(
            "-batchmode", "-nographics", "-quit",
            "-projectPath", "`"$ProjectPath`"",
            "-executeMethod", "ProjectGF.PrismRicochet.Editor.PrismRicochetSceneBootstrapper.BootstrapAll",
            "-logFile", "`"$LogFile`""
        )
    }
    "Test" {
        $ResultsXml = Join-Path $StateDir "game001-editmode-results.xml"
        if (Test-Path $ResultsXml) { Remove-Item $ResultsXml -Force }
        Write-Host "[Project GF] Running headless EditMode unit tests for Game-001..." -ForegroundColor Cyan
        $UnityArgs = @(
            "-batchmode", "-nographics",
            "-projectPath", "`"$ProjectPath`"",
            "-runTests", "-testPlatform", "EditMode",
            "-testResults", "`"$ResultsXml`"",
            "-logFile", "`"$LogFile`""
        )
    }
    "Apk" {
        Write-Host "[Project GF] Building Android APK -> Games/Game-001/Builds/Android/PrismRicochet.apk..." -ForegroundColor Green
        $UnityArgs = @(
            "-batchmode", "-nographics", "-quit",
            "-projectPath", "`"$ProjectPath`"",
            "-executeMethod", "ProjectGF.PrismRicochet.Editor.PrismRicochetBuildPipeline.BuildAndroidApk",
            "-logFile", "`"$LogFile`""
        )
    }
    "Aab" {
        Write-Host "[Project GF] Building Android App Bundle -> Games/Game-001/Builds/Android/PrismRicochet.aab..." -ForegroundColor Green
        $UnityArgs = @(
            "-batchmode", "-nographics", "-quit",
            "-projectPath", "`"$ProjectPath`"",
            "-executeMethod", "ProjectGF.PrismRicochet.Editor.PrismRicochetBuildPipeline.BuildAndroidAab",
            "-logFile", "`"$LogFile`""
        )
    }
}

# Note: Unity.exe is a Win32 GUI-subsystem binary; Start-Process -Wait ensures PowerShell blocks synchronously
$Proc = Start-Process -FilePath $UnityExe -ArgumentList $UnityArgs -Wait -PassThru
Write-Host "Unity exited with code $($Proc.ExitCode). Log: $LogFile"
exit $Proc.ExitCode
