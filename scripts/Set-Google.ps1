#requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('SignIn','Location')][string]$Feature)
$ErrorActionPreference='Stop'
$project=Join-Path (Split-Path $PSScriptRoot -Parent) 'src\Client.Web'
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET SDK is required.' }
$secret=$null
$value=$null
$settings=$null
try {
    if ($Feature -eq 'SignIn') {
        Write-Host 'NOVA Google sign-in. Register https://localhost:7143/signin-google as an authorized redirect URI.'
        $clientId=(Read-Host 'Google OAuth Web application client ID').Trim()
        if (!$clientId.EndsWith('.apps.googleusercontent.com')) { throw 'Use a Google OAuth Web application client ID, not an API key.' }
        $secret=Read-Host 'Google OAuth client secret (hidden)' -AsSecureString
        $value=[Net.NetworkCredential]::new('', $secret).Password.Trim()
        $settings=@{'Authentication:Google:Enabled'='true';'Authentication:Google:ClientId'=$clientId;'Authentication:Google:ClientSecret'=$value}
    } else {
        Write-Host 'NOVA current-location lookup. Use a Maps Demo Key supporting Geocoding API v4, or a restricted production Geocoding API key.'
        $secret=Read-Host 'Google Maps key (hidden)' -AsSecureString
        $value=[Net.NetworkCredential]::new('', $secret).Password.Trim()
        $settings=@{'GoogleMaps:Enabled'='true';'GoogleMaps:ApiKey'=$value}
    }
    if ([string]::IsNullOrWhiteSpace($value)) { throw 'No secret entered; nothing saved.' }
    $settings | ConvertTo-Json -Compress | & dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Saving Google settings failed.' }
    Write-Host 'Settings saved outside Git. Restart NOVA and test the feature; saving alone does not verify Google access.'
} finally {
    $value=$null; $settings=$null
    if ($secret) { $secret.Dispose() }
}
