param([Parameter(Mandatory=$true)][string]$OutputPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$connectionString = $null
foreach ($file in @((Join-Path $root 'src\Client.Web\appsettings.json'), (Join-Path $root 'src\Client.Web\appsettings.Development.json'), (Join-Path $env:APPDATA 'Microsoft\UserSecrets\nova-online-store-member1\secrets.json'))) {
    if (Test-Path -LiteralPath $file) {
        $config = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($null -ne $config.ConnectionStrings.DefaultConnection) { $connectionString = $config.ConnectionStrings.DefaultConnection }
        if ($null -ne $config.'ConnectionStrings:DefaultConnection') { $connectionString = $config.'ConnectionStrings:DefaultConnection' }
    }
}
foreach ($variable in @(Get-ChildItem Env: | Where-Object { $_.Name -match '^(ConnectionStrings(__|:)DefaultConnection|SQLCONNSTR_DefaultConnection|SQLAZURECONNSTR_DefaultConnection|CUSTOMCONNSTR_DefaultConnection)$' })) { $connectionString = $variable.Value }
Add-Type -AssemblyName System.Data
$connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
$connection.Open()
if ($connection.Database -ne 'OnlineStoreDb') { $connection.Dispose(); throw 'Expected existing OnlineStoreDb; refusing another database.' }
$transaction = $null
function Read-Json([string]$sql) {
    $command = $connection.CreateCommand(); $command.CommandText = $sql; $command.CommandTimeout = 60
    if ($null -ne $script:transaction) { $command.Transaction = $script:transaction }
    $reader = $command.ExecuteReader(); $builder = New-Object System.Text.StringBuilder
    try { while ($reader.Read()) { [void]$builder.Append($reader.GetString(0)) } } finally { $reader.Dispose(); $command.Dispose() }
    if ($builder.Length -eq 0) { return '[]' }; return $builder.ToString()
}
function Get-Audit {
    $tables = Read-Json "SELECT s.name AS [Schema],t.name AS [Name] FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name FOR JSON PATH" | ConvertFrom-Json
    $result = @()
    foreach ($table in $tables) {
        $tableName = "[$($table.Schema)].[$($table.Name)]"
        $columns = Read-Json "SELECT c.name AS [Name] FROM sys.columns c WHERE c.object_id=OBJECT_ID('$tableName') ORDER BY c.column_id FOR JSON PATH" | ConvertFrom-Json
        $keys = Read-Json "SELECT c.name AS [Name] FROM sys.indexes i JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID('$tableName') AND i.is_primary_key=1 ORDER BY ic.key_ordinal FOR JSON PATH" | ConvertFrom-Json
        if (!$keys) { throw "No stable primary key for audit: $tableName" }
        $protectedColumns = @($columns | ForEach-Object { "[$($_.Name)]" })
        $order = ($keys | ForEach-Object { "[$($_.Name)]" }) -join ','
        $json = Read-Json "SELECT $($protectedColumns -join ',') FROM $tableName ORDER BY $order FOR JSON PATH, INCLUDE_NULL_VALUES"
        $sha = [System.Security.Cryptography.SHA256]::Create()
        try { $hash = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($json))).Replace('-','') } finally { $sha.Dispose() }
        $result += [pscustomobject]@{Table=$tableName; Rows=@($json | ConvertFrom-Json | ForEach-Object { $_ }).Count; ProtectedDataSHA256=$hash}
    }
    return $result
}
try { $transaction=$connection.BeginTransaction([System.Data.IsolationLevel]::Serializable); $result=Get-Audit; $transaction.Commit(); $result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $OutputPath -Encoding UTF8; Write-Output "Fingerprinted all columns in $($result.Count) tables." } finally { if($transaction){$transaction.Dispose()}; $connection.Dispose() }
