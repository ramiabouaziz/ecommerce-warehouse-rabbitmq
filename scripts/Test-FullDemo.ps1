#requires -Version 7.4
[CmdletBinding()]
param([ValidateSet('Core','Messaging','Validation')][string]$Suite='Core')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$state=Get-Content (Join-Path $root 'artifacts\full-demo\session.json') -Raw | ConvertFrom-Json
if($state.Root -ne $root -or $state.RunId -notmatch '^[a-f0-9]{32}$' -or
   $state.StoreDatabase -ne "NovaDemoStore_$($state.RunId)" -or $state.WarehouseDatabase -ne "NovaDemoWarehouse_$($state.RunId)" -or
   $state.VirtualHost -ne "nova-demo-$($state.RunId)"){throw 'Only the isolated full demo may be tested.'}
$report=Join-Path $root "artifacts\full-demo\$Suite-tests.json"
$checks=[Collections.Generic.List[object]]::new()
function Check([string]$Name,[bool]$Passed) {
    $checks.Add([pscustomobject]@{Test=$Name;Passed=$Passed})
    $checks | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $report
    if(!$Passed){throw "FAIL: $Name"}
    Write-Output "PASS: $Name"
}
function Client([string]$Base){return @{Base=$Base;Session=[Microsoft.PowerShell.Commands.WebRequestSession]::new();Token=''}}
function Send($Client,[string]$Path,[hashtable]$Data,[switch]$Ajax,[switch]$NoToken){
    $args=@{Uri=$Client.Base+$Path;WebSession=$Client.Session;SkipHttpErrorCheck=$true;TimeoutSec=40}
    if($null -ne $Data){$args.Method='POST';$args.Body=@{}+$Data;if(!$NoToken){$args.Body.__RequestVerificationToken=$Client.Token}}
    if($Ajax){$args.Headers=@{'X-Requested-With'='XMLHttpRequest'}}
    $response=Invoke-WebRequest @args
    $token=[regex]::Match([string]$response.Content,'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if(!$token.Success){$token=[regex]::Match([string]$response.Content,'<meta name="csrf-token" content="([^"]+)"')}
    if($token.Success){$Client.Token=[Net.WebUtility]::HtmlDecode($token.Groups[1].Value)}
    return $response
}
function Field($Response,[string]$Name){
    $tag=[regex]::Match([string]$Response.Content,'<input\b[^>]*name="'+[regex]::Escape($Name)+'"[^>]*>').Value
    return [Net.WebUtility]::HtmlDecode([regex]::Match($tag,'value="([^"]*)"').Groups[1].Value)
}
function Login($Client,[string]$Email,[string]$Password='NovaDemo!2026'){
    $null=Send $Client '/Account/Login'
    $result=Send $Client '/Account/Login' @{Email=$Email;Password=$Password}
    if($result.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Account/Login'){throw "Login failed: $Email"}
}
function Query([string]$Database,[string]$Sql,[hashtable]$Parameters=@{}){
    if($Database -notin @($state.StoreDatabase,$state.WarehouseDatabase)){throw 'Unexpected database.'}
    $connection=[System.Data.SqlClient.SqlConnection]::new("Server=(localdb)\MSSQLLocalDB;Database=$Database;Integrated Security=true;TrustServerCertificate=true")
    $connection.Open()
    try {
        $command=$connection.CreateCommand();$command.CommandText=$Sql
        foreach($key in $Parameters.Keys){[void]$command.Parameters.AddWithValue("@$key",$Parameters[$key])}
        $value=$command.ExecuteScalar();$command.Dispose();return $value
    } finally {$connection.Dispose()}
}
function Wait-For([scriptblock]$Condition,[string]$Name,[int]$Seconds=30){
    $deadline=[datetime]::UtcNow.AddSeconds($Seconds)
    do {if(& $Condition){Check $Name $true;return};Start-Sleep -Milliseconds 300}while([datetime]::UtcNow -lt $deadline)
    Check $Name $false
}
$credential=[pscredential]::new('guest',(ConvertTo-SecureString 'guest' -AsPlainText -Force))
$vhost=[uri]::EscapeDataString($state.VirtualHost)
function Broker([string]$Path,[string]$Method='Get',$Body=$null){
    $args=@{Uri='http://localhost:15672/api/'+$Path;Method=$Method;Authentication='Basic';Credential=$credential;AllowUnencryptedAuthentication=$true;ContentType='application/json';TimeoutSec=10}
    if($null -ne $Body){$args.Body=$Body | ConvertTo-Json -Depth 30 -Compress}
    return Invoke-RestMethod @args
}
function Publish([string]$RoutingKey,[string]$Type,[string]$Payload,[string]$Id,[string]$Correlation){
    $sent=Broker "exchanges/$vhost/commerce.events/publish" Post @{properties=@{message_id=$Id;correlation_id=$Correlation;type=$Type;content_type='application/json';delivery_mode=2};routing_key=$RoutingKey;payload=$Payload;payload_encoding='string'}
    if(!$sent.routed){throw 'Test message was not routed.'}
}
$store=Client $state.StoreUrl
$warehouse=Client $state.WarehouseUrl
Login $store 'demo@nova.local'
Login $warehouse $state.AdminEmail
$product=[string](Query $state.StoreDatabase "SELECT Id FROM Products WHERE Sku='NV-0001'")
function Place-Order([string]$Card='4242424242424242'){
    $null=Send $store '/Cart/Clear' @{} -Ajax
    $added=Send $store '/Cart/Add' @{ProductId=$product;Quantity=1} -Ajax
    if($added.StatusCode -ne 200){throw 'Could not add fixture product.'}
    $page=Send $store '/Checkout'
    $payload=@{IdempotencyKey=(Field $page 'IdempotencyKey');Recipient='NOVA Demo';Phone='+96170000000';Line1='Demo Street';City='Beirut';Region='Beirut';Country='Lebanon';ShippingMethod='Standard';'Payment.CardNumber'=$Card;'Payment.CardholderName'='NOVA Demo';'Payment.ExpiryMonth'='12';'Payment.ExpiryYear'='2099';'Payment.Cvv'='123'}
    $response=Send $store '/Checkout/Place' $payload
    $id=[regex]::Match($response.BaseResponse.RequestMessage.RequestUri.AbsolutePath,'/Result/([a-fA-F0-9-]+)').Groups[1].Value
    if($id.Length -ne 36){throw "Order creation failed with HTTP $($response.StatusCode)."}
    return $id
}
function Warehouse-Order([string]$Id){return Query $state.WarehouseDatabase 'SELECT Id FROM Orders WHERE ClientOrderId=@id' @{id=[guid]$Id}}
function Advance([int]$Id,[string]$Status,[string]$Tracking='NOVA-DEMO-TRACK'){
    $null=Send $warehouse "/Orders/Details/$Id"
    return Send $warehouse '/Orders/UpdateStatus' @{OrderId=$Id;Status=$Status;TrackingNumber=$Tracking}
}

if($Suite -eq 'Core'){
    foreach($url in @($state.StoreUrl,$state.WarehouseUrl)){
        $health=Invoke-RestMethod "$url/health"
        Check "Database and RabbitMQ healthy at $url" ($health.status -eq 'Healthy' -and $health.checks.rabbitmq.detail -eq 'Connected to RabbitMQ.')
    }
    $anonymous=Client $state.WarehouseUrl
    $r=Send $anonymous '/Orders'
    Check 'Anonymous warehouse access requires login' ($r.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Account/Login')
    foreach($path in @('/','/Products','/Inventory','/Orders','/StockMovements','/StockOperations/Receive','/Staff','/Reports')){
        $r=Send $warehouse $path;Check "Warehouse page $path" ($r.StatusCode -eq 200)
    }
    $r=Send $warehouse '/Products?search=not-a-real-product-xyz'
    Check 'Warehouse product empty search' ($r.StatusCode -eq 200 -and !$r.Content.Contains('Halo Wireless Headphones'))
    $r=Send $warehouse '/Products/Details/2147483647';Check 'Missing warehouse product returns 404' ($r.StatusCode -eq 404)
    $r=Send $warehouse '/Orders/Details/2147483647';Check 'Missing warehouse order returns 404' ($r.StatusCode -eq 404)
    $r=Send $warehouse '/Staff/Create' @{Email='bad';Password='short';Role='Admin'} -NoToken
    Check 'Warehouse mutations require antiforgery token' ($r.StatusCode -eq 400)
    $suffix=[guid]::NewGuid().ToString('N').Substring(0,8)
    foreach($role in @('Staff','Manager')){
        $null=Send $warehouse '/Staff/Create'
        $email="$($role.ToLower())-$suffix@nova.example"
        $r=Send $warehouse '/Staff/Create' @{Email=$email;Password='NovaDemo!2026';Role=$role}
        Check "$role account creation" ($r.StatusCode -eq 200 -and $r.Content.Contains($email))
        $roleClient=Client $state.WarehouseUrl;Login $roleClient $email
        $r=Send $roleClient '/Staff';Check "$role cannot manage staff accounts" ($r.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Account/AccessDenied')
        $r=Send $roleClient '/Reports'
        Check "$role reporting permissions" $(if($role -eq 'Manager'){$r.StatusCode -eq 200 -and $r.Content.Contains('Reports &amp; Analytics')}else{$r.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Account/AccessDenied'})
        $r=Send $roleClient '/Products/Create'
        Check "$role product creation permissions" $(if($role -eq 'Manager'){$r.StatusCode -eq 200 -and $r.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Products/Create'}else{$r.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Account/AccessDenied'})
    }
    $null=Send $warehouse '/Staff/Create'
    $r=Send $warehouse '/Staff/Create' @{Email="forbidden-$suffix@nova.example";Password='NovaDemo!2026';Role='Admin'}
    Check 'Staff form cannot grant Admin role' ($r.Content.Contains('Choose Staff or Manager'))

    $category=[string](Query $state.WarehouseDatabase 'SELECT TOP 1 CategoryId FROM Products ORDER BY Id')
    $form=@{Name="Demo QA Product $suffix";Sku="QA-$suffix";CategoryId=$category;Price='24.95';Brand='NOVA QA';Description='Isolated test fixture';Specifications='QA fixture';ImageUrl='/assets/products/fallback.svg';IsActive='true'}
    $null=Send $warehouse '/Products/Create'
    $invalid=@{}+$form;$invalid.ImageUrl='http://example.com/image.jpg'
    $r=Send $warehouse '/Products/Create' $invalid
    Check 'Insecure product image is rejected' ($r.StatusCode -eq 200 -and $r.Content.Contains('HTTPS link'))
    $r=Send $warehouse '/Products/Create' $form
    $newId=[int]([regex]::Match($r.BaseResponse.RequestMessage.RequestUri.AbsolutePath,'/Products/Details/(\d+)').Groups[1].Value)
    Check 'Warehouse product creation succeeds' ($newId -gt 0)
    Wait-For { (Query $state.StoreDatabase 'SELECT COUNT(*) FROM Products WHERE Sku=@sku' @{sku=$form.Sku}) -eq 1 } 'New product reaches the store through RabbitMQ'
    $null=Send $warehouse '/Products/Create';$r=Send $warehouse '/Products/Create' $form
    Check 'Duplicate SKU is rejected' ($r.Content.Contains('SKU already exists'))
    $form.Price='29.95';$null=Send $warehouse "/Products/Edit/$newId";$r=Send $warehouse "/Products/Edit/$newId" $form
    Wait-For { (Query $state.StoreDatabase 'SELECT Price FROM Products WHERE Sku=@sku' @{sku=$form.Sku}) -eq 29.95 } 'Product edit reaches the store'
    foreach($active in @('false','true')){
        $null=Send $warehouse "/Products/Details/$newId";$null=Send $warehouse '/Products/SetActive' @{id=$newId;active=$active}
        $expected=$active -eq 'true'
        Wait-For { [bool](Query $state.StoreDatabase 'SELECT IsActive FROM Products WHERE Sku=@sku' @{sku=$form.Sku}) -eq $expected } "Product active=$active reaches the store"
    }
    $stock=@{WarehouseProductId=$newId;Operation='Inbound';AdjustmentDirection='Increase';Quantity=12;Reason='Isolated QA receipt';Reference=$suffix}
    $null=Send $warehouse '/StockOperations/Receive';$null=Send $warehouse '/StockOperations/Receive' $stock
    Wait-For { (Query $state.StoreDatabase 'SELECT StockQuantity FROM Products WHERE Sku=@sku' @{sku=$form.Sku}) -eq 12 } 'Warehouse receiving updates store availability'
    $stock.Operation='Outbound';$stock.Quantity=999
    $r=Send $warehouse '/StockOperations/Receive' $stock
    Check 'Stock cannot fall below zero or reservations' ($r.Content.Contains('below the reserved quantity'))

    $id=Place-Order
    Wait-For { (Warehouse-Order $id) -gt 0 } 'Paid customer order arrives in warehouse'
    $warehouseId=[int](Warehouse-Order $id)
    Wait-For { (Query $state.WarehouseDatabase 'SELECT PaymentStatus FROM Orders WHERE Id=@id' @{id=$warehouseId}) -eq 'Succeeded' } 'Successful payment arrives in warehouse'
    $r=Advance $warehouseId 'Delivered';Check 'Illegal order transition is rejected' ($r.Content.Contains('Only a Shipped order'))
    $r=Advance $warehouseId 'Accepted'
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$id}) -eq 3 } 'Warehouse acceptance updates customer order'
    $reserved=Query $state.WarehouseDatabase 'SELECT SUM(Quantity-ReleasedQuantity) FROM OrderStockReservations WHERE WarehouseOrderId=@id' @{id=$warehouseId}
    Check 'Accepted order reserves exactly one unit' ($reserved -eq 1)
    $r=Advance $warehouseId 'Accepted';Check 'Duplicate acceptance is rejected' ($r.Content.Contains('Only a Pending order'))
    $null=Advance $warehouseId 'Packing'
    $r=Advance $warehouseId 'Shipped' '';Check 'Shipping requires a tracking number' ($r.Content.Contains('tracking number is required'))
    $null=Advance $warehouseId 'Shipped'
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$id}) -eq 5 } 'Warehouse shipment updates customer order'
    $null=Advance $warehouseId 'Delivered'
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$id}) -eq 6 } 'Warehouse delivery updates customer order'
    Check 'Shipping releases warehouse reservation' ((Query $state.WarehouseDatabase 'SELECT SUM(Quantity-ReleasedQuantity) FROM OrderStockReservations WHERE WarehouseOrderId=@id' @{id=$warehouseId}) -eq 0)
    $r=Send $store "/Orders/Details/$id";Check 'Customer sees tracking number and delivery' ($r.Content.Contains('NOVA-DEMO-TRACK') -and $r.Content.Contains('Delivered'))
    @{OrderId=$id;WarehouseOrderId=$warehouseId;ProductId=$product;NewProductId=$newId;Sku=$form.Sku} | ConvertTo-Json | Set-Content (Join-Path $root 'artifacts\full-demo\test-fixture.json')

    $cancelId=Place-Order;Wait-For { (Warehouse-Order $cancelId) -gt 0 } 'Cancellation fixture arrives'
    $cancelWarehouse=[int](Warehouse-Order $cancelId);$null=Advance $cancelWarehouse 'Accepted'
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$cancelId}) -eq 3 } 'Cancellation fixture accepted'
    $null=Send $store "/Orders/Details/$cancelId";$null=Send $store '/Orders/Cancel' @{id=$cancelId}
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$cancelId}) -eq 8 } 'Customer cancellation returns through warehouse'
    Check 'Confirmed cancellation refunds the mock payment' ((Query $state.StoreDatabase 'SELECT MAX(Status) FROM Payments WHERE OrderId=@id' @{id=[guid]$cancelId}) -eq 3)

    $rejectedId=Place-Order;Wait-For { (Warehouse-Order $rejectedId) -gt 0 } 'Rejection fixture arrives'
    $rejectedWarehouse=[int](Warehouse-Order $rejectedId);$null=Send $warehouse "/Orders/Details/$rejectedWarehouse"
    $null=Send $warehouse '/Orders/Reject' @{OrderId=$rejectedWarehouse;Reason='Isolated QA rejection'}
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$rejectedId}) -eq 7 } 'Warehouse rejection updates the customer'
    Check 'Rejection refunds the mock payment' ((Query $state.StoreDatabase 'SELECT MAX(Status) FROM Payments WHERE OrderId=@id' @{id=[guid]$rejectedId}) -eq 3)

    $declinedId=Place-Order '4000000000000002';Wait-For { (Warehouse-Order $declinedId) -gt 0 } 'Declined order reaches warehouse'
    $declinedWarehouse=[int](Warehouse-Order $declinedId);$r=Advance $declinedWarehouse 'Accepted'
    Check 'Unpaid order cannot be accepted' ($r.Content.Contains('payment has not succeeded'))
    $null=Send $warehouse '/Reports';$r=Send $warehouse '/Reports/RestockAdvice' @{}
    Check 'Restock advice returns a clearly labeled source' ($r.StatusCode -eq 200 -and ($r.Content.Contains('Rule-based fallback') -or $r.Content.Contains('Gemini AI')))
    foreach($type in @('Pdf','Excel')){
        $extension=if($type -eq 'Pdf'){'pdf'}else{'xlsx'}
        $file=Join-Path $root "artifacts\full-demo\warehouse-report.$extension"
        $r=Invoke-WebRequest -Uri "$($state.WarehouseUrl)/Reports/Export$type" -WebSession $warehouse.Session -OutFile $file -PassThru
        $bytes=[IO.File]::ReadAllBytes($file)
        $magic=[Text.Encoding]::ASCII.GetString($bytes[0..3])
        Check "$type export is a valid nonempty file" ($r.StatusCode -eq 200 -and $bytes.Length -gt 1000 -and $(if($type -eq 'Pdf'){$magic -eq '%PDF'}else{$magic.StartsWith('PK')}))
    }
    Wait-For { (Query $state.StoreDatabase 'SELECT COUNT(*) FROM OutboxMessages WHERE State=0') -eq 0 -and (Query $state.WarehouseDatabase 'SELECT COUNT(*) FROM OutboxMessages WHERE SentAtUtc IS NULL') -eq 0 } 'Both transactional outboxes drained'
}
elseif($Suite -eq 'Messaging') {
    $fixture=Get-Content (Join-Path $root 'artifacts\full-demo\test-fixture.json') -Raw | ConvertFrom-Json
    $payload=Query $state.StoreDatabase "SELECT TOP 1 Payload FROM OutboxMessages WHERE CorrelationId=@id AND Type='OrderPlacedMessage'" @{id=[guid]$fixture.OrderId}
    $message=$payload | ConvertFrom-Json
    Publish 'store.order.placed.v1' 'OrderPlacedMessage' $payload $message.messageId $message.correlationId
    Start-Sleep -Seconds 2
    Check 'Duplicate broker delivery creates no duplicate order' ((Query $state.WarehouseDatabase 'SELECT COUNT(*) FROM Orders WHERE ClientOrderId=@id' @{id=[guid]$fixture.OrderId}) -eq 1)

    & (Join-Path $PSScriptRoot 'Stop-FullDemo.ps1') -App Warehouse
    try {
        $offlineId=Place-Order
        Wait-For { (Broker "queues/$vhost/warehouse.orders.v1").messages_ready -ge 1 } 'Broker retains orders while warehouse is offline'
    } finally { & (Join-Path $PSScriptRoot 'Start-FullDemo.ps1') -App Warehouse }
    Wait-For { (Warehouse-Order $offlineId) -gt 0 } 'Warehouse restart processes queued order'
    $offlineWarehouse=[int](Warehouse-Order $offlineId)
    $null=Advance $offlineWarehouse 'Accepted';$null=Advance $offlineWarehouse 'Packing'
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$offlineId}) -eq 4 } 'Offline fixture is ready to ship'
    & (Join-Path $PSScriptRoot 'Stop-FullDemo.ps1') -App Store
    try {
        $null=Advance $offlineWarehouse 'Shipped'
        Wait-For { (Broker "queues/$vhost/store.updates.v1").messages_ready -ge 1 } 'Broker retains status while store is offline'
    } finally { & (Join-Path $PSScriptRoot 'Start-FullDemo.ps1') -App Store }
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$offlineId}) -eq 5 } 'Store restart receives queued shipment'

    $badId=[guid]::NewGuid().ToString()
    Publish 'store.order.placed.v1' 'OrderPlacedMessage' '{invalid-json' $badId $badId
    Wait-For { (Broker "queues/$vhost/warehouse.orders.dead.v1").messages_ready -ge 1 } 'Malformed message is dead-lettered'
    $dead=Broker "queues/$vhost/warehouse.orders.dead.v1/get" Post @{count=10;ackmode='ack_requeue_true';encoding='auto';truncate=1000}
    Check 'Dead-letter entry includes its failure reason' (@($dead | Where-Object {$_.properties.message_id -eq $badId -and $_.properties.headers.'x-dead-reason'}).Count -eq 1)

    $retryOrderId=[guid]::NewGuid().ToString();$paymentId=[guid]::NewGuid().ToString();$retryMessageId=[guid]::NewGuid().ToString()
    $payment=@{messageId=$retryMessageId;correlationId=$retryOrderId;version=1;occurredAtUtc=[datetime]::UtcNow.ToString('o');orderId=$retryOrderId;paymentId=$paymentId;amount=1;currency='USD';status='Succeeded';transactionId='DEMO-RETRY'}
    Publish 'store.payment.result.v1' 'PaymentResultMessage' ($payment | ConvertTo-Json -Compress) $retryMessageId $retryOrderId
    Wait-For { (Broker "queues/$vhost/warehouse.orders.retry.v1").messages_ready -ge 1 } 'Out-of-order payment is placed in retry queue'
    $message.messageId=[guid]::NewGuid().ToString();$message.correlationId=$retryOrderId;$message.orderId=$retryOrderId;$message.orderNumber='DEMO-RETRY-'+$retryOrderId.Substring(0,8)
    Publish 'store.order.placed.v1' 'OrderPlacedMessage' ($message | ConvertTo-Json -Depth 20 -Compress) $message.messageId $retryOrderId
    Wait-For { (Query $state.WarehouseDatabase 'SELECT COUNT(*) FROM OrderPayments WHERE PaymentId=@id' @{id=[guid]$paymentId}) -eq 1 } 'Retried payment succeeds after its order arrives' 35
    Check 'Retry is recorded once in inbox' ((Query $state.WarehouseDatabase 'SELECT COUNT(*) FROM InboxMessages WHERE Id=@id' @{id=[guid]$retryMessageId}) -eq 1)
}
else {
    $id=Place-Order
    Wait-For { (Warehouse-Order $id) -gt 0 } 'Validation fixture arrives in warehouse'
    $warehouseId=[int](Warehouse-Order $id)
    Wait-For { (Query $state.WarehouseDatabase 'SELECT PaymentStatus FROM Orders WHERE Id=@id' @{id=$warehouseId}) -eq 'Succeeded' } 'Validation fixture payment arrives'
    $null=Advance $warehouseId 'Accepted';$null=Advance $warehouseId 'Packing'
    $response=Advance $warehouseId 'Shipped' ('T'*101)
    Check 'Overlong tracking is rejected with a validation message' ($response.StatusCode -eq 200 -and $response.Content.Contains('100 characters'))
    Check 'Invalid shipment leaves warehouse order in Packing' ((Query $state.WarehouseDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=$warehouseId}) -eq 'Packing')
    $null=Advance $warehouseId 'Shipped' ('T'*100)
    Wait-For { (Query $state.StoreDatabase 'SELECT Status FROM Orders WHERE Id=@id' @{id=[guid]$id}) -eq 5 } 'Maximum-length valid tracking reaches customer'
    Check 'Customer receives complete valid tracking number' ((Query $state.StoreDatabase 'SELECT LEN(TrackingNumber) FROM Orders WHERE Id=@id' @{id=[guid]$id}) -eq 100)
}
Write-Output "$($checks.Count) $Suite checks passed. Test data remains only in the isolated demo."
