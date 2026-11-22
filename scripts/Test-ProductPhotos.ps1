param([string]$BaseUrl = 'https://localhost:7143', [string]$ReportPath = 'docs\qa\photo-tests.json')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$photos = (Get-Content (Join-Path $root 'Database\ProductPhotoManifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json).products
$results = @()
foreach ($photo in $photos) {
    foreach ($kind in @('main','detail')) {
        $url = $photo.($kind+'Path')
        $file = Join-Path $root ('src\Client.Web\wwwroot'+$url.Replace('/','\'))
        if (!(Test-Path -LiteralPath $file)) { throw "Missing photo: $url" }
        if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $photo.($kind+'SHA256')) { throw "Photo checksum differs: $url" }
        $response = Invoke-WebRequest -Uri ($BaseUrl+$url) -UseBasicParsing -Method Head
        if ($response.StatusCode -ne 200 -or $response.Headers['Content-Type'] -notlike 'image/webp*') { throw "Invalid image response: $url" }
        $results += [pscustomobject]@{Path=$url; Status=200; Type='image/webp'; SHA256Verified=$true}
    }
    $response = Invoke-WebRequest -Uri ($BaseUrl+'/products/'+$photo.slug) -UseBasicParsing
    $markup = [Net.WebUtility]::HtmlDecode($response.Content)
    foreach ($required in @($photo.mainPath,$photo.detailPath,$photo.altText,$photo.detailAltText)) {
        if (!$markup.Contains($required)) { throw "Product page missing photo or alt text: $($photo.sku)" }
    }
    if ([regex]::IsMatch($markup, '(?:src|data-gallery-image)="/assets/products/[^"?]+\.svg')) { throw "Legacy product illustration still rendered: $($photo.sku)" }
}
$pages = @('/','/Catalog','/Catalog?page=2','/Catalog?page=3','/Cart','/Account/Login','/assets/products/photo-credits.html')
foreach ($path in $pages) {
    $response = Invoke-WebRequest -Uri ($BaseUrl+$path) -UseBasicParsing
    if ($response.StatusCode -ne 200) { throw "Page failed: $path" }
    if ([regex]::IsMatch($response.Content, 'src="(?:~)?/assets/products/[^"?]+\.svg')) { throw "Legacy illustration still rendered on $path" }
}
$legacy = @()
$backupPath = Join-Path $root 'Database\Backups\product-photos-original-paths.json'
# Original-database snapshots are private and deliberately absent from Git.
# The portable legacy-path behavior is also covered by ProductPhotoTests.
if (Test-Path -LiteralPath $backupPath) {
    $legacy = @((Get-Content $backupPath -Raw -Encoding UTF8 | ConvertFrom-Json).OrderItems)
}
foreach ($item in $legacy) {
    $photoPath = [IO.Path]::ChangeExtension($item.ImageUrl, '.webp')
    if ($photoPath -notin $photos.mainPath) { throw 'A historical order image has no current photograph.' }
}
# A new cookie jar isolates this disposable guest session from every existing customer/cart.
# CartService's anonymous branch stores this only in session memory; it does not write SQL.
$guest = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$landing = Invoke-WebRequest -Uri ($BaseUrl+'/products/'+$photos[0].slug) -WebSession $guest -UseBasicParsing
$token = [regex]::Match($landing.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
if (!$token) { throw 'Guest cart verification could not locate the existing antiforgery token.' }
try {
    $added = Invoke-WebRequest -Uri ($BaseUrl+'/Cart/Add') -Method Post -WebSession $guest -UseBasicParsing -Headers @{'X-Requested-With'='XMLHttpRequest'} -Body @{ProductId=$photos[0].productId; Quantity=1; __RequestVerificationToken=$token}
    $cart = ($added.Content | ConvertFrom-Json).cart
    if ($cart.lines.Count -ne 1 -or $cart.lines[0].imageUrl -ne $photos[0].mainPath) { throw 'Guest mini-cart image verification failed.' }
    $cartPage = Invoke-WebRequest -Uri ($BaseUrl+'/Cart') -WebSession $guest -UseBasicParsing
    if (!$cartPage.Content.Contains($photos[0].mainPath)) { throw 'Guest cart page image verification failed.' }
} finally {
    $null = Invoke-WebRequest -Uri ($BaseUrl+'/Cart/Clear') -Method Post -WebSession $guest -UseBasicParsing -Headers @{'X-Requested-With'='XMLHttpRequest'} -Body @{__RequestVerificationToken=$token}
}
$report = [ordered]@{CheckedAtUtc=[DateTime]::UtcNow.ToString('o'); BaseUrl=$BaseUrl; ProductDetailsPassed=$photos.Count; ImagesPassed=$results.Count; PublicPagesPassed=$pages; Images=$results; HistoricalOrderImagePathsCovered=$legacy.Count; GuestCartPageAndMiniCart='Passed in an isolated session, cleared afterward; no SQL cart writes.'; Scope='HTTP asset and public-page verification only. Browser and authenticated acceptance results are reported separately.'}
$reportFile = Join-Path $root $ReportPath
New-Item -ItemType Directory -Force -Path (Split-Path $reportFile) | Out-Null
$report | ConvertTo-Json -Depth 6 | Set-Content $reportFile -Encoding UTF8
Write-Output "PASS: $($photos.Count) product pages, $($results.Count) local WebP files and $($pages.Count) public page routes. Checksums, MIME types, gallery paths and alt text verified."
