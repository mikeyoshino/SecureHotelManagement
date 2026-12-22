# Run in a new PowerShell session after creating local credentials.
$ErrorActionPreference = 'Stop'
$original = $env:ConnectionStrings__Migration
. "$PSScriptRoot/../../scripts/Local-Environment.ps1" -Role Setup
if ($env:ConnectionStrings__Migration -ne $original) { throw 'Setup leaked a database password into the calling shell' }
if (!$settingsForProcess['ConnectionStrings__Migration']) { throw 'Setup needs a migration connection' }
if (!$settingsForProcess['ConnectionStrings__Provisioning']) { throw 'Setup needs a provisioning connection' }
. "$PSScriptRoot/../../scripts/Local-Environment.ps1" -Role Api
if ($settingsForProcess.Keys -match '^ConnectionStrings__(Migration|Provisioning|AuditTest)$') {
    throw 'API inherited elevated credentials'
}
. "$PSScriptRoot/../../scripts/Local-Environment.ps1" -Role Web
if ($settingsForProcess.Keys -match '^(ConnectionStrings|Seed)__') { throw 'Web inherited privileged credentials' }
if (!$settingsForProcess['Oidc__ClientSecret']) { throw 'Missing OIDC client credentials' }
