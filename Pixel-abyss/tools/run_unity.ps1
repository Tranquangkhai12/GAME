param (
    [string]$mode = "editmode"
)

# 1. Resolve Unity Path
$UnityPath = $env:UNITY_PATH
if (-not $UnityPath) {
    if (Test-Path "tools\unity_path.txt") {
        $UnityPath = Get-Content "tools\unity_path.txt" -Raw
        $UnityPath = $UnityPath.Trim()
    }
}

if (-not $UnityPath -or -not (Test-Path $UnityPath)) {
    Write-Error "Unity executable not found. Set UNITY_PATH env var or populate tools\unity_path.txt"
    exit 1
}

# 2. Prepare Directories
$ProjectRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$LogsDir = Join-Path $ProjectRoot "Logs"
$TestResultsDir = Join-Path $ProjectRoot "TestResults"
$BuildDir = Join-Path $ProjectRoot "Builds\Windows"

New-Item -ItemType Directory -Force -Path $LogsDir | Out-Null
New-Item -ItemType Directory -Force -Path $TestResultsDir | Out-Null
if ($mode -eq "build") {
    New-Item -ItemType Directory -Force -Path $BuildDir | Out-Null
}

# 3. Construct Arguments
$LogFile = Join-Path $LogsDir "$mode.log"
$UnityArgs = @(
    "-batchmode",
    "-nographics",
    "-projectPath", """$ProjectRoot""",
    "-logFile", """$LogFile""",
    "-quit"
)

if ($mode -eq "editmode") {
    $TestResultFile = Join-Path $TestResultsDir "editmode.xml"
    $UnityArgs += "-runTests"
    $UnityArgs += "-testPlatform", "editmode"
    $UnityArgs += "-testResults", """$TestResultFile"""
}
elseif ($mode -eq "playmode") {
    $TestResultFile = Join-Path $TestResultsDir "playmode.xml"
    $UnityArgs += "-runTests"
    $UnityArgs += "-testPlatform", "playmode"
    $UnityArgs += "-testResults", """$TestResultFile"""
}
elseif ($mode -eq "build") {
    $UnityArgs += "-executeMethod", "BuildScript.BuildWindows"
}
else {
    Write-Error "Unknown mode: $mode"
    exit 1
}

# 4. Run Unity
Write-Host "Running Unity in $mode mode..."
Write-Host "Log file: $LogFile"

# Use Start-Process -Wait because Unity is a GUI app and '&' returns immediately
$Process = Start-Process -FilePath $UnityPath -ArgumentList $UnityArgs -Wait -PassThru -NoNewWindow

if ($Process.ExitCode -eq 0) {
    Write-Host "Success!" -ForegroundColor Green
    exit 0
}
else {
    Write-Host "Failed with exit code $($Process.ExitCode)" -ForegroundColor Red
    Write-Host "Check log: $LogFile"
    if (Test-Path $LogFile) {
        Get-Content $LogFile -Tail 20
    }
    exit $Process.ExitCode
}
