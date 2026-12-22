param([switch]$SecretsOnly, [switch]$TestDatabase, [switch]$RoomLayout)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
function New-LocalPassword {
    $bytes = New-Object byte[] 30
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return [Convert]::ToBase64String($bytes) + 'aA9!'
}
if (!(Test-Path '.env')) {
    @('POSTGRES_PASSWORD','MIGRATION_PASSWORD','IDENTITY_PASSWORD','HOTEL_PASSWORD','OBSERVER_PASSWORD') |
        ForEach-Object { "$_=$(New-LocalPassword)" } | Set-Content .env -Encoding ascii
}
if (!(Test-Path '.local')) { New-Item -ItemType Directory .local | Out-Null }
if (!(Test-Path '.local/staff.env')) {
    @('ClientSecret','ManagerA','ManagerB','Viewer') |
        ForEach-Object { "$_=$(New-LocalPassword)" } | Set-Content .local/staff.env -Encoding ascii
}
foreach ($key in 'Desk','Supervisor','Inspector','Worker','WorkerTwo','Maintenance') {
    if (!(Select-String -Path '.local/staff.env' -Pattern "^$key=" -Quiet)) {
        Add-Content .local/staff.env "$key=$(New-LocalPassword)" -Encoding ascii
    }
}
if ($SecretsOnly) { return }
docker compose up -d --wait
if ($LASTEXITCODE) { throw 'PostgreSQL did not become healthy' }
. "$PSScriptRoot/Local-Environment.ps1" -TestDatabase:$TestDatabase -Role Setup
if ($RoomLayout) { $settingsForProcess['Seed__RoomLayout'] = 'true' }
Invoke-LocalDotnet 'run --project src/SecureManagement.Api --no-launch-profile -- --initialize'
