#requires -Version 7.4
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$project = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\Warehouse.Web'
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET SDK is required.' }

# Mask input and send JSON through stdin so the key is absent from command history
# and process arguments. .NET user-secrets stores it outside the repository.
$secret = Read-Host 'Paste your Gemini API key (input is hidden)' -AsSecureString
$key = [Net.NetworkCredential]::new('', $secret).Password.Trim()
try {
    if ([string]::IsNullOrWhiteSpace($key)) { throw 'No key entered; nothing changed.' }
    @{ 'Gemini:ApiKey' = $key } | ConvertTo-Json -Compress | & dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Saving the Gemini key failed.' }
    Write-Output 'Gemini key saved outside Git. Restart Warehouse, then request restock advice in Reports.'
} finally {
    $key = $null
    $secret.Dispose()
}
