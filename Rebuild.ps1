param([switch]$ModelOnly,[switch]$QA)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
    $python=Get-Command python -CommandType Application -ErrorAction Stop | Select-Object -First 1
    & $python.Source -B -c "import sys;assert sys.version_info[:2]>=(3,10),'Python 3.10 or newer is required'"
    if($LASTEXITCODE -ne 0){throw 'No usable Python 3.10 or later found.'}
    & .\art\Make.ps1
    & $python.Source -B .\rig\build.py
    if($LASTEXITCODE -ne 0){throw 'MOC3 build failed.'}
    if(-not $ModelOnly){ & .\build.ps1 -QA:$QA }
}finally{Pop-Location}
