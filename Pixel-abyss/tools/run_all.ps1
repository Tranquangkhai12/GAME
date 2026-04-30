# run_all.ps1

$ErrorActionPreference = "Stop"

function Run-Step {
    param($StepName, $Mode)
    Write-Host "==============================" -ForegroundColor Cyan
    Write-Host "STEP: $StepName" -ForegroundColor Cyan
    Write-Host "==============================" -ForegroundColor Cyan
    
    # Call run_unity.ps1 in the same directory as this script
    $ScriptPath = Join-Path $PSScriptRoot "run_unity.ps1"
    
    # We use & to invoke the script. PowerShell exit codes from scripts need to be checked.
    & $ScriptPath -mode $Mode
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Step '$StepName' failed with exit code $LASTEXITCODE"
    }
}

try {
    Run-Step -StepName "EditMode Tests" -Mode "editmode"
    Run-Step -StepName "PlayMode Tests" -Mode "playmode"
    Run-Step -StepName "Windows Build"  -Mode "build"

    Write-Host "`nAll steps passed successfully!" -ForegroundColor Green
    exit 0
} catch {
    Write-Host "`nPipeline failed." -ForegroundColor Red
    Write-Host $_ -ForegroundColor Red
    exit 1
}
