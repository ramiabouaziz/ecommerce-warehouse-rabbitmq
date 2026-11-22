param([switch]$SeedDemoData)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    Write-Host 'The SQL schema must already exist. See README. Demo seeding is off unless -SeedDemoData is supplied.' -ForegroundColor Cyan
    & dotnet run --project src/Client.Web --launch-profile https -- "--DevelopmentTools:SeedDemoData=$($SeedDemoData.IsPresent.ToString().ToLowerInvariant())"
    if ($LASTEXITCODE -ne 0) { throw "Application exited with code $LASTEXITCODE. Read the error above and README Troubleshooting." }
} finally { Pop-Location }
