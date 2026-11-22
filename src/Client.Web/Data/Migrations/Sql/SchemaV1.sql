-- NOVA schema v1. SQL Server only. This batch is embedded in the initial EF migration.
CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(30) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    [FullName] nvarchar(120) NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL;

CREATE TABLE [AspNetRoleClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

CREATE TABLE [AspNetUserClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(128) NOT NULL,
    [ProviderKey] nvarchar(128) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(128) NOT NULL,
    [Name] nvarchar(128) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Categories] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [Slug] nvarchar(100) NOT NULL,
    [Description] nvarchar(200) NOT NULL,
    [Icon] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [IX_Categories_Slug] ON [Categories] ([Slug]);

CREATE TABLE [Products] (
    [Id] uniqueidentifier NOT NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    [Sku] nvarchar(60) NOT NULL,
    [Slug] nvarchar(160) NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Description] nvarchar(3000) NOT NULL,
    [Brand] nvarchar(80) NOT NULL,
    [Specifications] nvarchar(2000) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [CompareAtPrice] decimal(18,2) NULL,
    [StockQuantity] int NOT NULL,
    [ReservedQuantity] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsFeatured] bit NOT NULL,
    [Popularity] int NOT NULL,
    [CatalogVersion] bigint NOT NULL,
    [StockVersion] bigint NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    [ImageUrl] nvarchar(500) NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Products_Price] CHECK ([Price] >= 0 AND ([CompareAtPrice] IS NULL OR [CompareAtPrice] >= 0)),
    CONSTRAINT [CK_Products_Stock] CHECK ([StockQuantity] >= 0 AND [ReservedQuantity] >= 0)
);
CREATE UNIQUE INDEX [IX_Products_Sku] ON [Products] ([Sku]);
CREATE UNIQUE INDEX [IX_Products_Slug] ON [Products] ([Slug]);
CREATE INDEX [IX_Products_IsActive_CreatedAtUtc] ON [Products] ([IsActive], [CreatedAtUtc]);
CREATE INDEX [IX_Products_CategoryId] ON [Products] ([CategoryId]);

CREATE TABLE [ProductImages] (
    [Id] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [Url] nvarchar(500) NOT NULL,
    [AltText] nvarchar(200) NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_ProductImages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProductImages_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE
);
CREATE INDEX [IX_ProductImages_ProductId] ON [ProductImages] ([ProductId]);

CREATE TABLE [Addresses] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [Label] nvarchar(40) NOT NULL,
    [Recipient] nvarchar(120) NOT NULL,
    [Phone] nvarchar(30) NOT NULL,
    [Line1] nvarchar(200) NOT NULL,
    [Line2] nvarchar(200) NULL,
    [City] nvarchar(80) NOT NULL,
    [Region] nvarchar(80) NOT NULL,
    [PostalCode] nvarchar(20) NOT NULL,
    [Country] nvarchar(80) NOT NULL,
    [IsDefault] bit NOT NULL,
    CONSTRAINT [PK_Addresses] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Addresses_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
CREATE UNIQUE INDEX [IX_Addresses_DefaultPerUser] ON [Addresses] ([UserId], [IsDefault]) WHERE [IsDefault] = 1;
CREATE INDEX [IX_Addresses_UserId] ON [Addresses] ([UserId]);

CREATE TABLE [Carts] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [UpdatedAtUtc] datetimeoffset NOT NULL,
    CONSTRAINT [PK_Carts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Carts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
CREATE UNIQUE INDEX [IX_Carts_UserId] ON [Carts] ([UserId]);

CREATE TABLE [CartItems] (
    [Id] uniqueidentifier NOT NULL,
    [CartId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [Quantity] int NOT NULL,
    CONSTRAINT [PK_CartItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CartItems_Carts_CartId] FOREIGN KEY ([CartId]) REFERENCES [Carts] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CartItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_CartItems_Quantity] CHECK ([Quantity] BETWEEN 1 AND 99)
);
CREATE UNIQUE INDEX [IX_CartItems_CartId_ProductId] ON [CartItems] ([CartId], [ProductId]);
CREATE INDEX [IX_CartItems_ProductId] ON [CartItems] ([ProductId]);

CREATE TABLE [Orders] (
    [Id] uniqueidentifier NOT NULL,
    [CheckoutKey] uniqueidentifier NOT NULL,
    [Number] nvarchar(30) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [Status] int NOT NULL,
    [ShippingMethod] int NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [Shipping] decimal(18,2) NOT NULL,
    [Tax] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Currency] nvarchar(3) NOT NULL,
    [Recipient] nvarchar(120) NOT NULL,
    [Phone] nvarchar(30) NOT NULL,
    [AddressLine1] nvarchar(200) NOT NULL,
    [AddressLine2] nvarchar(200) NULL,
    [City] nvarchar(80) NOT NULL,
    [Region] nvarchar(80) NOT NULL,
    [PostalCode] nvarchar(20) NOT NULL,
    [Country] nvarchar(80) NOT NULL,
    [Note] nvarchar(500) NULL,
    [RejectionReason] nvarchar(500) NULL,
    [TrackingNumber] nvarchar(100) NULL,
    [CancellationRequested] bit NOT NULL,
    [WarehouseSequence] bigint NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    [UpdatedAtUtc] datetimeoffset NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Orders_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Orders_Totals] CHECK ([Subtotal] >= 0 AND [Shipping] >= 0 AND [Tax] >= 0 AND [Total] = [Subtotal] + [Shipping] + [Tax])
);
CREATE UNIQUE INDEX [IX_Orders_CheckoutKey] ON [Orders] ([CheckoutKey]);
CREATE UNIQUE INDEX [IX_Orders_Number] ON [Orders] ([Number]);
CREATE INDEX [IX_Orders_UserId_CreatedAtUtc] ON [Orders] ([UserId], [CreatedAtUtc]);

