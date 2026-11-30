#requires -Version 7.4
[CmdletBinding()]
param([ValidateSet('Both','Store','Warehouse')][string]$App = 'Both')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$stateFile=Join-Path $root 'artifacts\full-demo\session.json'
if(!(Test-Path -LiteralPath $stateFile)) { Write-Output 'No full demo session exists.'; return }
$state=Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json -AsHashtable
if($state.Root -ne $root -or $state.RunId -notmatch '^[a-f0-9]{32}$') { throw 'Invalid demo session.' }
$apps=if($App -eq 'Both'){@('Store','Warehouse')}else{@($App)}
foreach($component in $apps) {
    $record=$state.Processes[$component]
    if(!$record){continue}
    $expected=Join-Path $root $(if($component -eq 'Store'){'src\Client.Web\bin\Release\net10.0\OnlineStore.Web.exe'}else{'src\Warehouse.Web\bin\Release\net10.0\Warehouse.Web.exe'})
    $process=Get-Process -Id $record.ProcessId -ErrorAction SilentlyContinue
    if($process) {
        if($record.Executable -ne $expected -or $process.Path -ne $expected -or $process.StartTime.ToUniversalTime().Ticks -ne ([datetime]$record.StartedAtUtc).ToUniversalTime().Ticks){throw 'Recorded process identity changed; refusing to stop it.'}
        Stop-Process -Id $process.Id
        $process.WaitForExit()
    }
    $state.Processes.Remove($component)
}
$state | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $stateFile -Encoding utf8
Write-Output 'Selected demo apps stopped. Databases, RabbitMQ and other applications were preserved.'
