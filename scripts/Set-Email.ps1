#requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SenderEmail,
    [string]$SmtpHost = 'smtp.gmail.com',
    [ValidateRange(1,65535)][int]$Port = 587,
    [string]$PublicBaseUrl = 'https://localhost:7143'
)
$ErrorActionPreference = 'Stop'
$project = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\Client.Web'
$address = [Net.Mail.MailAddress]::new($SenderEmail)
if ($address.Address -ne $SenderEmail) { throw 'Enter only the sender email address.' }
$origin = $null
if (![uri]::TryCreate($PublicBaseUrl, [UriKind]::Absolute, [ref]$origin) -or $origin.Scheme -ne 'https' -or $origin.UserInfo -or $origin.Query -or $origin.Fragment) {
    throw 'PublicBaseUrl must be the HTTPS address of your NOVA website, without a query, fragment or credentials.'
}
if ($origin.IsLoopback) { Write-Host 'Reset links will open on this computer. Use a deployed HTTPS site URL for users on other devices.' }
Write-Host "Sender: $SenderEmail; SMTP: ${SmtpHost}:$Port with STARTTLS."
Write-Host 'This sends one setup email to the sender address, then saves the configuration outside Git.'
Write-Host 'For Gmail, enter a Google App Password, not your normal Google password.'
$secret = Read-Host 'SMTP / Google App Password (hidden)' -AsSecureString
$password = [Net.NetworkCredential]::new('', $secret).Password
$client = $null
$message = $null
try {
    if ($SmtpHost -eq 'smtp.gmail.com') {
        $password = $password -replace '\s',''
        if ($password -notmatch '^[A-Za-z0-9]{16}$') { throw 'Use the 16-character Google App Password. Nothing has been saved.' }
    }
    if ([string]::IsNullOrWhiteSpace($password)) { throw 'No password entered; nothing changed.' }
    $client = [Net.Mail.SmtpClient]::new($SmtpHost,$Port)
    $client.EnableSsl = $true
    $client.UseDefaultCredentials = $false
    $client.Credentials = [Net.NetworkCredential]::new($SenderEmail,$password)
    $client.Timeout = 20000
    $message = [Net.Mail.MailMessage]::new($SenderEmail,$SenderEmail,'NOVA email setup test',
        "NOVA connected to your SMTP server. Password-reset links will use $PublicBaseUrl. This setup message does not reset any password.")
    # Verify authentication and SMTP acceptance before replacing any existing settings.
    $client.Send($message)
    @{
        'Email:Host'=$SmtpHost; 'Email:Port'="$Port"; 'Email:EnableSsl'='true'
        'Email:From'=$SenderEmail; 'Email:UserName'=$SenderEmail; 'Email:Password'=$password
        'Email:PublicBaseUrl'=$PublicBaseUrl.TrimEnd('/')
    } | ConvertTo-Json -Compress | & dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'SMTP accepted the test, but saving user-secrets failed.' }
    Write-Host 'SMTP accepted the setup email and settings were saved. Check your inbox/spam, then restart the store.'
} finally {
    if ($message) { $message.Dispose() }
    if ($client) { $client.Dispose() }
    $password = $null
    $secret.Dispose()
}
