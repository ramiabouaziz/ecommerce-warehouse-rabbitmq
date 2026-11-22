using Microsoft.EntityFrameworkCore.Metadata;
namespace OnlineStore.Web.Data.Migrations;

// Frozen v1 model. Do not edit when adding a later migration.
internal static class InitialModelV1
{
    public static void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.15")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);
        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRole", b =>
        {
            b.Property<string>("Id").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("Name").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("NormalizedName").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("nvarchar(max)");
            b.HasKey("Id");
            b.HasIndex("NormalizedName").IsUnique().HasDatabaseName("RoleNameIndex").HasFilter("[NormalizedName] IS NOT NULL");
            b.ToTable("AspNetRoles");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.ApplicationUser", b =>
        {
            b.Property<string>("Id").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("UserName").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("NormalizedUserName").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("Email").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("NormalizedEmail").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<bool>("EmailConfirmed").HasColumnType("bit");
            b.Property<string>("PasswordHash").HasColumnType("nvarchar(max)");
            b.Property<string>("SecurityStamp").HasColumnType("nvarchar(max)");
            b.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("nvarchar(max)");
            b.Property<string>("PhoneNumber").HasMaxLength(30).HasColumnType("nvarchar(30)");
            b.Property<bool>("PhoneNumberConfirmed").HasColumnType("bit");
            b.Property<bool>("TwoFactorEnabled").HasColumnType("bit");
            b.Property<DateTimeOffset?>("LockoutEnd").HasColumnType("datetimeoffset");
            b.Property<bool>("LockoutEnabled").HasColumnType("bit");
            b.Property<int>("AccessFailedCount").HasColumnType("int");
            b.Property<string>("FullName").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("NormalizedUserName").IsUnique().HasDatabaseName("UserNameIndex").HasFilter("[NormalizedUserName] IS NOT NULL");
            b.HasIndex("NormalizedEmail").IsUnique().HasDatabaseName("EmailIndex").HasFilter("[NormalizedEmail] IS NOT NULL");
            b.ToTable("AspNetUsers");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").UseIdentityColumn();
            b.Property<string>("RoleId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("ClaimType").HasColumnType("nvarchar(max)");
            b.Property<string>("ClaimValue").HasColumnType("nvarchar(max)");
            b.HasKey("Id");
            b.HasIndex("RoleId").HasDatabaseName("IX_AspNetRoleClaims_RoleId");
            b.ToTable("AspNetRoleClaims");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").UseIdentityColumn();
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("ClaimType").HasColumnType("nvarchar(max)");
            b.Property<string>("ClaimValue").HasColumnType("nvarchar(max)");
            b.HasKey("Id");
            b.HasIndex("UserId").HasDatabaseName("IX_AspNetUserClaims_UserId");
            b.ToTable("AspNetUserClaims");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
        {
            b.Property<string>("LoginProvider").IsRequired().HasMaxLength(128).HasColumnType("nvarchar(128)");
            b.Property<string>("ProviderKey").IsRequired().HasMaxLength(128).HasColumnType("nvarchar(128)");
            b.Property<string>("ProviderDisplayName").HasColumnType("nvarchar(max)");
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.HasKey("LoginProvider", "ProviderKey");
            b.HasIndex("UserId").HasDatabaseName("IX_AspNetUserLogins_UserId");
            b.ToTable("AspNetUserLogins");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
        {
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("RoleId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.HasKey("UserId", "RoleId");
            b.HasIndex("RoleId").HasDatabaseName("IX_AspNetUserRoles_RoleId");
            b.ToTable("AspNetUserRoles");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
        {
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("LoginProvider").IsRequired().HasMaxLength(128).HasColumnType("nvarchar(128)");
            b.Property<string>("Name").IsRequired().HasMaxLength(128).HasColumnType("nvarchar(128)");
            b.Property<string>("Value").HasColumnType("nvarchar(max)");
            b.HasKey("UserId", "LoginProvider", "Name");
            b.ToTable("AspNetUserTokens");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Category", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("Name").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("Slug").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("Description").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<string>("Icon").IsRequired().HasMaxLength(30).HasColumnType("nvarchar(30)");
            b.HasKey("Id");
            b.HasIndex("Slug").IsUnique().HasDatabaseName("IX_Categories_Slug");
            b.ToTable("Categories");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Product", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("CategoryId").HasColumnType("uniqueidentifier");
            b.Property<string>("Sku").IsRequired().HasMaxLength(60).HasColumnType("nvarchar(60)");
            b.Property<string>("Slug").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<string>("Name").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<string>("Description").IsRequired().HasMaxLength(3000).HasColumnType("nvarchar(3000)");
            b.Property<string>("Brand").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("Specifications").IsRequired().HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<decimal>("Price").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<decimal?>("CompareAtPrice").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<int>("StockQuantity").HasColumnType("int");
            b.Property<int>("ReservedQuantity").HasColumnType("int");
            b.Property<bool>("IsActive").HasColumnType("bit");
            b.Property<bool>("IsFeatured").HasColumnType("bit");
            b.Property<int>("Popularity").HasColumnType("int");
            b.Property<long>("CatalogVersion").HasColumnType("bigint");
            b.Property<long>("StockVersion").HasColumnType("bigint");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<string>("ImageUrl").IsRequired().HasMaxLength(500).HasColumnType("nvarchar(500)");
            b.Property<byte[]>("RowVersion").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().IsRequired().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("Sku").IsUnique().HasDatabaseName("IX_Products_Sku");
            b.HasIndex("Slug").IsUnique().HasDatabaseName("IX_Products_Slug");
            b.HasIndex("IsActive", "CreatedAtUtc").HasDatabaseName("IX_Products_IsActive_CreatedAtUtc");
            b.HasIndex("CategoryId").HasDatabaseName("IX_Products_CategoryId");
            b.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_Price", "[Price] >= 0 AND ([CompareAtPrice] IS NULL OR [CompareAtPrice] >= 0)");
                table.HasCheckConstraint("CK_Products_Stock", "[StockQuantity] >= 0 AND [ReservedQuantity] >= 0");
            });
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.ProductImage", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            b.Property<string>("Url").IsRequired().HasMaxLength(500).HasColumnType("nvarchar(500)");
            b.Property<string>("AltText").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<int>("SortOrder").HasColumnType("int");
            b.HasKey("Id");
            b.HasIndex("ProductId").HasDatabaseName("IX_ProductImages_ProductId");
            b.ToTable("ProductImages");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Address", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("Label").IsRequired().HasMaxLength(40).HasColumnType("nvarchar(40)");
            b.Property<string>("Recipient").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            b.Property<string>("Phone").IsRequired().HasMaxLength(30).HasColumnType("nvarchar(30)");
            b.Property<string>("Line1").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<string>("Line2").HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<string>("City").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("Region").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("PostalCode").IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            b.Property<string>("Country").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<bool>("IsDefault").HasColumnType("bit");
            b.HasKey("Id");
            b.HasIndex("UserId", "IsDefault").IsUnique().HasDatabaseName("IX_Addresses_DefaultPerUser").HasFilter("[IsDefault] = 1");
            b.HasIndex("UserId").HasDatabaseName("IX_Addresses_UserId");
            b.ToTable("Addresses");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Cart", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("UserId").IsUnique().HasDatabaseName("IX_Carts_UserId");
            b.ToTable("Carts");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.CartItem", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("CartId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            b.Property<int>("Quantity").HasColumnType("int");
            b.HasKey("Id");
            b.HasIndex("CartId", "ProductId").IsUnique().HasDatabaseName("IX_CartItems_CartId_ProductId");
            b.HasIndex("ProductId").HasDatabaseName("IX_CartItems_ProductId");
            b.ToTable("CartItems", table =>
            {
                table.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] BETWEEN 1 AND 99");
            });
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Order", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("CheckoutKey").HasColumnType("uniqueidentifier");
            b.Property<string>("Number").IsRequired().HasMaxLength(30).HasColumnType("nvarchar(30)");
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<int>("Status").HasColumnType("int");
            b.Property<int>("ShippingMethod").HasColumnType("int");
            b.Property<decimal>("Subtotal").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<decimal>("Shipping").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<decimal>("Tax").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<decimal>("Total").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<string>("Currency").IsRequired().HasMaxLength(3).HasColumnType("nvarchar(3)");
            b.Property<string>("Recipient").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            b.Property<string>("Phone").IsRequired().HasMaxLength(30).HasColumnType("nvarchar(30)");
            b.Property<string>("AddressLine1").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<string>("AddressLine2").HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<string>("City").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("Region").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("PostalCode").IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            b.Property<string>("Country").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("Note").HasMaxLength(500).HasColumnType("nvarchar(500)");
            b.Property<string>("RejectionReason").HasMaxLength(500).HasColumnType("nvarchar(500)");
            b.Property<string>("TrackingNumber").HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<bool>("CancellationRequested").HasColumnType("bit");
            b.Property<long>("WarehouseSequence").HasColumnType("bigint");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<byte[]>("RowVersion").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().IsRequired().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("CheckoutKey").IsUnique().HasDatabaseName("IX_Orders_CheckoutKey");
            b.HasIndex("Number").IsUnique().HasDatabaseName("IX_Orders_Number");
            b.HasIndex("UserId", "CreatedAtUtc").HasDatabaseName("IX_Orders_UserId_CreatedAtUtc");
            b.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_Totals", "[Subtotal] >= 0 AND [Shipping] >= 0 AND [Tax] >= 0 AND [Total] = [Subtotal] + [Shipping] + [Tax]");
            });
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.OrderItem", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            b.Property<string>("Sku").IsRequired().HasMaxLength(60).HasColumnType("nvarchar(60)");
            b.Property<string>("ProductName").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<string>("ImageUrl").IsRequired().HasMaxLength(500).HasColumnType("nvarchar(500)");
            b.Property<int>("Quantity").HasColumnType("int");
            b.Property<decimal>("UnitPrice").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.HasKey("Id");
            b.HasIndex("OrderId").HasDatabaseName("IX_OrderItems_OrderId");
            b.HasIndex("ProductId").HasDatabaseName("IX_OrderItems_ProductId");
            b.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Values", "[Quantity] BETWEEN 1 AND 99 AND [UnitPrice] >= 0");
            });
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Payment", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("IdempotencyKey").HasColumnType("uniqueidentifier");
            b.Property<decimal>("Amount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<int>("Status").HasColumnType("int");
            b.Property<string>("TransactionId").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("Last4").IsRequired().HasMaxLength(4).HasColumnType("nvarchar(4)");
            b.Property<string>("Brand").IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            b.Property<string>("FailureReason").HasMaxLength(300).HasColumnType("nvarchar(300)");
            b.Property<string>("RefundTransactionId").HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset?>("RefundedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("IdempotencyKey").IsUnique().HasDatabaseName("IX_Payments_IdempotencyKey");
            b.HasIndex("TransactionId").IsUnique().HasDatabaseName("IX_Payments_TransactionId");
            b.HasIndex("OrderId").HasDatabaseName("IX_Payments_OrderId");
            b.ToTable("Payments", table =>
            {
                table.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
            });
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.OrderStatusHistory", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            b.Property<int>("Status").HasColumnType("int");
            b.Property<string>("Note").IsRequired().HasMaxLength(500).HasColumnType("nvarchar(500)");
            b.Property<DateTimeOffset>("OccurredAtUtc").HasColumnType("datetimeoffset");
            b.Property<Guid?>("SourceMessageId").HasColumnType("uniqueidentifier");
            b.HasKey("Id");
            b.HasIndex("OrderId", "OccurredAtUtc").HasDatabaseName("IX_OrderStatusHistory_OrderId_OccurredAtUtc");
            b.ToTable("OrderStatusHistory");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.StockReservation", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            b.Property<int>("Quantity").HasColumnType("int");
            b.Property<bool>("IsActive").HasColumnType("bit");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("OrderId", "ProductId").IsUnique().HasDatabaseName("IX_StockReservations_OrderId_ProductId");
            b.HasIndex("ProductId").HasDatabaseName("IX_StockReservations_ProductId");
            b.ToTable("StockReservations", table =>
            {
                table.HasCheckConstraint("CK_Reservations_Quantity", "[Quantity] BETWEEN 1 AND 99");
            });
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.OutboxMessage", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("CorrelationId").HasColumnType("uniqueidentifier");
            b.Property<string>("Type").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("RoutingKey").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            b.Property<string>("Payload").IsRequired().HasColumnType("nvarchar(max)");
            b.Property<int>("State").HasColumnType("int");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset?>("SentAtUtc").HasColumnType("datetimeoffset");
            b.Property<int>("Attempts").HasColumnType("int");
            b.Property<string>("LastError").HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            b.Property<byte[]>("RowVersion").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().IsRequired().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("State", "CreatedAtUtc").HasDatabaseName("IX_OutboxMessages_State_CreatedAtUtc");
            b.HasIndex("CorrelationId").HasDatabaseName("IX_OutboxMessages_CorrelationId");
            b.ToTable("OutboxMessages");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.InboxMessage", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("CorrelationId").HasColumnType("uniqueidentifier");
            b.Property<string>("Type").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("Outcome").IsRequired().HasMaxLength(40).HasColumnType("nvarchar(40)");
            b.Property<DateTimeOffset>("ProcessedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("CorrelationId").HasDatabaseName("IX_InboxMessages_CorrelationId");
            b.ToTable("InboxMessages");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.DevelopmentEmail", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("Recipient").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("Subject").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<string>("Body").IsRequired().HasColumnType("nvarchar(max)");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("Recipient", "CreatedAtUtc").HasDatabaseName("IX_DevelopmentEmails_Recipient_CreatedAtUtc");
            b.ToTable("DevelopmentEmails");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.WishlistItem", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("UserId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.HasIndex("UserId", "ProductId").IsUnique().HasDatabaseName("IX_WishlistItems_UserId_ProductId");
            b.HasIndex("ProductId").HasDatabaseName("IX_WishlistItems_ProductId");
            b.ToTable("WishlistItems");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
        {
            b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null).WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null).WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Product", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Category", "Category").WithMany("Products").HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Category");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.ProductImage", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Product", "Product").WithMany("Images").HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Product");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Address", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("User");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Cart", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("User");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.CartItem", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Cart", "Cart").WithMany("Items").HasForeignKey("CartId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("OnlineStore.Web.Domain.Product", "Product").WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Cart");
            b.Navigation("Product");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Order", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("User");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.OrderItem", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Order", "Order").WithMany("Items").HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("OnlineStore.Web.Domain.Product", "Product").WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Order");
            b.Navigation("Product");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Payment", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Order", "Order").WithMany("Payments").HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Order");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.OrderStatusHistory", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Order", "Order").WithMany("History").HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Order");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.StockReservation", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.Order", "Order").WithMany("Reservations").HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("OnlineStore.Web.Domain.Product", "Product").WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Order");
            b.Navigation("Product");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.WishlistItem", b =>
        {
            b.HasOne("OnlineStore.Web.Domain.ApplicationUser", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("OnlineStore.Web.Domain.Product", "Product").WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("User");
            b.Navigation("Product");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Category", b =>
        {
            b.Navigation("Products");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Product", b =>
        {
            b.Navigation("Images");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Cart", b =>
        {
            b.Navigation("Items");
        });
        modelBuilder.Entity("OnlineStore.Web.Domain.Order", b =>
        {
            b.Navigation("Items");
            b.Navigation("Payments");
            b.Navigation("History");
            b.Navigation("Reservations");
        });
    }
}
