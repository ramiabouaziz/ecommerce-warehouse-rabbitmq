using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineStore.Web.Data;
using OnlineStore.Web.Domain;
using OnlineStore.Web.Services;
using OnlineStore.Web.ViewModels;
using Shared.Contracts;
namespace OnlineStore.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute([System.Runtime.CompilerServices.CallerFilePath] string? sourceFilePath = null, [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0) : base(sourceFilePath, sourceLineNumber)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NOVASTORE_TEST_SQL")))
            Skip = "Opt-in: set NOVASTORE_TEST_SQL to a SQL Server connection with CREATE DATABASE permission. Never substitutes another provider.";
    }
}
public sealed class SqlServerIntegrationTests
{
    private sealed class Database : IAsyncDisposable
    {
        public StoreDbContext Db { get; }
        public Database()
        {
            var connection = Environment.GetEnvironmentVariable("NOVASTORE_TEST_SQL") ?? throw new InvalidOperationException("Set NOVASTORE_TEST_SQL.");
            var builder = new SqlConnectionStringBuilder(connection) { InitialCatalog = "NovaStoreTests_" + Guid.NewGuid().ToString("N") };
            Db = new StoreDbContext(new DbContextOptionsBuilder<StoreDbContext>().UseSqlServer(builder.ConnectionString).Options);
        }
        public async ValueTask DisposeAsync()
        {
            // Only this test's randomly named database is ever removed. OnlineStoreDb is never targeted.
            var name = new SqlConnectionStringBuilder(Db.Database.GetConnectionString()).InitialCatalog;
            if (!name.StartsWith("NovaStoreTests_", StringComparison.Ordinal)) throw new InvalidOperationException("Unsafe test cleanup prevented.");
            try { await Db.Database.EnsureDeletedAsync(); } finally { await Db.DisposeAsync(); }
        }
    }
    private sealed class Notifier : IOrderNotifier
    { public Task NotifyAsync(string userId, Guid orderId, OrderStatus status, CancellationToken ct = default) => Task.CompletedTask; }
    private static IOrderEventPublisher Events(StoreDbContext db) => new OutboxOrderEventPublisher(db, NullLogger<OutboxOrderEventPublisher>.Instance);
    private static OrderService Service(StoreDbContext db) => new(db, new OrderTotalCalculator(Options.Create(new StoreOptions())),
        new MockPaymentService(TimeProvider.System), Events(db), Options.Create(new StoreOptions()), NullLogger<OrderService>.Instance);
    private static OrderStatusUpdateHandler Handler(StoreDbContext db) => new(new SqlIncomingOrderStore(db, new MockPaymentService(TimeProvider.System), Events(db)), new Notifier(), NullLogger<OrderStatusUpdateHandler>.Instance);
    private static async Task<(string UserId, Product Product)> PrepareAsync(StoreDbContext db)
    {
        await db.Database.MigrateAsync();
        var user = new ApplicationUser { UserName = "sqltest@nova.local", Email = "sqltest@nova.local", FullName = "SQL Test" };
        var category = new Category { Name = "Test", Slug = "test" };
        var product = new Product { Category = category, Name = "Test product", Sku = "TEST-001", Slug = "test-product", Price = 29m, StockQuantity = 10, IsActive = true };
        db.Users.Add(user); db.Products.Add(product);
        db.Carts.Add(new Cart { UserId = user.Id, Items = [new CartItem { Product = product, Quantity = 2 }] });
        await db.SaveChangesAsync(); return (user.Id, product);
    }
    private static CheckoutVm Checkout(string card = MockPaymentService.SuccessCard) => new()
    {
        Recipient = "Demo Customer", Phone = "+96170000000", Line1 = "Demo Street", City = "Beirut", Region = "Beirut", Country = "Lebanon",
        Payment = new PaymentInput { CardholderName = "Demo", CardNumber = card, ExpiryMonth = 12, ExpiryYear = 2099, Cvv = "123" }
    };
    [SqlServerFact] public async Task Wishlist_supports_empty_add_category_owner_isolation_and_remove()
    {
        await using var test = new Database(); var db = test.Db;
        var (user, product) = await PrepareAsync(db);
        var wishlist = new WishlistService(db);
        Assert.Empty(await wishlist.ListAsync(user));
        Assert.True(await wishlist.ToggleAsync(user, product.Id));
        db.ChangeTracker.Clear();
        var item = Assert.Single(await wishlist.ListAsync(user));
        Assert.Equal(product.Id, item.Id);
        Assert.Equal("Test", item.Category.Name);
        Assert.Empty(await wishlist.ListAsync("another-customer"));
        Assert.False(await wishlist.ToggleAsync(user, product.Id));
        Assert.Empty(await wishlist.ListAsync(user));
    }
    [SqlServerFact] public async Task Catalogue_messages_create_update_and_ignore_duplicate_or_stale_versions()
    {
        await using var test = new Database(); var db = test.Db;
        var (_, existing) = await PrepareAsync(db);
        var handler = new CatalogUpdateHandler(db, NullLogger<CatalogUpdateHandler>.Instance);
        var id = Guid.NewGuid();
        var message = new ProductUpdatedMessage { ProductId = id, CorrelationId = id,
            CategoryId = existing.CategoryId, CategoryName = "Test", CategorySlug = "test",
            Sku = "QA-NEW", Slug = "qa-new", Name = "New product", Price = 20, CatalogVersion = 1,
            ImageUrl = "/assets/products/halo-wireless-headphones.webp" };
        Assert.Equal("Applied", await handler.ApplyProductAsync(message));
        Assert.Equal("Duplicate", await handler.ApplyProductAsync(message));
        Assert.Equal("Applied", await handler.ApplyProductAsync(message with { MessageId = Guid.NewGuid(), CatalogVersion = 3, Price = 25 }));
        Assert.Equal("IgnoredStale", await handler.ApplyProductAsync(message with { MessageId = Guid.NewGuid(), CatalogVersion = 2, Price = 1 }));
        var stock = new StockChangedMessage { ProductId = id, CorrelationId = id, StockVersion = 3, AvailableQuantity = 7 };
        Assert.Equal("Applied", await handler.ApplyStockAsync(stock));
        Assert.Equal("Duplicate", await handler.ApplyStockAsync(stock));
        Assert.Equal("IgnoredStale", await handler.ApplyStockAsync(stock with { MessageId = Guid.NewGuid(), StockVersion = 2, AvailableQuantity = 99 }));
        db.ChangeTracker.Clear();
        var saved = await db.Products.SingleAsync(x => x.Id == id);
        Assert.Equal(25, saved.Price); Assert.Equal(7, saved.StockQuantity);
        Assert.Equal(5, await db.InboxMessages.CountAsync());
    }
    [SqlServerFact] public async Task Default_address_reassignment_and_deletion_preserve_owner_isolation()
    {
        await using var test = new Database(); var db = test.Db;
        var (user, _) = await PrepareAsync(db); var service = new AddressService(db);
        AddressVm Input(string label) => new() { Label = label, Recipient = "QA", Phone = "+96170000000", Line1 = "Test Street", City = "Beirut", Region = "Beirut", Country = "Lebanon", IsDefault = true };
        await service.SaveAsync(user, Input("First")); await service.SaveAsync(user, Input("Second"));
        var addresses = await service.ListAsync(user);
        Assert.Single(addresses, x => x.IsDefault);
        var second = addresses.Single(x => x.Label == "Second");
        Assert.True(second.IsDefault);
        await Assert.ThrowsAsync<StoreException>(() => service.DeleteAsync("another-customer", second.Id));
        await service.DeleteAsync(user, second.Id);
        Assert.True(Assert.Single(await service.ListAsync(user)).IsDefault);
    }
    [SqlServerFact] public async Task Checkout_commits_one_order_payment_reservation_and_two_events()
    {
        await using var test = new Database(); var db = test.Db; var (user, product) = await PrepareAsync(db); var model = Checkout();
        var first = await Service(db).CheckoutAsync(user, model); var again = await Service(db).CheckoutAsync(user, model);
        Assert.Equal(first.Id, again.Id); Assert.Equal(1, await db.Orders.CountAsync()); Assert.Equal(1, await db.Payments.CountAsync());
        Assert.Equal(2, await db.OutboxMessages.CountAsync()); Assert.Equal(2, product.ReservedQuantity); Assert.Empty(await db.CartItems.ToListAsync());
        Assert.Equal(66.90m, first.Total);
    }
    [SqlServerFact] public async Task Duplicate_message_is_ignored_and_does_not_duplicate_history()
    {
        await using var test = new Database(); var db = test.Db; var (user, _) = await PrepareAsync(db); var order = await Service(db).CheckoutAsync(user, Checkout());
        var message = new OrderStatusChangedMessage { OrderId = order.Id, CorrelationId = order.Id, NewStatus = "Accepted", WarehouseSequence = 1 };
        Assert.Equal("Applied", (await Handler(db).ApplyAsync(message)).Outcome);
        Assert.Equal("Duplicate", (await Handler(db).ApplyAsync(message)).Outcome);
        Assert.Equal(1, await db.InboxMessages.CountAsync()); Assert.Equal(2, await db.OrderStatusHistories.CountAsync());
    }
    [SqlServerFact] public async Task Paid_cancellation_is_a_request_until_confirmed_and_refunded()
    {
        await using var test = new Database(); var db = test.Db; var (user, product) = await PrepareAsync(db); var order = await Service(db).CheckoutAsync(user, Checkout());
        await Service(db).CancelAsync(user, order.Id); Assert.True(order.CancellationRequested); Assert.Equal(OrderStatus.Paid, order.Status);
        await Handler(db).ApplyAsync(new OrderStatusChangedMessage { OrderId = order.Id, CorrelationId = order.Id, NewStatus = "Cancelled", WarehouseSequence = 1 });
        Assert.Equal(OrderStatus.Cancelled, order.Status); Assert.Equal(PaymentStatus.Refunded, order.Payments.Single().Status);
        Assert.Equal(0, product.ReservedQuantity); Assert.False(order.CancellationRequested);
    }
    [SqlServerFact] public async Task Decline_creates_unpaid_order_without_reserving_stock_and_retry_succeeds()
    {
        await using var test = new Database(); var db = test.Db; var (user, product) = await PrepareAsync(db); var order = await Service(db).CheckoutAsync(user, Checkout(MockPaymentService.DeclinedCard));
        Assert.Equal(OrderStatus.PendingPayment, order.Status); Assert.Equal(0, product.ReservedQuantity);
        await Service(db).RetryPaymentAsync(user, new RetryPaymentVm { OrderId = order.Id, Payment = Checkout().Payment });
        Assert.Equal(OrderStatus.Paid, order.Status); Assert.Equal(2, product.ReservedQuantity); Assert.Equal(2, order.Payments.Count);
    }
    [SqlServerFact] public async Task Stale_stock_snapshot_can_reconcile_a_covered_reservation_without_rolling_stock_back()
    {
        await using var test = new Database(); var db = test.Db; var (user, product) = await PrepareAsync(db); var order = await Service(db).CheckoutAsync(user, Checkout());
        var handler = new CatalogUpdateHandler(db, NullLogger<CatalogUpdateHandler>.Instance);
        await handler.ApplyStockAsync(new StockChangedMessage { ProductId = product.Id, CorrelationId = product.Id, StockVersion = 3, AvailableQuantity = 7 });
        await handler.ApplyStockAsync(new StockChangedMessage { ProductId = product.Id, CorrelationId = product.Id, StockVersion = 2, AvailableQuantity = 8, CoveredOrderIds = [order.Id] });
        Assert.Equal(7, product.StockQuantity); Assert.Equal(3L, product.StockVersion); Assert.Equal(0, product.ReservedQuantity);
    }
    [SqlServerFact] public async Task Declined_publication_cannot_mark_a_locally_retried_payment_as_sent()
    {
        await using var test = new Database(); var db = test.Db; var (user, _) = await PrepareAsync(db);
        var order = await Service(db).CheckoutAsync(user, Checkout(MockPaymentService.DeclinedCard));
        var originalMessages = await db.OutboxMessages.Where(x => x.CorrelationId == order.Id).Select(x => x.Id).ToListAsync();
        await Service(db).RetryPaymentAsync(user, new RetryPaymentVm { OrderId = order.Id, Payment = Checkout().Payment });
        var recorder = new OutboxDeliveryRecorder(db, new Notifier(), NullLogger<OutboxDeliveryRecorder>.Instance);
        foreach (var messageId in originalMessages) await recorder.MarkDeliveredAsync(messageId);
        Assert.Equal(OrderStatus.Paid, order.Status);
        var successfulMessage = await db.OutboxMessages.SingleAsync(x => x.CorrelationId == order.Id && !originalMessages.Contains(x.Id));
        await recorder.MarkDeliveredAsync(successfulMessage.Id);
        Assert.Equal(OrderStatus.SentToWarehouse, order.Status);
    }

}
