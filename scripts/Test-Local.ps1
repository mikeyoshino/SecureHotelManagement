$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Local-Environment.ps1" -TestDatabase -Role Test
$metadata = Invoke-RestMethod 'https://localhost:7241/.well-known/openid-configuration'
if (!$metadata.issuer) { throw 'Start the test API first.' }
$probe = Invoke-RestMethod 'https://localhost:7241/development/test-database'
if ($probe -ne 'hotel_test') { throw 'Refusing to run against a non-test database' }
Invoke-LocalDotnet 'test SecureManagement.slnx'
