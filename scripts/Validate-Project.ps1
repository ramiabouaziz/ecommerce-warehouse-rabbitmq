[CmdletBinding()]
param([switch]$CreateDatabase, [switch]$Clean, [switch]$SqlTests)
$ErrorActionPreference = 'Stop'
function Invoke-Checked {
    param([string[]]$Arguments)
    Write-Host ("dotnet " + ($Arguments -join ' ')) -ForegroundColor Cyan
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Command failed (exit $LASTEXITCODE): dotnet $($Arguments -join ' ')" }
}
Push-Location (Split-Path $PSScriptRoot -Parent)
$previousPackages = $env:NUGET_PACKAGES
$previousTestSql = $env:NOVASTORE_TEST_SQL
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET 10 SDK not found. Install it and open a new terminal.' }
    if (-not (Get-Command node -ErrorAction SilentlyContinue)) { throw 'Node 22+ is needed for frontend QA only. No npm install is required.' }
    if ($Clean) {
        $workspace = [IO.Path]::GetFullPath($PWD.Path).TrimEnd('\')
        foreach ($project in @('src\Client.Web','src\Warehouse.Web','src\Shared.Contracts','src\Shared.Messaging','tests\OnlineStore.Tests')) {
            foreach ($output in @('bin','obj')) {
                $target = [IO.Path]::GetFullPath((Join-Path $workspace "$project\$output"))
                if (!$target.StartsWith($workspace + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe build cleanup target.' }
                if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
            }
        }
        # A private fresh cache avoids deleting packages used by other projects.
        $env:NUGET_PACKAGES = Join-Path ([IO.Path]::GetTempPath()) ('nova-qa-nuget-' + [guid]::NewGuid().ToString('N'))
        Write-Host "Fresh NuGet cache: $env:NUGET_PACKAGES"
    }
    if ($SqlTests) { $env:NOVASTORE_TEST_SQL = 'Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true' }
    Invoke-Checked -Arguments @('--info')
    if ($Clean) { Invoke-Checked -Arguments @('restore', 'EcommerceWarehouse.slnx', '--force', '--no-http-cache') }
    else { Invoke-Checked -Arguments @('restore', 'EcommerceWarehouse.slnx') }
    Invoke-Checked -Arguments @('tool', 'restore')
    Invoke-Checked -Arguments @('build', 'EcommerceWarehouse.slnx', '--configuration', 'Release', '--no-restore')
    Invoke-Checked -Arguments @('test', 'EcommerceWarehouse.slnx', '--configuration', 'Release', '--no-build', '--logger', 'trx', '--results-directory', 'TestResults')
    foreach ($project in @('src/Client.Web','src/Warehouse.Web')) {
        Invoke-Checked -Arguments @('ef', 'migrations', 'has-pending-model-changes', '--project', $project, '--startup-project', $project, '--configuration', 'Release', '--no-build')
    }
    foreach ($script in Get-ChildItem 'src/Client.Web/wwwroot/js/*.js','src/Warehouse.Web/wwwroot/js/*.js') {
        & node --check $script.FullName
        if ($LASTEXITCODE -ne 0) { throw "JavaScript syntax check failed: $($script.Name)" }
    }
    & node --test tests/frontend.test.cjs tests/location.test.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Frontend tests failed.' }
    if ($CreateDatabase) {
        Write-Host 'Applying migrations to the database configured in appsettings/user-secrets/environment. Verify that connection before using -CreateDatabase.' -ForegroundColor Yellow
        Invoke-Checked -Arguments @('ef', 'database', 'update', '--project', 'src/Client.Web', '--startup-project', 'src/Client.Web', '--configuration', 'Release', '--no-build')
    }
    Write-Host 'Requested checks completed. Inspect the test report for deliberately skipped SQL tests. Run the browser demo separately.' -ForegroundColor Green
} finally { $env:NUGET_PACKAGES=$previousPackages; $env:NOVASTORE_TEST_SQL=$previousTestSql; Pop-Location }
