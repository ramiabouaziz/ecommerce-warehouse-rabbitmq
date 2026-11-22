$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$statePath = Join-Path $root 'artifacts\qa\session.json'
if (!(Test-Path -LiteralPath $statePath)) { Write-Output 'No QA session to clean up.'; return }
$state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
if ($state.Database -notmatch '^NovaStoreTests_[a-f0-9]{32}$') { throw 'Unsafe QA cleanup prevented.' }
$expectedExe = Join-Path $root 'src\Client.Web\bin\Release\net10.0\OnlineStore.Web.exe'
if ($state.Executable -ne $expectedExe) { throw 'Unexpected QA executable.' }
$process = Get-Process -Id $state.ProcessId -ErrorAction SilentlyContinue
if ($process) {
    if ($process.Path -ne $expectedExe) { throw 'QA process ID has been reused; cleanup stopped.' }
    Stop-Process -Id $process.Id
    $process.WaitForExit()
}
$connection = [System.Data.SqlClient.SqlConnection]::new('Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true')
$connection.Open()
try {
    $command = $connection.CreateCommand()
    # The strict generated-name check above is mandatory before this interpolation.
    $command.CommandText = "IF DB_ID(N'$($state.Database)') IS NOT NULL BEGIN ALTER DATABASE [$($state.Database)] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$($state.Database)]; END"
    [void]$command.ExecuteNonQuery(); $command.Dispose()
} finally { $connection.Dispose() }
Remove-Item -LiteralPath $statePath
Write-Output "Removed only temporary QA database $($state.Database)."
