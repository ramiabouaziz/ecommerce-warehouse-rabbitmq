param([ValidateSet('Snapshot','Apply','Verify')][string]$Mode = 'Verify')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$backup = Join-Path $root 'Database\Backups\product-photos-original-paths.json'
$audit = Join-Path $root 'docs\product-photo-audit'
New-Item -ItemType Directory -Force -Path (Split-Path $backup),$audit | Out-Null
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
        $protectedColumns = @($columns | Where-Object { !(($table.Name -eq 'Products' -and $_.Name -in @('ImageUrl','RowVersion')) -or ($table.Name -eq 'ProductImages' -and $_.Name -in @('Url','AltText'))) } | ForEach-Object { "[$($_.Name)]" })
        $order = ($keys | ForEach-Object { "[$($_.Name)]" }) -join ','
        $json = Read-Json "SELECT $($protectedColumns -join ',') FROM $tableName ORDER BY $order FOR JSON PATH, INCLUDE_NULL_VALUES"
        $sha = [System.Security.Cryptography.SHA256]::Create()
        try { $hash = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($json))).Replace('-','') } finally { $sha.Dispose() }
        $result += [pscustomobject]@{Table=$tableName; Rows=@($json | ConvertFrom-Json | ForEach-Object { $_ }).Count; ProtectedDataSHA256=$hash}
    }
    return $result
}
try {
    if ($Mode -eq 'Snapshot') {
        if (Test-Path -LiteralPath $backup) { throw 'Original backup already exists; refusing to overwrite it.' }
        $transaction = $connection.BeginTransaction([System.Data.IsolationLevel]::Serializable)
        $imagePaths = [ordered]@{
            CapturedAtUtc=[DateTime]::UtcNow.ToString('o'); Database=$connection.Database
            Products=@((Read-Json 'SELECT Id,Sku,Slug,Name,ImageUrl FROM Products ORDER BY Sku FOR JSON PATH') | ConvertFrom-Json | ForEach-Object { $_ })
            ProductImages=@((Read-Json 'SELECT Id,ProductId,Url,AltText,SortOrder FROM ProductImages ORDER BY ProductId,SortOrder,Id FOR JSON PATH') | ConvertFrom-Json | ForEach-Object { $_ })
            OrderItems=@((Read-Json 'SELECT Id,ProductId,ImageUrl FROM OrderItems ORDER BY Id FOR JSON PATH') | ConvertFrom-Json | ForEach-Object { $_ })
        }
        $before = Get-Audit
        $transaction.Commit(); $transaction.Dispose(); $transaction = $null
        $imagePaths | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $backup -Encoding UTF8
        $before | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $audit 'database-before.json') -Encoding UTF8
        $imagePaths.Products | Select-Object Sku,Name,ImageUrl | Format-Table -AutoSize
        $before | Format-Table -AutoSize
    } elseif ($Mode -eq 'Apply') {
        if (!(Test-Path -LiteralPath $backup)) { throw 'Run Snapshot first.' }
        $original = Get-Content -LiteralPath $backup -Raw -Encoding UTF8 | ConvertFrom-Json
        $manifest = Get-Content -LiteralPath (Join-Path $root 'Database\ProductPhotoManifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($manifest.products.Count -ne $original.Products.Count) { throw 'Manifest must cover every existing product.' }
        $transaction = $connection.BeginTransaction([System.Data.IsolationLevel]::Serializable)
        $before = Get-Audit
        $savedBefore = Get-Content (Join-Path $audit 'database-before.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        if (@(Compare-Object $savedBefore $before -Property Table,Rows,ProtectedDataSHA256).Count) { throw 'Protected data changed since backup. Refusing to apply stale changes.' }
        $productChanges=0; $galleryChanges=0
        foreach ($photo in $manifest.products) {
            $old = @($original.Products | Where-Object { $_.Id -eq $photo.productId })
            if ($old.Count -ne 1 -or $old[0].Slug -ne $photo.slug) { throw 'Product identity mismatch.' }
            foreach ($path in @($photo.mainPath,$photo.detailPath)) { if (!(Test-Path -LiteralPath (Join-Path $root ('src\Client.Web\wwwroot'+$path.Replace('/','\'))))) { throw "Missing local photo: $path" } }
            $command = $connection.CreateCommand(); $command.Transaction=$transaction
            $command.CommandText='UPDATE Products SET ImageUrl=@url WHERE Id=@id AND ImageUrl=@old'
            [void]$command.Parameters.AddWithValue('@url',[string]$photo.mainPath); [void]$command.Parameters.AddWithValue('@id',[Guid]$photo.productId); [void]$command.Parameters.AddWithValue('@old',[string]$old[0].ImageUrl)
            $affected=$command.ExecuteNonQuery(); $command.Dispose()
            if ($affected -ne 1) { throw 'Product path changed since backup; rolled back.' }; $productChanges += $affected
            foreach ($gallery in @($original.ProductImages | Where-Object { $_.ProductId -eq $photo.productId })) {
                if ($gallery.SortOrder -notin @(0,1)) { throw 'Unexpected gallery layout; rolled back.' }
                $url = if ($gallery.SortOrder -eq 0) { $photo.mainPath } else { $photo.detailPath }
                $alt = if ($gallery.SortOrder -eq 0) { $photo.altText } else { $photo.detailAltText }
                $command=$connection.CreateCommand(); $command.Transaction=$transaction
                $command.CommandText='UPDATE ProductImages SET Url=@url,AltText=@alt WHERE Id=@id AND ProductId=@product AND Url=@old'
                [void]$command.Parameters.AddWithValue('@url',[string]$url); [void]$command.Parameters.AddWithValue('@alt',[string]$alt); [void]$command.Parameters.AddWithValue('@id',[Guid]$gallery.Id); [void]$command.Parameters.AddWithValue('@product',[Guid]$photo.productId); [void]$command.Parameters.AddWithValue('@old',[string]$gallery.Url)
                $affected=$command.ExecuteNonQuery(); $command.Dispose()
                if ($affected -ne 1) { throw 'Gallery path changed since backup; rolled back.' }; $galleryChanges += $affected
            }
        }
        $after=Get-Audit
        if (@(Compare-Object $before $after -Property Table,Rows,ProtectedDataSHA256).Count) { throw 'Protected data changed; rolled back.' }
        $transaction.Commit(); $transaction.Dispose(); $transaction=$null
        $after | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $audit 'database-after.json') -Encoding UTF8
        [pscustomobject]@{ProductsUpdated=$productChanges; GalleryRowsUpdated=$galleryChanges; ProtectedTablesVerified=$after.Count; OrderItemsChanged=0} | ConvertTo-Json | Set-Content (Join-Path $audit 'database-update.json') -Encoding UTF8
        Write-Output "Committed only $productChanges Products.ImageUrl and $galleryChanges ProductImages.Url/AltText updates. All protected data hashes match."
    } else {
        $before=Get-Content (Join-Path $audit 'database-before.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        $after=Get-Audit
        $difference=@(Compare-Object $before $after -Property Table,Rows,ProtectedDataSHA256)
        if ($difference.Count) { $difference | Format-Table; throw 'Protected data differs.' }
        $manifest = Get-Content (Join-Path $root 'Database\ProductPhotoManifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        $products = Read-Json 'SELECT Id,ImageUrl FROM Products ORDER BY Id FOR JSON PATH' | ConvertFrom-Json
        $gallery = Read-Json 'SELECT ProductId,Url,AltText,SortOrder FROM ProductImages ORDER BY ProductId,SortOrder FOR JSON PATH' | ConvertFrom-Json
        if ($products.Count -ne $manifest.products.Count -or $gallery.Count -ne 2*$manifest.products.Count) { throw 'Unexpected image record count.' }
        foreach ($photo in $manifest.products) {
            $product = @($products | Where-Object { $_.Id -eq $photo.productId })
            if ($product.Count -ne 1 -or $product[0].ImageUrl -ne $photo.mainPath) { throw 'Product image reference differs from manifest.' }
            foreach ($sortOrder in @(0,1)) {
                $image = @($gallery | Where-Object { $_.ProductId -eq $photo.productId -and $_.SortOrder -eq $sortOrder })
                $expectedUrl = if ($sortOrder -eq 0) { $photo.mainPath } else { $photo.detailPath }
                $expectedAlt = if ($sortOrder -eq 0) { $photo.altText } else { $photo.detailAltText }
                if ($image.Count -ne 1 -or $image[0].Url -ne $expectedUrl -or $image[0].AltText -ne $expectedAlt) { throw 'Gallery reference differs from manifest.' }
            }
        }
        Write-Output "Verified: protected columns and row counts are unchanged across all $($after.Count) tables. Products.RowVersion is excluded because SQL Server automatically advances it on image updates."
    }
} catch { if ($null -ne $transaction) { $transaction.Rollback() }; throw } finally { if ($null -ne $transaction) { $transaction.Dispose() }; $connection.Dispose() }
