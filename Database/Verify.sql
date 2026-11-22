USE [OnlineStoreDb];
GO
SELECT DB_NAME() AS CurrentDatabase;
SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory;
SELECT Id, FullName, Email, LockoutEnabled FROM AspNetUsers; -- no password hashes in screenshots
SELECT p.Sku, p.Name, c.Name AS Category, p.Price, p.StockQuantity,
       p.ReservedQuantity, p.StockQuantity-p.ReservedQuantity AS AvailableSnapshot
FROM Products p JOIN Categories c ON c.Id=p.CategoryId ORDER BY p.Name;
SELECT o.Number, u.Email, o.Status, o.Subtotal, o.Shipping, o.Tax, o.Total, o.CancellationRequested
FROM Orders o JOIN AspNetUsers u ON u.Id=o.UserId ORDER BY o.CreatedAtUtc DESC;
SELECT OrderId, Amount, Status, TransactionId, Last4, Brand, FailureReason, RefundTransactionId FROM Payments;
SELECT Id, Type, RoutingKey, State, CreatedAtUtc, SentAtUtc, Attempts FROM OutboxMessages ORDER BY CreatedAtUtc DESC;
SELECT Id, Type, Outcome, ProcessedAtUtc FROM InboxMessages ORDER BY ProcessedAtUtc DESC;
-- The schema deliberately contains no CardNumber, PAN, CVV or CVC column.
SELECT TABLE_NAME, COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME IN ('CardNumber','PAN','CVV','CVC');
