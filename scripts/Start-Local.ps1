param(
    [Parameter(Mandatory=$true)][ValidateSet('Api','Web')]$App,
    [switch]$TestDatabase
)
. "$PSScriptRoot/Local-Environment.ps1" -TestDatabase:$TestDatabase -Role $App
Invoke-LocalDotnet "run --project src/SecureManagement.$App --no-launch-profile"
