param([int]$HttpsPort = 7243, [int]$HttpPort = 5243, [ValidateSet('Release','Debug')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts\qa'
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
$statePath = Join-Path $artifacts 'session.json'
if (Test-Path -LiteralPath $statePath) { throw 'Run scripts/Stop-QA.ps1 before starting another QA session.' }
$exe = Join-Path $root "src\Client.Web\bin\$Configuration\net10.0\OnlineStore.Web.exe"
if (!(Test-Path -LiteralPath $exe)) { throw "Build src/Client.Web in $Configuration configuration first." }
$database = 'NovaStoreTests_' + [guid]::NewGuid().ToString('N')
$connection = [System.Data.SqlClient.SqlConnection]::new('Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true')
$connection.Open()
try {
    # Execute the shipped installation script only after substituting its database
    # name with a generated, validated test name. No customer database is selected.
    $sql = (Get-Content (Join-Path $root 'Database\OnlineStore_Schema_and_Seed.sql') -Raw).Replace('OnlineStoreDb', $database)
    if ($sql.Contains('OnlineStoreDb') -or $database -notmatch '^NovaStoreTests_[a-f0-9]{32}$') { throw 'Unsafe QA database name.' }
    foreach ($batch in [regex]::Split($sql, '(?im)^\s*GO\s*\r?$')) {
        if ([string]::IsNullOrWhiteSpace($batch)) { continue }
        $command = $connection.CreateCommand(); $command.CommandTimeout = 120; $command.CommandText = $batch
        try { [void]$command.ExecuteNonQuery() } finally { $command.Dispose() }
    }
} finally { $connection.Dispose() }
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousConnection = $env:ConnectionStrings__DefaultConnection
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=$database;Integrated Security=true;TrustServerCertificate=true"
    # QA must never use real email/Google credentials or RabbitMQ queues.
    $process = Start-Process -FilePath $exe -WorkingDirectory (Join-Path $root 'src\Client.Web') -WindowStyle Hidden -PassThru -ArgumentList @('--urls', "https://localhost:$HttpsPort;http://localhost:$HttpPort", '--DevelopmentTools:SeedDemoData=false', '--Email:Host=', '--Authentication:Google:Enabled=false', '--GoogleMaps:Enabled=false', '--Integration:Transport=OutboxOnly') -RedirectStandardOutput (Join-Path $artifacts 'server.log') -RedirectStandardError (Join-Path $artifacts 'server-error.log')
    @{ Database = $database; ProcessId = $process.Id; Executable = $exe; Configuration = $Configuration; StartedAtUtc = $process.StartTime.ToUniversalTime().ToString('o'); Url = "https://localhost:$HttpsPort" } | ConvertTo-Json | Set-Content -LiteralPath $statePath
    Write-Output "QA database: $database"
    Write-Output "QA URL: https://localhost:$HttpsPort"
    Write-Output 'Cleanup: .\scripts\Stop-QA.ps1'
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    $env:ConnectionStrings__DefaultConnection = $previousConnection
}
