param([ValidateSet('Setup','Api','Web','Test')]$Role, [switch]$TestDatabase)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
function Read-SettingsFile($file) {
    $settings = @{}
    foreach ($line in Get-Content $file) {
        if ($line -match '^([A-Za-z_]+)=(.+)$') { $settings[$Matches[1]] = $Matches[2] }
    }
    return $settings
}
function Invoke-LocalDotnet([string]$Arguments) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = 'dotnet'
    $info.UseShellExecute = $false
    $info.WorkingDirectory = (Get-Location).Path
    $info.Arguments = $Arguments
    foreach ($key in @($info.EnvironmentVariables.Keys)) {
        if ($key -match '^(ConnectionStrings__|Seed__|SM_INTEGRATION|POSTGRES_PASSWORD|MIGRATION_PASSWORD|IDENTITY_PASSWORD|HOTEL_PASSWORD|OBSERVER_PASSWORD)') {
            $info.EnvironmentVariables.Remove($key)
        }
    }
    foreach ($key in $settingsForProcess.Keys) {
        $info.EnvironmentVariables[$key] = $settingsForProcess[$key]
    }
    $process = [Diagnostics.Process]::Start($info)
    try {
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw "dotnet failed with exit code $($process.ExitCode)" }
    } finally { $process.Dispose() }
}
$staff = Read-SettingsFile '.local/staff.env'
$settingsForProcess = @{
    ASPNETCORE_ENVIRONMENT = 'Development'
    DOTNET_ENVIRONMENT = 'Development'
    Oidc__ClientSecret = $staff.ClientSecret
}
if ($Role -eq 'Web') { return }
if ($Role -in 'Setup','Api' -and $env:Seed__RoomLayout -in 'true','false') {
    $settingsForProcess['Seed__RoomLayout'] = $env:Seed__RoomLayout
}
$db = Read-SettingsFile '.env'
$name = if ($TestDatabase) { 'hotel_test' } else { 'hotel' }
$base = "Host=127.0.0.1;Port=55432;Database=$name;Include Error Detail=false"
if ($Role -eq 'Test') {
    if (!$TestDatabase) { throw 'Tests require hotel_test' }
    $settingsForProcess.SM_INTEGRATION = '1'
}
if ($TestDatabase -and $Role -in 'Test','Setup') {
    $settingsForProcess.ConnectionStrings__AuditTest = "$base;Username=sm_observer;Password=$($db.OBSERVER_PASSWORD)"
}
$settingsForProcess.ConnectionStrings__Rooms = "$base;Username=sm_hotel;Password=$($db.HOTEL_PASSWORD)"
$settingsForProcess.ConnectionStrings__Identity = "$base;Username=sm_identity;Password=$($db.IDENTITY_PASSWORD)"
if ($Role -eq 'Setup') {
    $settingsForProcess.ConnectionStrings__Provisioning = "$base;Username=postgres;Password=$($db.POSTGRES_PASSWORD)"
    $settingsForProcess.ConnectionStrings__Migration = "$base;Username=sm_migrate;Password=$($db.MIGRATION_PASSWORD)"
}
if ($Role -in 'Setup','Test') {
    foreach ($key in 'ManagerA','ManagerB','Viewer','Desk','Supervisor','Inspector','Worker','WorkerTwo','Maintenance') {
        $settingsForProcess["Seed__$key"] = $staff[$key]
    }
}
