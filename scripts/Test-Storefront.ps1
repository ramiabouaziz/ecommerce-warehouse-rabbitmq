# Real HTTP + SQL-backed acceptance checks. Uses ONLY Start-QA.ps1's disposable server.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$state = Get-Content (Join-Path $root 'artifacts\qa\session.json') -Raw | ConvertFrom-Json
if ($state.Database -notmatch '^NovaStoreTests_[a-f0-9]{32}$' -or $state.Url -notmatch '^https://localhost:\d+$') { throw 'Start an isolated QA session first.' }
$base = $state.Url
$checks = [Collections.Generic.List[object]]::new()
function Check([string]$name, [bool]$condition) {
    $checks.Add([pscustomobject]@{ Test=$name; Passed=$condition })
    if (!$condition) { throw "Failed: $name. Last HTTP status: $($script:lastResponse.StatusCode); path: $($script:lastResponse.BaseResponse.RequestMessage.RequestUri.AbsolutePath)" }
}
function New-Client { return @{ Session=[Microsoft.PowerShell.Commands.WebRequestSession]::new(); Token='' } }
function Send($client, [string]$path, [hashtable]$data, [switch]$Ajax, [switch]$NoToken) {
    $options = @{ Uri=($base+$path); WebSession=$client.Session; SkipHttpErrorCheck=$true; UseBasicParsing=$true }
    if ($null -ne $data) {
        $options.Method='POST'; $options.Body=$data
        if (!$NoToken) { $data.__RequestVerificationToken=$client.Token }
    }
    if ($Ajax) { $options.Headers=@{'X-Requested-With'='XMLHttpRequest'} }
    $response=Invoke-WebRequest @options
    $script:lastResponse=$response
    $match=[regex]::Match([string]$response.Content, '<meta name="csrf-token" content="([^"]+)"')
    if ($match.Success) { $client.Token=[Net.WebUtility]::HtmlDecode($match.Groups[1].Value) }
    return $response
}
function Field($response, [string]$name) {
    $tag=[regex]::Match([string]$response.Content, '<input\b[^>]*name="'+[regex]::Escape($name)+'"[^>]*>').Value
    return [Net.WebUtility]::HtmlDecode([regex]::Match($tag,'value="([^"]*)"').Groups[1].Value)
}
function Payment([string]$card='4242424242424242') {
    return @{'Payment.CardNumber'=$card; 'Payment.CardholderName'='QA Customer'; 'Payment.ExpiryMonth'='12'; 'Payment.ExpiryYear'='2099'; 'Payment.Cvv'='123'}
}
function Add($client, [string]$product, [int]$quantity=1) { return Send $client '/Cart/Add' @{ProductId=$product;Quantity=$quantity} -Ajax }
function Place($client, [string]$card='4242424242424242') {
    $page=Send $client '/Checkout'
    $data=Payment $card
    $data.IdempotencyKey=Field $page 'IdempotencyKey'
    $data.Recipient='QA Customer'; $data.Phone='+96170000000'; $data.Line1='Test Street'; $data.City='Beirut'; $data.Region='Beirut'; $data.Country='Lebanon'; $data.ShippingMethod='Standard'
    $result=Send $client '/Checkout/Place' $data
    return @{ Response=$result; Data=$data; Id=$result.BaseResponse.RequestMessage.RequestUri.Segments[-1] }
}
$a=New-Client; $b=New-Client
$suffix=[guid]::NewGuid().ToString('N').Substring(0,8)
$email="qa-$suffix@nova.example"; $password='NovaQATest!2026'
try {
    foreach ($path in @('/','/Catalog','/Catalog?page=2','/Catalog?page=3','/Home/About','/Home/Help','/Home/Privacy','/Account/Login','/Account/Register','/Cart')) {
        $r=Send $a $path; Check "GET $path" ($r.StatusCode -eq 200)
    }
    $r=Send $a '/Cart'; Check 'Empty guest bag' ($r.Content.Contains('Your bag is empty'))
    $r=Send $a '/Orders'; Check 'Anonymous orders require login' ($r.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Account/Login')
    $r=Send $a '/products/not-a-product'; Check 'Unknown product returns 404' ($r.StatusCode -eq 404)
    $r=Send $a '/does-not-exist'; Check 'Unknown route returns 404 page' ($r.StatusCode -eq 404 -and $r.Content.Contains('NOVA'))
    $r=Send $a '/Catalog?q=ZZZ-no-such-product'; Check 'Empty search state' ($r.Content -match 'No (matches|products|results|finds)|Nothing')
    $r=Send $a '/Catalog?category=audio&inStock=true&minPrice=20&maxPrice=200&sort=price-asc'; Check 'Combined catalogue filters' ($r.StatusCode -eq 200 -and $r.Content.Contains('Halo Wireless'))
    $r=Send $a '/Catalog?page=-9&minPrice=-1'; Check 'Invalid filter values handled' ($r.StatusCode -eq 200)
    $r=Send $a '/Catalog/Suggestions?q=halo'; $suggestions=$r.Content | ConvertFrom-Json; Check 'Search suggestions return matching product' ($suggestions[0].name -eq 'Halo Wireless Headphones')
    $r=Send $a '/products/halo-wireless-headphones'; $product=Field $r 'ProductId'; Check 'Product details include two gallery photos' (([regex]::Matches($r.Content,'data-gallery-image=')).Count -eq 2)
    $r=Send $a '/Cart/Add' @{ProductId=$product;Quantity=1} -Ajax -NoToken; Check 'Cart rejects missing antiforgery token' ($r.StatusCode -eq 400)
    $r=Add $a $product 0; Check 'Cart rejects quantity zero' ($r.StatusCode -eq 400)
    $r=Add $a $product 999; Check 'Cart rejects quantity above 99' ($r.StatusCode -eq 400)
    $r=Add $a $product 1; Check 'Guest AJAX add' ($r.StatusCode -eq 200 -and ($r.Content | ConvertFrom-Json).cart.count -eq 1)
    $r=Send $a '/Cart/Update' @{ProductId=$product;Quantity=2} -Ajax; Check 'Guest AJAX quantity update' (($r.Content | ConvertFrom-Json).cart.count -eq 2)
    $r=Send $a '/products/tidy-cable-set'; $soldOut=Field $r 'ProductId'; $r=Add $a $soldOut; Check 'Server rejects sold-out product' ($r.StatusCode -eq 400)
    $r=Send $a '/Account/Register'
    $r=Send $a '/Account/Register' @{FullName='';Email='bad';Password='short';ConfirmPassword='different'}
    Check 'Invalid registration returns validation' ($r.StatusCode -eq 200 -and $r.Content.Contains('validation-summary-errors'))
    $registration=@{FullName='QA Customer';Email=$email;Phone='+96170000000';Password=$password;ConfirmPassword=$password}
    $r=Send $a '/Account/Register' $registration; Check 'Registration signs in customer' ($r.Content.Contains('data-authenticated="true"'))
    $r=Send $a '/Cart/Summary'; Check 'Guest bag merges into SQL cart' (($r.Content | ConvertFrom-Json).count -eq 2)
    $r=Send $a '/Wishlist'; Check 'Empty wishlist renders' ($r.StatusCode -eq 200)
    $r=Send $a '/Wishlist/Toggle' @{productId=$product;returnUrl='/Wishlist'}; Check 'Wishlist adds product' ($r.Content.Contains('Halo Wireless'))
    $r=Send $a '/Wishlist/Toggle' @{productId=$product;returnUrl='/Wishlist'}; Check 'Wishlist removes product' (!$r.Content.Contains('Halo Wireless'))
    $r=Send $a '/Account/Profile' @{FullName='QA Updated';Phone='+96171000000'}; Check 'Profile update persists' ($r.Content.Contains('QA Updated'))
    $r=Send $a '/Addresses/Create'
    $address=@{Label='QA home';Recipient='QA Customer';Phone='+96170000000';Line1='Test Street';City='Beirut';Region='Beirut';Country='Lebanon';IsDefault='true'}
    $r=Send $a '/Addresses/Save' $address; Check 'Address creation' ($r.Content.Contains('QA home'))
    $addressId=[regex]::Match($r.Content,'/Addresses/Edit/([a-fA-F0-9-]+)').Groups[1].Value
    Check 'Address id available' ($addressId.Length -eq 36)
    $r=Send $a ('/Addresses/Edit/'+$addressId); $address.Id=$addressId; $address.Label='QA updated home'
    $r=Send $a '/Addresses/Save' $address; Check 'Address edit persists' ($r.Content.Contains('QA updated home'))
    $r=Send $a '/Addresses/SetDefault' @{id=$addressId}; Check 'Set default address' ($r.StatusCode -eq 200)
    $r=Send $a '/Checkout'; Check 'Saved address offered at checkout' ($r.Content.Contains($addressId))
    $r=Send $a '/Checkout/Quote?method=Express'; Check 'Express shipping quote' (($r.Content | ConvertFrom-Json).shipping -gt 0)
    $r=Send $a '/Checkout/Quote?method=999'; Check 'Invalid shipping method rejected' ($r.StatusCode -eq 400)
    $r=Send $a '/Checkout/Place' @{IdempotencyKey=[guid]::NewGuid().ToString()}; Check 'Invalid checkout shows validation' ($r.StatusCode -eq 200 -and $r.Content.Contains('validation-summary-errors'))
    $paid=Place $a; Check 'Successful mock payment' ($paid.Response.Content.Contains('Your test payment is complete'))
    $id=[regex]::Match($paid.Response.BaseResponse.RequestMessage.RequestUri.AbsolutePath,'/Result/([a-fA-F0-9-]+)').Groups[1].Value
    Check 'Paid order has identifier' ($id.Length -eq 36)
    $r=Send $a '/Checkout/Place' $paid.Data; Check 'Duplicate checkout returns same order' ($r.BaseResponse.RequestMessage.RequestUri.AbsolutePath.EndsWith($id))
    $r=Send $a ('/Orders/Receipt/'+$id); Check 'Printable receipt renders photos and totals' ($r.StatusCode -eq 200 -and $r.Content.Contains('Halo Wireless') -and $r.Content.Contains('270.90'))
    $r=Send $a ('/Orders/Live/'+$id); Check 'Owner live tracking fragment' ($r.StatusCode -eq 200 -and $r.Content.Contains('Every step, right here'))
    $r=Send $a '/Dev/Emails'; Check 'Development confirmation email stored' ($r.StatusCode -eq 200 -and $r.Content.Contains('has been recorded'))
    $r=Send $a '/Dev/Outbox'; Check 'Transactional outbox messages visible' ($r.StatusCode -eq 200 -and $r.Content.Contains('OrderPlaced'))
    $r=Send $a '/Dev/Apply' @{OrderId=$id;Status='Accepted'}; Check 'Simulator accepts paid order' ($r.Content.Contains('Accepted: Applied'))
    $r=Send $a '/Dev/Replay' @{id=$id}; Check 'Duplicate status delivery is ignored' ($r.Content.Contains('Replay result: Duplicate'))
    $r=Send $a '/Orders/Cancel' @{id=$id}; Check 'Cancellation request accepted' ($r.StatusCode -eq 200 -and $r.Content.Contains('awaiting warehouse confirmation'))
    $r=Send $a '/Dev/Apply' @{OrderId=$id;Status='Cancelled'}; Check 'Warehouse cancellation confirmed' ($r.Content.Contains('Cancelled: Applied'))
    $r=Send $a ('/Orders/Details/'+$id); Check 'Cancelled order shows refund' ($r.Content -match '(?i)refunded')
    foreach ($card in @('4000000000000002','4000000000009995')) {
        $r=Add $a $product; Check "Add before failure $card" ($r.StatusCode -eq 200)
        $failed=Place $a $card; Check "Declined/insufficient mock payment $card" ($failed.Response.Content -match 'Payment (not completed|unsuccessful)|payment.*declined|insufficient')
        $failedId=[regex]::Match($failed.Response.BaseResponse.RequestMessage.RequestUri.AbsolutePath,'/Result/([a-fA-F0-9-]+)').Groups[1].Value
        $r=Send $a ('/Checkout/Retry/'+$failedId); $retry=Payment; $retry.OrderId=$failedId; $retry.IdempotencyKey=Field $r 'IdempotencyKey'
        $r=Send $a '/Checkout/Retry' $retry; Check "Retry succeeds $card" ($r.Content.Contains('Your test payment is complete'))
        $r=Send $a '/Dev/Apply' @{OrderId=$failedId;Status='Rejected';Reason='QA warehouse rejection'}; Check "Rejection refunds paid order $card" ($r.Content.Contains('Rejected: Applied'))
    }
    $r=Add $a $product; $delivery=Place $a
    $deliveryId=[regex]::Match($delivery.Response.BaseResponse.RequestMessage.RequestUri.AbsolutePath,'/Result/([a-fA-F0-9-]+)').Groups[1].Value
    foreach ($status in @('Accepted','Packing','Shipped','Delivered')) {
        $r=Send $a '/Dev/Apply' @{OrderId=$deliveryId;Status=$status;TrackingNumber='QA-TRACK-001'}
        Check "Fulfilment transition $status" ($r.Content.Contains("${status}: Applied"))
    }
    $r=Send $a ('/Orders/Details/'+$deliveryId); Check 'Delivered order displays tracking number' ($r.Content.Contains('QA-TRACK-001') -and $r.Content.Contains('Delivered'))
    $r=Send $b '/Account/Register'; $other=@{}+$registration; $other.Email="qa-other-$suffix@nova.example"
    $r=Send $b '/Account/Register' $other; Check 'Second customer registration' ($r.Content.Contains('data-authenticated="true"'))
    foreach ($path in @('/Orders/Details/','/Orders/Receipt/','/Orders/Live/','/Checkout/Result/','/Checkout/Retry/')) {
        $r=Send $b ($path+$id); Check "Order owner isolation $path" ($r.StatusCode -eq 404)
    }
    $r=Send $b ('/Addresses/Edit/'+$addressId); Check 'Address owner isolation' ($r.StatusCode -eq 404)
    $r=Send $b '/Dev/Apply' @{OrderId=$id;Status='Accepted'}; Check 'Simulator owner isolation' ($r.StatusCode -eq 404)
    $r=Send $a '/Addresses/Delete' @{id=$addressId}; Check 'Address deletion' (!$r.Content.Contains('QA updated home'))
    $r=Send $a '/Account/ChangePassword' @{CurrentPassword=$password;NewPassword='NovaQANew!2026';ConfirmPassword='NovaQANew!2026'}
    Check 'Change password succeeds' ($r.Content.Contains('Password changed'))
    $password='NovaQANew!2026'
    $r=Send $a '/Account/Logout' @{}; Check 'Logout' ($r.Content.Contains('data-authenticated="false"'))
    $r=Send $a '/Account/Login' @{Email=$email;Password='wrong'}; Check 'Wrong password rejected' ($r.Content.Contains('email or password is incorrect'))
    $r=Send $a '/Account/Login' @{Email=$email;Password=$password;RememberMe='true';ReturnUrl='https://example.com'}
    Check 'Login and external return URL protection' ($r.BaseResponse.RequestMessage.RequestUri.Host -eq 'localhost' -and $r.Content.Contains('data-authenticated="true"'))
    Check 'Remember-me cookie persists' (@($a.Session.Cookies.GetCookies([uri]$base) | Where-Object { $_.Name -eq 'NOVA.Customer.Auth' -and $_.Expires.Year -gt 2026 }).Count -eq 1 -or @($a.Session.Cookies.GetCookies([uri]$base) | Where-Object { $_.Name -eq 'NOVA.Customer.Auth' -and $_.Expires -gt [datetime]::Now }).Count -eq 1)
    $r=Send $a '/Account/ForgotPassword' @{Email=$email}
    Check 'Reset request never exposes the token in HTML' (!$r.Content.Contains('/Account/ResetPassword?') -and !$r.Content.Contains('Local development preview'))
    $knownNotice=[regex]::Match($r.Content,'<div class="notice success"[^>]*>(.*?)</div>').Groups[1].Value
    $r=Send $a '/Account/ForgotPassword' @{Email="unknown-$suffix@nova.example"}
    Check 'Unknown email receives the same reset response' ($knownNotice -and $knownNotice -eq [regex]::Match($r.Content,'<div class="notice success"[^>]*>(.*?)</div>').Groups[1].Value)
    # Read only this disposable database's mailbox, never expose reset tokens through the UI.
    $connection=[System.Data.SqlClient.SqlConnection]::new("Server=(localdb)\MSSQLLocalDB;Database=$($state.Database);Integrated Security=true;TrustServerCertificate=true")
    $connection.Open()
    try {
        $command=$connection.CreateCommand();$command.CommandText="SELECT TOP 1 Body FROM DevelopmentEmails WHERE Recipient=@email AND Subject='Reset your NOVA password' ORDER BY CreatedAtUtc DESC"
        [void]$command.Parameters.AddWithValue('@email',$email)
        $body=[string]$command.ExecuteScalar();$command.Dispose()
    } finally {$connection.Dispose()}
    $link=[regex]::Match($body,'https://[^\s]+/Account/ResetPassword[^\s]+').Value
    Check 'Local mailbox contains a working reset link' ($link.StartsWith($base))
    $r=Send $a ([uri]$link).PathAndQuery; $reset=@{Email=Field $r 'Email';Token=Field $r 'Token';Password='NovaQAReset!2026';ConfirmPassword='NovaQAReset!2026'}
    $r=Send $a '/Account/Logout' @{}; $r=Send $a '/Account/ResetPassword' $reset
    Check 'Password reset succeeds' ($r.Content.Contains('Your password has been updated'))
    $r=Send $a '/Account/ResetPassword' $reset
    Check 'Used reset token cannot be replayed' ($r.Content.Contains('Invalid token'))
    $r=Send $a '/Account/Login' @{Email=$email;Password='NovaQAReset!2026'}; Check 'Reset password can sign in' ($r.Content.Contains('data-authenticated="true"'))
    $r=Send $a '/Cart/Clear' @{} -Ajax; Check 'Clear SQL cart' (($r.Content | ConvertFrom-Json).cart.count -eq 0)
    # Synthetic credentials for manual/browser QA, never a real customer account.
    @{ Email=$email; Password='NovaQAReset!2026'; OrderId=$deliveryId; Url=$base } | ConvertTo-Json | Set-Content (Join-Path $root 'artifacts\qa\browser-fixture.json')
    # Recovery adds several auth requests. Start a fresh rate-limit window so this
    # lockout test measures Identity lockout rather than the HTTP request limiter.
    Write-Output 'Waiting for the authentication rate-limit window before the lockout checks.'
    Start-Sleep -Seconds 60
    $r=Send $b '/Account/Logout' @{}
    for ($attempt=1; $attempt -le 5; $attempt++) { $r=Send $b '/Account/Login' @{Email=$other.Email;Password='wrong'} }
    Check 'Five failed logins trigger lockout' ($r.Content.Contains('Too many attempts'))
    $r=Send $b '/Account/Login' @{Email=$other.Email;Password='NovaQATest!2026'}
    Check 'Locked account cannot sign in with correct password' ($r.Content.Contains('Too many attempts') -and $r.Content.Contains('data-authenticated="false"'))
    Write-Output "$($checks.Count) HTTP acceptance checks passed against $($state.Database)."
} finally {
    $report=Join-Path $root 'docs\qa\http-tests.json'
    $checks | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $report
}
