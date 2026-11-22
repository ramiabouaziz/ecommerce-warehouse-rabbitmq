using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace OnlineStore.Web.Data;

/// <summary>Explicit SQL Server mappings. Business services never use another provider.</summary>
internal static class StoreModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdentityRole>(b =>
        {
            b.ToTable("AspNetRoles");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.Name).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired(false);
            b.Property(x => x.NormalizedName).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired(false);
            b.Property(x => x.ConcurrencyStamp).HasColumnType("nvarchar(max)").IsRequired(false).IsConcurrencyToken();
            b.HasIndex(x => x.NormalizedName).HasDatabaseName("RoleNameIndex").IsUnique().HasFilter("[NormalizedName] IS NOT NULL");
        });
        modelBuilder.Entity<ApplicationUser>(b =>
        {
            b.ToTable("AspNetUsers");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.UserName).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired(false);
            b.Property(x => x.NormalizedUserName).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired(false);
            b.Property(x => x.Email).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired(false);
            b.Property(x => x.NormalizedEmail).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired(false);
            b.Property(x => x.EmailConfirmed).HasColumnType("bit");
            b.Property(x => x.PasswordHash).HasColumnType("nvarchar(max)").IsRequired(false);
            b.Property(x => x.SecurityStamp).HasColumnType("nvarchar(max)").IsRequired(false);
            b.Property(x => x.ConcurrencyStamp).HasColumnType("nvarchar(max)").IsRequired(false).IsConcurrencyToken();
            b.Property(x => x.PhoneNumber).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired(false);
            b.Property(x => x.PhoneNumberConfirmed).HasColumnType("bit");
            b.Property(x => x.TwoFactorEnabled).HasColumnType("bit");
            b.Property(x => x.LockoutEnd).HasColumnType("datetimeoffset");
            b.Property(x => x.LockoutEnabled).HasColumnType("bit");
            b.Property(x => x.AccessFailedCount).HasColumnType("int");
            b.Property(x => x.FullName).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => x.NormalizedUserName).HasDatabaseName("UserNameIndex").IsUnique().HasFilter("[NormalizedUserName] IS NOT NULL");
            b.HasIndex(x => x.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        });
        modelBuilder.Entity<IdentityRoleClaim<string>>(b =>
        {
            b.ToTable("AspNetRoleClaims");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
            b.Property(x => x.RoleId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.ClaimType).HasColumnType("nvarchar(max)").IsRequired(false);
            b.Property(x => x.ClaimValue).HasColumnType("nvarchar(max)").IsRequired(false);
            b.HasIndex(x => x.RoleId).HasDatabaseName("IX_AspNetRoleClaims_RoleId");
            b.HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<IdentityUserClaim<string>>(b =>
        {
            b.ToTable("AspNetUserClaims");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.ClaimType).HasColumnType("nvarchar(max)").IsRequired(false);
            b.Property(x => x.ClaimValue).HasColumnType("nvarchar(max)").IsRequired(false);
            b.HasIndex(x => x.UserId).HasDatabaseName("IX_AspNetUserClaims_UserId");
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<IdentityUserLogin<string>>(b =>
        {
            b.ToTable("AspNetUserLogins");
            b.HasKey(x => new { x.LoginProvider, x.ProviderKey });
            b.Property(x => x.LoginProvider).HasColumnType("nvarchar(128)").HasMaxLength(128).IsRequired();
            b.Property(x => x.ProviderKey).HasColumnType("nvarchar(128)").HasMaxLength(128).IsRequired();
            b.Property(x => x.ProviderDisplayName).HasColumnType("nvarchar(max)").IsRequired(false);
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.HasIndex(x => x.UserId).HasDatabaseName("IX_AspNetUserLogins_UserId");
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<IdentityUserRole<string>>(b =>
        {
            b.ToTable("AspNetUserRoles");
            b.HasKey(x => new { x.UserId, x.RoleId });
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.RoleId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.HasIndex(x => x.RoleId).HasDatabaseName("IX_AspNetUserRoles_RoleId");
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<IdentityUserToken<string>>(b =>
        {
            b.ToTable("AspNetUserTokens");
            b.HasKey(x => new { x.UserId, x.LoginProvider, x.Name });
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.LoginProvider).HasColumnType("nvarchar(128)").HasMaxLength(128).IsRequired();
            b.Property(x => x.Name).HasColumnType("nvarchar(128)").HasMaxLength(128).IsRequired();
            b.Property(x => x.Value).HasColumnType("nvarchar(max)").IsRequired(false);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<Category>(b =>
        {
            b.ToTable("Categories");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.Name).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.Slug).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            b.Property(x => x.Description).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            b.Property(x => x.Icon).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
            b.HasIndex(x => x.Slug).HasDatabaseName("IX_Categories_Slug").IsUnique();
        });
        modelBuilder.Entity<Product>(b =>
        {
            b.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_Price", "[Price] >= 0 AND ([CompareAtPrice] IS NULL OR [CompareAtPrice] >= 0)");
                table.HasCheckConstraint("CK_Products_Stock", "[StockQuantity] >= 0 AND [ReservedQuantity] >= 0");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.CategoryId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Sku).HasColumnType("nvarchar(60)").HasMaxLength(60).IsRequired();
            b.Property(x => x.Slug).HasColumnType("nvarchar(160)").HasMaxLength(160).IsRequired();
            b.Property(x => x.Name).HasColumnType("nvarchar(160)").HasMaxLength(160).IsRequired();
            b.Property(x => x.Description).HasColumnType("nvarchar(3000)").HasMaxLength(3000).IsRequired();
            b.Property(x => x.Brand).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.Specifications).HasColumnType("nvarchar(2000)").HasMaxLength(2000).IsRequired();
            b.Property(x => x.Price).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.CompareAtPrice).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.StockQuantity).HasColumnType("int");
            b.Property(x => x.ReservedQuantity).HasColumnType("int");
            b.Property(x => x.IsActive).HasColumnType("bit");
            b.Property(x => x.IsFeatured).HasColumnType("bit");
            b.Property(x => x.Popularity).HasColumnType("int");
            b.Property(x => x.CatalogVersion).HasColumnType("bigint");
            b.Property(x => x.StockVersion).HasColumnType("bigint");
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.ImageUrl).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired();
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => x.Sku).HasDatabaseName("IX_Products_Sku").IsUnique();
            b.HasIndex(x => x.Slug).HasDatabaseName("IX_Products_Slug").IsUnique();
            b.HasIndex(x => new { x.IsActive, x.CreatedAtUtc }).HasDatabaseName("IX_Products_IsActive_CreatedAtUtc");
            b.HasIndex(x => x.CategoryId).HasDatabaseName("IX_Products_CategoryId");
            b.HasOne<Category>(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity<ProductImage>(b =>
        {
            b.ToTable("ProductImages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.ProductId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Url).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired();
            b.Property(x => x.AltText).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            b.Property(x => x.SortOrder).HasColumnType("int");
            b.HasIndex(x => x.ProductId).HasDatabaseName("IX_ProductImages_ProductId");
            b.HasOne<Product>(x => x.Product).WithMany(x => x.Images).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<Address>(b =>
        {
            b.ToTable("Addresses");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.Label).HasColumnType("nvarchar(40)").HasMaxLength(40).IsRequired();
            b.Property(x => x.Recipient).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
            b.Property(x => x.Phone).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
            b.Property(x => x.Line1).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            b.Property(x => x.Line2).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired(false);
            b.Property(x => x.City).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.Region).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.PostalCode).HasColumnType("nvarchar(20)").HasMaxLength(20).IsRequired();
            b.Property(x => x.Country).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.IsDefault).HasColumnType("bit");
            b.HasIndex(x => new { x.UserId, x.IsDefault }).HasDatabaseName("IX_Addresses_DefaultPerUser").IsUnique().HasFilter("[IsDefault] = 1");
            b.HasIndex(x => x.UserId).HasDatabaseName("IX_Addresses_UserId");
            b.HasOne<ApplicationUser>(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<Cart>(b =>
        {
            b.ToTable("Carts");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.UpdatedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => x.UserId).HasDatabaseName("IX_Carts_UserId").IsUnique();
            b.HasOne<ApplicationUser>(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<CartItem>(b =>
        {
            b.ToTable("CartItems", table =>
            {
                table.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] BETWEEN 1 AND 99");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.CartId).HasColumnType("uniqueidentifier");
            b.Property(x => x.ProductId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Quantity).HasColumnType("int");
            b.HasIndex(x => new { x.CartId, x.ProductId }).HasDatabaseName("IX_CartItems_CartId_ProductId").IsUnique();
            b.HasIndex(x => x.ProductId).HasDatabaseName("IX_CartItems_ProductId");
            b.HasOne<Cart>(x => x.Cart).WithMany(x => x.Items).HasForeignKey(x => x.CartId).OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne<Product>(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity<Order>(b =>
        {
            b.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_Totals", "[Subtotal] >= 0 AND [Shipping] >= 0 AND [Tax] >= 0 AND [Total] = [Subtotal] + [Shipping] + [Tax]");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.CheckoutKey).HasColumnType("uniqueidentifier");
            b.Property(x => x.Number).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.Status).HasColumnType("int");
            b.Property(x => x.ShippingMethod).HasColumnType("int");
            b.Property(x => x.Subtotal).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.Shipping).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.Tax).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.Total).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.Currency).HasColumnType("nvarchar(3)").HasMaxLength(3).IsRequired();
            b.Property(x => x.Recipient).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
            b.Property(x => x.Phone).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
            b.Property(x => x.AddressLine1).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            b.Property(x => x.AddressLine2).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired(false);
            b.Property(x => x.City).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.Region).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.PostalCode).HasColumnType("nvarchar(20)").HasMaxLength(20).IsRequired();
            b.Property(x => x.Country).HasColumnType("nvarchar(80)").HasMaxLength(80).IsRequired();
            b.Property(x => x.Note).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired(false);
            b.Property(x => x.RejectionReason).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired(false);
            b.Property(x => x.TrackingNumber).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired(false);
            b.Property(x => x.CancellationRequested).HasColumnType("bit");
            b.Property(x => x.WarehouseSequence).HasColumnType("bigint");
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.UpdatedAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => x.CheckoutKey).HasDatabaseName("IX_Orders_CheckoutKey").IsUnique();
            b.HasIndex(x => x.Number).HasDatabaseName("IX_Orders_Number").IsUnique();
            b.HasIndex(x => new { x.UserId, x.CreatedAtUtc }).HasDatabaseName("IX_Orders_UserId_CreatedAtUtc");
            b.HasOne<ApplicationUser>(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity<OrderItem>(b =>
        {
            b.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Values", "[Quantity] BETWEEN 1 AND 99 AND [UnitPrice] >= 0");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.OrderId).HasColumnType("uniqueidentifier");
            b.Property(x => x.ProductId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Sku).HasColumnType("nvarchar(60)").HasMaxLength(60).IsRequired();
            b.Property(x => x.ProductName).HasColumnType("nvarchar(160)").HasMaxLength(160).IsRequired();
            b.Property(x => x.ImageUrl).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired();
            b.Property(x => x.Quantity).HasColumnType("int");
            b.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.HasIndex(x => x.OrderId).HasDatabaseName("IX_OrderItems_OrderId");
            b.HasIndex(x => x.ProductId).HasDatabaseName("IX_OrderItems_ProductId");
            b.HasOne<Order>(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne<Product>(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity<Payment>(b =>
        {
            b.ToTable("Payments", table =>
            {
                table.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.OrderId).HasColumnType("uniqueidentifier");
            b.Property(x => x.IdempotencyKey).HasColumnType("uniqueidentifier");
            b.Property(x => x.Amount).HasColumnType("decimal(18,2)").HasPrecision(18, 2);
            b.Property(x => x.Status).HasColumnType("int");
            b.Property(x => x.TransactionId).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            b.Property(x => x.Last4).HasColumnType("nvarchar(4)").HasMaxLength(4).IsRequired();
            b.Property(x => x.Brand).HasColumnType("nvarchar(20)").HasMaxLength(20).IsRequired();
            b.Property(x => x.FailureReason).HasColumnType("nvarchar(300)").HasMaxLength(300).IsRequired(false);
            b.Property(x => x.RefundTransactionId).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired(false);
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.RefundedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => x.IdempotencyKey).HasDatabaseName("IX_Payments_IdempotencyKey").IsUnique();
            b.HasIndex(x => x.TransactionId).HasDatabaseName("IX_Payments_TransactionId").IsUnique();
            b.HasIndex(x => x.OrderId).HasDatabaseName("IX_Payments_OrderId");
            b.HasOne<Order>(x => x.Order).WithMany(x => x.Payments).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<OrderStatusHistory>(b =>
        {
            b.ToTable("OrderStatusHistory");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.OrderId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Status).HasColumnType("int");
            b.Property(x => x.Note).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired();
            b.Property(x => x.OccurredAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.SourceMessageId).HasColumnType("uniqueidentifier");
            b.HasIndex(x => new { x.OrderId, x.OccurredAtUtc }).HasDatabaseName("IX_OrderStatusHistory_OrderId_OccurredAtUtc");
            b.HasOne<Order>(x => x.Order).WithMany(x => x.History).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity<StockReservation>(b =>
        {
            b.ToTable("StockReservations", table =>
            {
                table.HasCheckConstraint("CK_Reservations_Quantity", "[Quantity] BETWEEN 1 AND 99");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.OrderId).HasColumnType("uniqueidentifier");
            b.Property(x => x.ProductId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Quantity).HasColumnType("int");
            b.Property(x => x.IsActive).HasColumnType("bit");
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => new { x.OrderId, x.ProductId }).HasDatabaseName("IX_StockReservations_OrderId_ProductId").IsUnique();
            b.HasIndex(x => x.ProductId).HasDatabaseName("IX_StockReservations_ProductId");
            b.HasOne<Order>(x => x.Order).WithMany(x => x.Reservations).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne<Product>(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable("OutboxMessages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.CorrelationId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Type).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            b.Property(x => x.RoutingKey).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
            b.Property(x => x.Payload).HasColumnType("nvarchar(max)").IsRequired();
            b.Property(x => x.State).HasColumnType("int");
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.SentAtUtc).HasColumnType("datetimeoffset");
            b.Property(x => x.Attempts).HasColumnType("int");
            b.Property(x => x.LastError).HasColumnType("nvarchar(1000)").HasMaxLength(1000).IsRequired(false);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => new { x.State, x.CreatedAtUtc }).HasDatabaseName("IX_OutboxMessages_State_CreatedAtUtc");
            b.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_OutboxMessages_CorrelationId");
        });
        modelBuilder.Entity<InboxMessage>(b =>
        {
            b.ToTable("InboxMessages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.CorrelationId).HasColumnType("uniqueidentifier");
            b.Property(x => x.Type).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            b.Property(x => x.Outcome).HasColumnType("nvarchar(40)").HasMaxLength(40).IsRequired();
            b.Property(x => x.ProcessedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_InboxMessages_CorrelationId");
        });
        modelBuilder.Entity<DevelopmentEmail>(b =>
        {
            b.ToTable("DevelopmentEmails");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.Recipient).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired();
            b.Property(x => x.Subject).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            b.Property(x => x.Body).HasColumnType("nvarchar(max)").IsRequired();
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => new { x.Recipient, x.CreatedAtUtc }).HasDatabaseName("IX_DevelopmentEmails_Recipient_CreatedAtUtc");
        });
        modelBuilder.Entity<WishlistItem>(b =>
        {
            b.ToTable("WishlistItems");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever();
            b.Property(x => x.UserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
            b.Property(x => x.ProductId).HasColumnType("uniqueidentifier");
            b.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset");
            b.HasIndex(x => new { x.UserId, x.ProductId }).HasDatabaseName("IX_WishlistItems_UserId_ProductId").IsUnique();
            b.HasIndex(x => x.ProductId).HasDatabaseName("IX_WishlistItems_ProductId");
            b.HasOne<ApplicationUser>(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne<Product>(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }
}