CREATE TABLE [OrderItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrderId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [Sku] nvarchar(60) NOT NULL,
    [ProductName] nvarchar(160) NOT NULL,
    [ImageUrl] nvarchar(500) NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_OrderItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_OrderItems_Values] CHECK ([Quantity] BETWEEN 1 AND 99 AND [UnitPrice] >= 0)
);
CREATE INDEX [IX_OrderItems_OrderId] ON [OrderItems] ([OrderId]);
CREATE INDEX [IX_OrderItems_ProductId] ON [OrderItems] ([ProductId]);

CREATE TABLE [Payments] (
    [Id] uniqueidentifier NOT NULL,
    [OrderId] uniqueidentifier NOT NULL,
    [IdempotencyKey] uniqueidentifier NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Status] int NOT NULL,
    [TransactionId] nvarchar(100) NOT NULL,
    [Last4] nvarchar(4) NOT NULL,
    [Brand] nvarchar(20) NOT NULL,
    [FailureReason] nvarchar(300) NULL,
    [RefundTransactionId] nvarchar(100) NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    [RefundedAtUtc] datetimeoffset NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Payments_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [CK_Payments_Amount] CHECK ([Amount] >= 0)
);
CREATE UNIQUE INDEX [IX_Payments_IdempotencyKey] ON [Payments] ([IdempotencyKey]);
CREATE UNIQUE INDEX [IX_Payments_TransactionId] ON [Payments] ([TransactionId]);
CREATE INDEX [IX_Payments_OrderId] ON [Payments] ([OrderId]);

CREATE TABLE [OrderStatusHistory] (
    [Id] uniqueidentifier NOT NULL,
    [OrderId] uniqueidentifier NOT NULL,
    [Status] int NOT NULL,
    [Note] nvarchar(500) NOT NULL,
    [OccurredAtUtc] datetimeoffset NOT NULL,
    [SourceMessageId] uniqueidentifier NULL,
    CONSTRAINT [PK_OrderStatusHistory] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrderStatusHistory_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);
CREATE INDEX [IX_OrderStatusHistory_OrderId_OccurredAtUtc] ON [OrderStatusHistory] ([OrderId], [OccurredAtUtc]);

CREATE TABLE [StockReservations] (
    [Id] uniqueidentifier NOT NULL,
    [OrderId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [Quantity] int NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    CONSTRAINT [PK_StockReservations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_StockReservations_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_StockReservations_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Reservations_Quantity] CHECK ([Quantity] BETWEEN 1 AND 99)
);
CREATE UNIQUE INDEX [IX_StockReservations_OrderId_ProductId] ON [StockReservations] ([OrderId], [ProductId]);
CREATE INDEX [IX_StockReservations_ProductId] ON [StockReservations] ([ProductId]);

CREATE TABLE [OutboxMessages] (
    [Id] uniqueidentifier NOT NULL,
    [CorrelationId] uniqueidentifier NOT NULL,
    [Type] nvarchar(100) NOT NULL,
    [RoutingKey] nvarchar(120) NOT NULL,
    [Payload] nvarchar(max) NOT NULL,
    [State] int NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    [SentAtUtc] datetimeoffset NULL,
    [Attempts] int NOT NULL,
    [LastError] nvarchar(1000) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_OutboxMessages] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_OutboxMessages_State_CreatedAtUtc] ON [OutboxMessages] ([State], [CreatedAtUtc]);
CREATE INDEX [IX_OutboxMessages_CorrelationId] ON [OutboxMessages] ([CorrelationId]);

CREATE TABLE [InboxMessages] (
    [Id] uniqueidentifier NOT NULL,
    [CorrelationId] uniqueidentifier NOT NULL,
    [Type] nvarchar(100) NOT NULL,
    [Outcome] nvarchar(40) NOT NULL,
    [ProcessedAtUtc] datetimeoffset NOT NULL,
    CONSTRAINT [PK_InboxMessages] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_InboxMessages_CorrelationId] ON [InboxMessages] ([CorrelationId]);

CREATE TABLE [DevelopmentEmails] (
    [Id] uniqueidentifier NOT NULL,
    [Recipient] nvarchar(256) NOT NULL,
    [Subject] nvarchar(200) NOT NULL,
    [Body] nvarchar(max) NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    CONSTRAINT [PK_DevelopmentEmails] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_DevelopmentEmails_Recipient_CreatedAtUtc] ON [DevelopmentEmails] ([Recipient], [CreatedAtUtc]);

CREATE TABLE [WishlistItems] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetimeoffset NOT NULL,
    CONSTRAINT [PK_WishlistItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WishlistItems_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_WishlistItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
);
CREATE UNIQUE INDEX [IX_WishlistItems_UserId_ProductId] ON [WishlistItems] ([UserId], [ProductId]);
CREATE INDEX [IX_WishlistItems_ProductId] ON [WishlistItems] ([ProductId]);

