#requires -Version 7.4
[CmdletBinding()]
param([ValidateSet('Both','Store','Warehouse')][string]$App = 'Both', [switch]$PrepareOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$runtime = Join-Path $root 'artifacts\full-demo'
$stateFile = Join-Path $runtime 'session.json'
New-Item -ItemType Directory -Force $runtime | Out-Null

function Invoke-CheckedDotnet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet command failed: $($Arguments -join ' ')" }
}
function Open-Master {
    $connection = [System.Data.SqlClient.SqlConnection]::new('Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true')
    $connection.Open()
    return $connection
}
function Save-State { $script:state | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $stateFile -Encoding utf8 }

Push-Location $root
try {
    foreach ($exe in @('src\Client.Web\bin\Release\net10.0\OnlineStore.Web.exe', 'src\Warehouse.Web\bin\Release\net10.0\Warehouse.Web.exe')) {
        if (!(Test-Path -LiteralPath (Join-Path $root $exe))) { throw 'Build EcommerceWarehouse.slnx in Release configuration first.' }
    }
    if (Test-Path -LiteralPath $stateFile) {
        $script:state = Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json -AsHashtable
    } else {
        $id = [guid]::NewGuid().ToString('N')
        $script:state = @{
            Root=$root; RunId=$id; StoreDatabase="NovaDemoStore_$id"; WarehouseDatabase="NovaDemoWarehouse_$id"
            VirtualHost="nova-demo-$id"; AdminEmail='admin@nova.local'
            StoreUrl='https://localhost:7143'; WarehouseUrl='https://localhost:53006'
            StoreInitialized=$false; WarehouseInitialized=$false; Processes=@{}
        }
        Save-State
    }
    if ($state.Root -ne $root -or $state.RunId -notmatch '^[a-f0-9]{32}$' -or
        $state.StoreDatabase -ne "NovaDemoStore_$($state.RunId)" -or
        $state.WarehouseDatabase -ne "NovaDemoWarehouse_$($state.RunId)" -or
        $state.VirtualHost -ne "nova-demo-$($state.RunId)") { throw 'Invalid demo session; refusing database or process operations.' }

    if (!$state.StoreInitialized) {
        $connection = Open-Master
        try {
            $command=$connection.CreateCommand(); $command.CommandText='SELECT DB_ID(@name)'; [void]$command.Parameters.AddWithValue('@name',$state.StoreDatabase)
            $existing=$command.ExecuteScalar(); $command.Dispose()
            if ($existing -isnot [DBNull]) { throw 'The uninitialized demo store already exists. Inspect it before continuing; it will not be reset.' }
            # Only a new, generated demo database receives the installation SQL.
            $sql=(Get-Content 'Database\OnlineStore_Schema_and_Seed.sql' -Raw).Replace('OnlineStoreDb',$state.StoreDatabase)
            if ($sql.Contains('OnlineStoreDb')) { throw 'Existing-store database name remained in demo SQL.' }
            foreach ($batch in [regex]::Split($sql,'(?im)^\s*GO\s*\r?$')) {
                if ([string]::IsNullOrWhiteSpace($batch)) { continue }
                $command=$connection.CreateCommand(); $command.CommandTimeout=120; $command.CommandText=$batch
                try { [void]$command.ExecuteNonQuery() } finally { $command.Dispose() }
            }
        } finally { $connection.Dispose() }
        $state.StoreInitialized=$true; Save-State
    }
    if (!$state.WarehouseInitialized) {
        $connection="Server=(localdb)\MSSQLLocalDB;Database=$($state.WarehouseDatabase);Integrated Security=true;TrustServerCertificate=true"
        Invoke-CheckedDotnet -Arguments @('ef','database','update','--project','src/Warehouse.Web','--configuration','Release','--no-build','--connection',$connection)
        $state.WarehouseInitialized=$true; Save-State
    }

    if ($PrepareOnly) { Write-Output 'Isolated demo databases are prepared; no apps have been started.'; return }

    # The dedicated vhost prevents this demo from consuming another installation's messages.
    $brokerCredential=[pscredential]::new('guest',(ConvertTo-SecureString 'guest' -AsPlainText -Force))
    $brokerArgs=@{Authentication='Basic';Credential=$brokerCredential;AllowUnencryptedAuthentication=$true;ContentType='application/json';TimeoutSec=10}
    $vhost=[uri]::EscapeDataString($state.VirtualHost)
    $null=Invoke-RestMethod @brokerArgs -Uri "http://localhost:15672/api/vhosts/$vhost" -Method Put -Body '{}'
    $null=Invoke-RestMethod @brokerArgs -Uri "http://localhost:15672/api/permissions/$vhost/guest" -Method Put -Body '{"configure":".*","write":".*","read":".*"}'

    $apps = if ($App -eq 'Both') { @('Store','Warehouse') } else { @($App) }
    foreach ($component in $apps) {
        $isStore=$component -eq 'Store'
        $contentRoot=Join-Path $root $(if($isStore){'src\Client.Web'}else{'src\Warehouse.Web'})
        $executable=Join-Path $contentRoot $(if($isStore){'bin\Release\net10.0\OnlineStore.Web.exe'}else{'bin\Release\net10.0\Warehouse.Web.exe'})
        $record=$state.Processes[$component]
        if ($record) {
            $running=Get-Process -Id $record.ProcessId -ErrorAction SilentlyContinue
            if ($running -and $running.Path -eq $executable -and $running.StartTime.ToUniversalTime().Ticks -eq ([datetime]$record.StartedAtUtc).ToUniversalTime().Ticks) {
                Write-Output "$component is already running."
                continue
            }
        }
        $ports=if($isStore){@(7143,5143)}else{@(53006,53007)}
        foreach($port in $ports) {
            if (Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue) { throw "Port $port is already in use; no existing process was stopped." }
        }
        $environment=@{
            ASPNETCORE_ENVIRONMENT='Development'; Integration__Transport='RabbitMq'
            RabbitMq__HostName='localhost'; RabbitMq__Port='5672'; RabbitMq__VirtualHost=$state.VirtualHost
            RabbitMq__UserName='guest'; RabbitMq__Password='guest'; DevelopmentTools__SeedDemoData='false'
        }
        if($isStore) {
            $environment.ConnectionStrings__DefaultConnection="Server=(localdb)\MSSQLLocalDB;Database=$($state.StoreDatabase);Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=False"
        } else {
            $environment.ConnectionStrings__WarehouseConnection="Server=(localdb)\MSSQLLocalDB;Database=$($state.WarehouseDatabase);Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=False"
            $environment.InitialAdmin__Email=$state.AdminEmail
            $environment.InitialAdmin__Password='NovaDemo!2026'
        }
        $stamp=Get-Date -Format 'yyyyMMdd-HHmmss-fff'
        $log=Join-Path $runtime "$component-$stamp.log"
        $errorLog=Join-Path $runtime "$component-$stamp-error.log"
        $process=Start-Process -FilePath $executable -WorkingDirectory $contentRoot -WindowStyle Hidden -PassThru -Environment $environment -ArgumentList @('--urls',"https://localhost:$($ports[0]);http://localhost:$($ports[1])") -RedirectStandardOutput $log -RedirectStandardError $errorLog
        $state.Processes[$component]=@{ProcessId=$process.Id;Executable=$executable;StartedAtUtc=$process.StartTime.ToUniversalTime().ToString('o');Log=$log;ErrorLog=$errorLog}
        Save-State
        $ready=$false
        for($attempt=0;$attempt -lt 20;$attempt++) {
            if($process.HasExited) { throw "$component exited. Read $log and $errorLog." }
            try {
                $health=Invoke-RestMethod "https://localhost:$($ports[0])/health" -TimeoutSec 2
                if($health.status -eq 'Healthy') { $ready=$true; break }
            } catch { Start-Sleep -Milliseconds 400 }
        }
        if(!$ready) { throw "$component did not become healthy. Inspect $log." }
        Write-Output "$component ready: https://localhost:$($ports[0])"
    }
    Write-Output 'Demo accounts: store demo@nova.local; warehouse admin@nova.local; password NovaDemo!2026.'
    Write-Output 'These generated demo databases are retained for you; OnlineStoreDb is unchanged.'
} finally { Pop-Location }
