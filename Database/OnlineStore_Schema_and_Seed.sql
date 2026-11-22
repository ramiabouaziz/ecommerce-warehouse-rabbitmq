-- NOVA OnlineStoreDb: SQL Server schema + optional demo fixtures.
-- Open in SSMS as a user with CREATE DATABASE / schema permissions. Uses no SQLCMD variables.
-- This script never drops or overwrites existing tables or data.
USE [master];
GO
IF DB_ID(N'OnlineStoreDb') IS NULL EXEC(N'CREATE DATABASE [OnlineStoreDb]');
GO
USE [OnlineStoreDb];
GO
SET XACT_ABORT ON;
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] ([MigrationId] nvarchar(150) NOT NULL, [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId]));
END;
GO
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId]=N'20261115000100_InitialCreate')
BEGIN
    BEGIN TRANSACTION;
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


    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20261115000100_InitialCreate', N'10.0.15');
    COMMIT;
END;
GO
-- Change this to 0 for a schema-only installation. Demo accounts must never be enabled for public deployment.
DECLARE @SeedDemoData bit = 1;
IF @SeedDemoData = 1
BEGIN
    BEGIN TRANSACTION;
-- Demonstration fixtures only. Passwords are Identity V3 hashes, never plaintext in SQL tables.
IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName]=N'CUSTOMER')
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (N'97906c91-6915-5363-9095-b61ea80397a7', N'Customer', N'CUSTOMER', N'414f4ae8-9394-57ce-a443-8e06fbdf0521');
IF NOT EXISTS (SELECT 1 FROM [AspNetUsers] WHERE [Id]=N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8')
    INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumber], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnd], [LockoutEnabled], [AccessFailedCount], [FullName], [CreatedAtUtc])
    VALUES (N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8', N'demo@nova.local', N'DEMO@NOVA.LOCAL', N'demo@nova.local', N'DEMO@NOVA.LOCAL', 1, N'AQAAAAIAAYagAAAAEW5vdmFkZW1vMDAwMDAwMDAxcPmZIk/wPfCrRCaXHtv+w/Ncpy7FxGIC+dFXMNQZWgE=', N'd0f9f5cd-08d9-5dc6-a63e-d7471aa17417', N'45e36d52-0adf-5738-99ed-c4c36dcc2b75', N'+96100000000', 0, 0, NULL, 1, 0, N'Demo Customer', N'2026-11-01T10:00:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [AspNetUserRoles] ur JOIN [AspNetRoles] r ON r.Id=ur.RoleId WHERE ur.UserId=N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8' AND r.NormalizedName=N'CUSTOMER')
    INSERT INTO [AspNetUserRoles] ([UserId],[RoleId]) SELECT N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8',[Id] FROM [AspNetRoles] WHERE [NormalizedName]=N'CUSTOMER';
IF NOT EXISTS (SELECT 1 FROM [Addresses] WHERE [Id]=N'51b4eb27-c168-5d2a-acd2-f8894bdf684b')
    INSERT INTO [Addresses] ([Id], [UserId], [Label], [Recipient], [Phone], [Line1], [Line2], [City], [Region], [PostalCode], [Country], [IsDefault])
    VALUES (N'51b4eb27-c168-5d2a-acd2-f8894bdf684b', N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8', N'Home', N'Demo Customer', N'+96100000000', N'Demo delivery address', NULL, N'Beirut', N'Beirut', N'', N'Lebanon', 1);
IF NOT EXISTS (SELECT 1 FROM [Carts] WHERE [Id]=N'a4e1632f-f09d-51b2-b23d-01b4608b631d')
    INSERT INTO [Carts] ([Id], [UserId], [UpdatedAtUtc])
    VALUES (N'a4e1632f-f09d-51b2-b23d-01b4608b631d', N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8', N'2026-11-01T10:00:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [AspNetUsers] WHERE [Id]=N'e92626a1-8961-5e76-93ee-2579af4a2524')
    INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumber], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnd], [LockoutEnabled], [AccessFailedCount], [FullName], [CreatedAtUtc])
    VALUES (N'e92626a1-8961-5e76-93ee-2579af4a2524', N'alex@nova.local', N'ALEX@NOVA.LOCAL', N'alex@nova.local', N'ALEX@NOVA.LOCAL', 1, N'AQAAAAIAAYagAAAAEW5vdmFkZW1vMDAwMDAwMDAxcPmZIk/wPfCrRCaXHtv+w/Ncpy7FxGIC+dFXMNQZWgE=', N'64beba8a-90cb-5e53-9ec5-d49d5172b273', N'1cb2f18b-350c-52e0-9489-2ae3b394347c', N'+96100000000', 0, 0, NULL, 1, 0, N'Alex Example', N'2026-11-01T10:00:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [AspNetUserRoles] ur JOIN [AspNetRoles] r ON r.Id=ur.RoleId WHERE ur.UserId=N'e92626a1-8961-5e76-93ee-2579af4a2524' AND r.NormalizedName=N'CUSTOMER')
    INSERT INTO [AspNetUserRoles] ([UserId],[RoleId]) SELECT N'e92626a1-8961-5e76-93ee-2579af4a2524',[Id] FROM [AspNetRoles] WHERE [NormalizedName]=N'CUSTOMER';
IF NOT EXISTS (SELECT 1 FROM [Addresses] WHERE [Id]=N'5d497fdd-e035-5ce0-8fd7-86dacbe71ecd')
    INSERT INTO [Addresses] ([Id], [UserId], [Label], [Recipient], [Phone], [Line1], [Line2], [City], [Region], [PostalCode], [Country], [IsDefault])
    VALUES (N'5d497fdd-e035-5ce0-8fd7-86dacbe71ecd', N'e92626a1-8961-5e76-93ee-2579af4a2524', N'Home', N'Alex Example', N'+96100000000', N'Demo delivery address', NULL, N'Beirut', N'Beirut', N'', N'Lebanon', 1);
IF NOT EXISTS (SELECT 1 FROM [Carts] WHERE [Id]=N'870e6a64-822b-5580-9d89-25ded1e56074')
    INSERT INTO [Carts] ([Id], [UserId], [UpdatedAtUtc])
    VALUES (N'870e6a64-822b-5580-9d89-25ded1e56074', N'e92626a1-8961-5e76-93ee-2579af4a2524', N'2026-11-01T10:00:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Id]=N'79a13474-4497-5ca1-94fe-66bfcb735149')
    INSERT INTO [Categories] ([Id], [Name], [Slug], [Description], [Icon])
    VALUES (N'79a13474-4497-5ca1-94fe-66bfcb735149', N'Audio', N'audio', N'Sound for your own little world.', N'headphones');
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Id]=N'a1d74eba-dd66-5733-8331-937056b0cac8')
    INSERT INTO [Categories] ([Id], [Name], [Slug], [Description], [Icon])
    VALUES (N'a1d74eba-dd66-5733-8331-937056b0cac8', N'Workspace', N'workspace', N'Make room for your best ideas.', N'grid');
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Id]=N'bf5777a0-fad8-5039-90bf-f3aeef29867d')
    INSERT INTO [Categories] ([Id], [Name], [Slug], [Description], [Icon])
    VALUES (N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'Lighting', N'lighting', N'Set a softer kind of mood.', N'sun');
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Id]=N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0')
    INSERT INTO [Categories] ([Id], [Name], [Slug], [Description], [Icon])
    VALUES (N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'Carry', N'carry', N'Good company for wherever you go.', N'bag');
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Id]=N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f')
    INSERT INTO [Categories] ([Id], [Name], [Slug], [Description], [Icon])
    VALUES (N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'Home', N'home', N'Small details. A better everyday.', N'home');
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Id]=N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57')
    INSERT INTO [Categories] ([Id], [Name], [Slug], [Description], [Icon])
    VALUES (N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'Everyday', N'everyday', N'The essentials, thoughtfully remade.', N'sparkles');
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'c9df05c6-4dfe-5565-853f-7141d41d8b83')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'c9df05c6-4dfe-5565-853f-7141d41d8b83', N'79a13474-4497-5ca1-94fe-66bfcb735149', N'NV-0001', N'halo-wireless-headphones', N'Halo Wireless Headphones', N'Halo Wireless Headphones brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'40-hour battery | Active noise cancellation | USB-C charging', 129, 149, 15, 1, 1, 1, 989, 1, 1, N'2026-11-14T10:00:00+00:00', N'/assets/products/halo-wireless-headphones.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'4158faba-f7fa-5131-9ee8-8414a8c2503f')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'4158faba-f7fa-5131-9ee8-8414a8c2503f', N'c9df05c6-4dfe-5565-853f-7141d41d8b83', N'/assets/products/halo-wireless-headphones.webp', N'Black over-ear wireless headphones on yellow — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'9f441608-4043-5c57-8f6f-f7aba8010a0e')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'9f441608-4043-5c57-8f6f-f7aba8010a0e', N'c9df05c6-4dfe-5565-853f-7141d41d8b83', N'/assets/products/halo-wireless-headphones-detail.webp', N'Black over-ear wireless headphones on yellow — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'ff94661f-406b-5097-9f8a-e793c6088fa0')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'ff94661f-406b-5097-9f8a-e793c6088fa0', N'79a13474-4497-5ca1-94fe-66bfcb735149', N'NV-0002', N'airwave-wireless-earbuds', N'Airwave Wireless Earbuds', N'Airwave Wireless Earbuds brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'24-hour case battery | Touch controls | Compact charging case', 79, NULL, 16, 0, 1, 0, 54, 1, 1, N'2026-11-13T10:00:00+00:00', N'/assets/products/airwave-wireless-earbuds.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'baf6686e-fb65-55aa-8263-900709bb85a0')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'baf6686e-fb65-55aa-8263-900709bb85a0', N'ff94661f-406b-5097-9f8a-e793c6088fa0', N'/assets/products/airwave-wireless-earbuds.webp', N'White wireless earbuds in an open charging case — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'a8e70618-be09-5653-a259-7d89c0e8ff9b')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'a8e70618-be09-5653-a259-7d89c0e8ff9b', N'ff94661f-406b-5097-9f8a-e793c6088fa0', N'/assets/products/airwave-wireless-earbuds-detail.webp', N'White wireless earbuds in an open charging case — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'596b6ac9-affb-50c1-9eaa-a463419ded41')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'596b6ac9-affb-50c1-9eaa-a463419ded41', N'79a13474-4497-5ca1-94fe-66bfcb735149', N'NV-0003', N'pebble-portable-speaker', N'Pebble Portable Speaker', N'Pebble Portable Speaker brings considered design to the things you use most. A clay-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'12-hour battery | Wireless audio | Woven fabric finish', 49, NULL, 17, 0, 1, 0, 56, 1, 1, N'2026-11-12T10:00:00+00:00', N'/assets/products/pebble-portable-speaker.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'08520f90-79c5-57ab-ac88-27b1cbeb3d6f')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'08520f90-79c5-57ab-ac88-27b1cbeb3d6f', N'596b6ac9-affb-50c1-9eaa-a463419ded41', N'/assets/products/pebble-portable-speaker.webp', N'Round portable speaker with a carrying strap — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'2fb8e8a9-82ac-5d1c-8ab1-cdbc6e21b586')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'2fb8e8a9-82ac-5d1c-8ab1-cdbc6e21b586', N'596b6ac9-affb-50c1-9eaa-a463419ded41', N'/assets/products/pebble-portable-speaker-detail.webp', N'Round portable speaker with a carrying strap — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'8877dd4a-9e71-58f4-846a-88be53c06bab')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'8877dd4a-9e71-58f4-846a-88be53c06bab', N'79a13474-4497-5ca1-94fe-66bfcb735149', N'NV-0004', N'arc-studio-headphones', N'Arc Studio Headphones', N'Arc Studio Headphones brings considered design to the things you use most. A ink-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Over-ear comfort | Balanced studio sound | Detachable cable', 159, NULL, 2, 0, 1, 0, 58, 1, 1, N'2026-11-11T10:00:00+00:00', N'/assets/products/arc-studio-headphones.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'07b1394e-6a7c-5bf7-a78c-409d92c20731')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'07b1394e-6a7c-5bf7-a78c-409d92c20731', N'8877dd4a-9e71-58f4-846a-88be53c06bab', N'/assets/products/arc-studio-headphones.webp', N'Black wired studio headphones with a coiled cable — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'36f3abc0-361d-5526-8353-992f38358649')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'36f3abc0-361d-5526-8353-992f38358649', N'8877dd4a-9e71-58f4-846a-88be53c06bab', N'/assets/products/arc-studio-headphones-detail.webp', N'Black wired studio headphones with a coiled cable — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'4dc14a99-1159-54c4-9719-2e6e7763a9b3')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'4dc14a99-1159-54c4-9719-2e6e7763a9b3', N'79a13474-4497-5ca1-94fe-66bfcb735149', N'NV-0005', N'room-one-speaker', N'Room One Speaker', N'Room One Speaker brings considered design to the things you use most. A sand-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Room-filling sound | USB-C power | Soft-touch controls', 119, NULL, 19, 0, 1, 0, 60, 1, 1, N'2026-11-10T10:00:00+00:00', N'/assets/products/room-one-speaker.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'128431d2-1b26-5f49-8e38-c19bef5e015e')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'128431d2-1b26-5f49-8e38-c19bef5e015e', N'4dc14a99-1159-54c4-9719-2e6e7763a9b3', N'/assets/products/room-one-speaker.webp', N'Round dark home speaker viewed from above — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'10b12c0a-efdc-56df-ae0e-73e0415e26c2')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'10b12c0a-efdc-56df-ae0e-73e0415e26c2', N'4dc14a99-1159-54c4-9719-2e6e7763a9b3', N'/assets/products/room-one-speaker-detail.webp', N'Round dark home speaker viewed from above — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'2e6f8e8c-b03b-5a3f-b102-d404c3ab8ddd')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'2e6f8e8c-b03b-5a3f-b102-d404c3ab8ddd', N'79a13474-4497-5ca1-94fe-66bfcb735149', N'NV-0006', N'pocket-digital-radio', N'Pocket Digital Radio', N'Pocket Digital Radio brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Digital tuning | Rechargeable battery | Carry handle', 59, NULL, 20, 0, 1, 0, 62, 1, 1, N'2026-11-09T10:00:00+00:00', N'/assets/products/pocket-digital-radio.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'27c76a29-58e7-553d-8604-571348234a01')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'27c76a29-58e7-553d-8604-571348234a01', N'2e6f8e8c-b03b-5a3f-b102-d404c3ab8ddd', N'/assets/products/pocket-digital-radio.webp', N'Cream PURE One Classic digital radio — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'4f68a7b1-ff87-597e-8805-c9f772de624b')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'4f68a7b1-ff87-597e-8805-c9f772de624b', N'2e6f8e8c-b03b-5a3f-b102-d404c3ab8ddd', N'/assets/products/pocket-digital-radio-detail.webp', N'Cream PURE One Classic digital radio — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'baf0eff7-57f9-5817-8be6-622c50a4e485')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'baf0eff7-57f9-5817-8be6-622c50a4e485', N'a1d74eba-dd66-5733-8331-937056b0cac8', N'NV-0007', N'studio-mechanical-keyboard', N'Studio Mechanical Keyboard', N'Studio Mechanical Keyboard brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Compact layout | Tactile switches | USB-C connection', 89, 109, 21, 0, 1, 1, 923, 1, 1, N'2026-11-08T10:00:00+00:00', N'/assets/products/studio-mechanical-keyboard.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'de17f80c-b9f6-5d1e-abbc-05c7a6a47ca0')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'de17f80c-b9f6-5d1e-abbc-05c7a6a47ca0', N'baf0eff7-57f9-5817-8be6-622c50a4e485', N'/assets/products/studio-mechanical-keyboard.webp', N'White mechanical keyboard on a wooden desk — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'3a7a9f38-235c-5d14-8180-4403f6e1f19e')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'3a7a9f38-235c-5d14-8180-4403f6e1f19e', N'baf0eff7-57f9-5817-8be6-622c50a4e485', N'/assets/products/studio-mechanical-keyboard-detail.webp', N'White mechanical keyboard on a wooden desk — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'b19e1e48-ea17-5efb-bf13-2bfed0c4e5ae')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'b19e1e48-ea17-5efb-bf13-2bfed0c4e5ae', N'a1d74eba-dd66-5733-8331-937056b0cac8', N'NV-0008', N'glide-wireless-mouse', N'Glide Wireless Mouse', N'Glide Wireless Mouse brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Ergonomic profile | Adjustable sensitivity | Wireless connection', 39, NULL, 22, 0, 1, 0, 66, 1, 1, N'2026-11-07T10:00:00+00:00', N'/assets/products/glide-wireless-mouse.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'944f3a95-fb40-5a14-826a-16eb3fd6e3c2')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'944f3a95-fb40-5a14-826a-16eb3fd6e3c2', N'b19e1e48-ea17-5efb-bf13-2bfed0c4e5ae', N'/assets/products/glide-wireless-mouse.webp', N'Black wireless mouse on a white surface — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'4c584d33-f930-572d-bf3f-0ef879cee53b')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'4c584d33-f930-572d-bf3f-0ef879cee53b', N'b19e1e48-ea17-5efb-bf13-2bfed0c4e5ae', N'/assets/products/glide-wireless-mouse-detail.webp', N'Black wireless mouse on a white surface — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'fa7f6975-012a-5cee-bfbb-b80c0e906fcb')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'fa7f6975-012a-5cee-bfbb-b80c0e906fcb', N'a1d74eba-dd66-5733-8331-937056b0cac8', N'NV-0009', N'orbit-laptop-stand', N'Orbit Laptop Stand', N'Orbit Laptop Stand brings considered design to the things you use most. A sand-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Aluminium body | Adjustable height | Fold-flat design', 69, NULL, 23, 0, 1, 0, 68, 1, 1, N'2026-11-06T10:00:00+00:00', N'/assets/products/orbit-laptop-stand.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'669d4cf8-84c9-56ee-b104-cd5fd1c4bdee')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'669d4cf8-84c9-56ee-b104-cd5fd1c4bdee', N'fa7f6975-012a-5cee-bfbb-b80c0e906fcb', N'/assets/products/orbit-laptop-stand.webp', N'Foldable black aluminium laptop stand — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'a29a6694-99e3-5620-832e-810b41d18dce')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'a29a6694-99e3-5620-832e-810b41d18dce', N'fa7f6975-012a-5cee-bfbb-b80c0e906fcb', N'/assets/products/orbit-laptop-stand-detail.webp', N'Foldable black aluminium laptop stand — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'368616d2-b317-5da4-b26b-8e9d3d4add58')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'368616d2-b317-5da4-b26b-8e9d3d4add58', N'a1d74eba-dd66-5733-8331-937056b0cac8', N'NV-0010', N'everyday-desk-mat', N'Everyday Desk Mat', N'Everyday Desk Mat brings considered design to the things you use most. A clay-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Non-slip base | 80 × 40 cm | Wipe-clean surface', 29, NULL, 24, 0, 1, 0, 70, 1, 1, N'2026-11-05T10:00:00+00:00', N'/assets/products/everyday-desk-mat.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'c5454423-8cf5-5619-87d9-3fd283394f95')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'c5454423-8cf5-5619-87d9-3fd283394f95', N'368616d2-b317-5da4-b26b-8e9d3d4add58', N'/assets/products/everyday-desk-mat.webp', N'Grey desk mat beneath a keyboard and trackpad — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'adf99cab-14a9-58b5-933c-340aa3157eea')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'adf99cab-14a9-58b5-933c-340aa3157eea', N'368616d2-b317-5da4-b26b-8e9d3d4add58', N'/assets/products/everyday-desk-mat-detail.webp', N'Grey desk mat beneath a keyboard and trackpad — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'206ea6ef-587a-58e4-8e63-3b4f0a819396')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'206ea6ef-587a-58e4-8e63-3b4f0a819396', N'a1d74eba-dd66-5733-8331-937056b0cac8', N'NV-0011', N'loop-wireless-charger', N'Loop Wireless Charger', N'Loop Wireless Charger brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'15 W charging | USB-C input | Status indicator', 35, NULL, 25, 0, 1, 0, 72, 1, 1, N'2026-11-04T10:00:00+00:00', N'/assets/products/loop-wireless-charger.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'ce6fe898-7ff5-5603-815c-b3851331fa0b')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'ce6fe898-7ff5-5603-815c-b3851331fa0b', N'206ea6ef-587a-58e4-8e63-3b4f0a819396', N'/assets/products/loop-wireless-charger.webp', N'Round cork wireless charging pad on a desk — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'8016d11b-496f-501d-baa2-6980a99433e8')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'8016d11b-496f-501d-baa2-6980a99433e8', N'206ea6ef-587a-58e4-8e63-3b4f0a819396', N'/assets/products/loop-wireless-charger-detail.webp', N'Round cork wireless charging pad on a desk — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'492ff1d5-1c30-5c47-8e0c-1923f22e2317')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'492ff1d5-1c30-5c47-8e0c-1923f22e2317', N'a1d74eba-dd66-5733-8331-937056b0cac8', N'NV-0012', N'tidy-cable-set', N'Tidy Cable Set', N'Tidy Cable Set brings considered design to the things you use most. A ink-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Three cable lengths | USB-C connectors | Reusable cable ties', 19, NULL, 0, 0, 1, 0, 74, 1, 1, N'2026-11-15T10:00:00+00:00', N'/assets/products/tidy-cable-set.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'b2a9f896-2bfd-5eac-b1b7-f065677b4707')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'b2a9f896-2bfd-5eac-b1b7-f065677b4707', N'492ff1d5-1c30-5c47-8e0c-1923f22e2317', N'/assets/products/tidy-cable-set.webp', N'Coiled black USB cable with metal connectors — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'6f9b2c4c-d928-552f-82f5-c4b127d1f473')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'6f9b2c4c-d928-552f-82f5-c4b127d1f473', N'492ff1d5-1c30-5c47-8e0c-1923f22e2317', N'/assets/products/tidy-cable-set-detail.webp', N'Coiled black USB cable with metal connectors — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'437b9db9-6760-5302-b230-2639e9c67e05')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'437b9db9-6760-5302-b230-2639e9c67e05', N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'NV-0013', N'dome-table-lamp', N'Dome Table Lamp', N'Dome Table Lamp brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Warm white light | Dimmable | Powder-coated finish', 95, 115, 27, 0, 1, 1, 857, 1, 1, N'2026-11-14T10:00:00+00:00', N'/assets/products/dome-table-lamp.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'1f6ed43d-45f9-5097-8f75-f2b43dec154c')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'1f6ed43d-45f9-5097-8f75-f2b43dec154c', N'437b9db9-6760-5302-b230-2639e9c67e05', N'/assets/products/dome-table-lamp.webp', N'Glowing dome table lamp on a dark table — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'96cf1d1a-4185-57f5-b3fe-006e063cbbcf')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'96cf1d1a-4185-57f5-b3fe-006e063cbbcf', N'437b9db9-6760-5302-b230-2639e9c67e05', N'/assets/products/dome-table-lamp-detail.webp', N'Glowing dome table lamp on a dark table — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'2342aae8-2c19-51ae-b67e-cf1cf1166a3b')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'2342aae8-2c19-51ae-b67e-cf1cf1166a3b', N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'NV-0014', N'arc-reading-light', N'Arc Reading Light', N'Arc Reading Light brings considered design to the things you use most. A ink-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Adjustable neck | Warm LED | Touch dimmer', 75, NULL, 28, 0, 1, 0, 78, 1, 1, N'2026-11-13T10:00:00+00:00', N'/assets/products/arc-reading-light.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'db150d4d-6079-5a21-8080-074695509568')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'db150d4d-6079-5a21-8080-074695509568', N'2342aae8-2c19-51ae-b67e-cf1cf1166a3b', N'/assets/products/arc-reading-light.webp', N'Black adjustable arm reading lamp — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'53bc32b6-b8ff-5f47-b7e6-1389cb9a1cc9')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'53bc32b6-b8ff-5f47-b7e6-1389cb9a1cc9', N'2342aae8-2c19-51ae-b67e-cf1cf1166a3b', N'/assets/products/arc-reading-light-detail.webp', N'Black adjustable arm reading lamp — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'79255dc8-b34c-563b-9899-e96a03fdca7f')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'79255dc8-b34c-563b-9899-e96a03fdca7f', N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'NV-0015', N'line-monitor-light', N'Line Monitor Light', N'Line Monitor Light brings considered design to the things you use most. A sand-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Screen-top mount | Adjustable warmth | USB-C power', 65, NULL, 29, 0, 1, 0, 80, 1, 1, N'2026-11-12T10:00:00+00:00', N'/assets/products/line-monitor-light.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'07ecb275-455f-51c4-8df9-3c681bb154fb')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'07ecb275-455f-51c4-8df9-3c681bb154fb', N'79255dc8-b34c-563b-9899-e96a03fdca7f', N'/assets/products/line-monitor-light.webp', N'Monitor-mounted light bar above a screen — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'057e3459-78ae-5405-bb4d-511d7ceb3137')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'057e3459-78ae-5405-bb4d-511d7ceb3137', N'79255dc8-b34c-563b-9899-e96a03fdca7f', N'/assets/products/line-monitor-light-detail.webp', N'Monitor-mounted light bar above a screen — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'75f6c37e-c04d-556a-91bf-9f9be746c9dc')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'75f6c37e-c04d-556a-91bf-9f9be746c9dc', N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'NV-0016', N'roam-portable-lantern', N'Roam Portable Lantern', N'Roam Portable Lantern brings considered design to the things you use most. A clay-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Rechargeable | Three light levels | Carry handle', 59, NULL, 30, 0, 1, 0, 82, 1, 1, N'2026-11-11T10:00:00+00:00', N'/assets/products/roam-portable-lantern.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'532599ff-2eb1-5e5c-97d8-673b77fbc313')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'532599ff-2eb1-5e5c-97d8-673b77fbc313', N'75f6c37e-c04d-556a-91bf-9f9be746c9dc', N'/assets/products/roam-portable-lantern.webp', N'BLF LT1 rechargeable lantern with a handle — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'6eb7faeb-41b0-514f-b40c-8934d75d99cf')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'6eb7faeb-41b0-514f-b40c-8934d75d99cf', N'75f6c37e-c04d-556a-91bf-9f9be746c9dc', N'/assets/products/roam-portable-lantern-detail.webp', N'BLF LT1 rechargeable lantern with a handle — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'3b4d1019-a3c0-567e-988c-d72f8696110f')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'3b4d1019-a3c0-567e-988c-d72f8696110f', N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'NV-0017', N'moon-bedside-light', N'Moon Bedside Light', N'Moon Bedside Light brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Soft ambient light | Touch on/off | Low-power LED', 39, 59, 14, 0, 1, 1, 813, 1, 1, N'2026-11-10T10:00:00+00:00', N'/assets/products/moon-bedside-light.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'114acfe2-b6e1-5a81-b053-b8ac7c87dd86')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'114acfe2-b6e1-5a81-b053-b8ac7c87dd86', N'3b4d1019-a3c0-567e-988c-d72f8696110f', N'/assets/products/moon-bedside-light.webp', N'Glowing moon-shaped bedside lamp on a wooden stand — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'a0b3f936-4b53-5268-8f26-5434a1fd6893')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'a0b3f936-4b53-5268-8f26-5434a1fd6893', N'3b4d1019-a3c0-567e-988c-d72f8696110f', N'/assets/products/moon-bedside-light-detail.webp', N'Glowing moon-shaped bedside lamp on a wooden stand — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'305f1fc8-7ebf-59d1-9edd-19f9991c48f6')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'305f1fc8-7ebf-59d1-9edd-19f9991c48f6', N'bf5777a0-fad8-5039-90bf-f3aeef29867d', N'NV-0018', N'column-floor-lamp', N'Column Floor Lamp', N'Column Floor Lamp brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Slim profile | Warm LED | Foot switch', 179, NULL, 15, 0, 1, 0, 86, 1, 1, N'2026-11-09T10:00:00+00:00', N'/assets/products/column-floor-lamp.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'6abb7d9f-bf4b-52bd-b117-681c2453d25c')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'6abb7d9f-bf4b-52bd-b117-681c2453d25c', N'305f1fc8-7ebf-59d1-9edd-19f9991c48f6', N'/assets/products/column-floor-lamp.webp', N'Tall slender floor lamp with a cream shade — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'400e1198-04f2-57ce-bd8b-41e478d284e1')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'400e1198-04f2-57ce-bd8b-41e478d284e1', N'305f1fc8-7ebf-59d1-9edd-19f9991c48f6', N'/assets/products/column-floor-lamp-detail.webp', N'Tall slender floor lamp with a cream shade — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'b01d9b62-dd49-591d-8be7-7f0abfff6730')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'b01d9b62-dd49-591d-8be7-7f0abfff6730', N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'NV-0019', N'transit-everyday-backpack', N'Transit Everyday Backpack', N'Transit Everyday Backpack brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'18 L capacity | Padded laptop sleeve | Water-resistant fabric', 89, NULL, 16, 0, 1, 0, 88, 1, 1, N'2026-11-08T10:00:00+00:00', N'/assets/products/transit-everyday-backpack.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'3b674807-e807-5061-85d5-d6b4788338fc')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'3b674807-e807-5061-85d5-d6b4788338fc', N'b01d9b62-dd49-591d-8be7-7f0abfff6730', N'/assets/products/transit-everyday-backpack.webp', N'Grey fabric backpack against a red wall — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'768ef382-29a9-5457-a2c1-1602eee26fcd')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'768ef382-29a9-5457-a2c1-1602eee26fcd', N'b01d9b62-dd49-591d-8be7-7f0abfff6730', N'/assets/products/transit-everyday-backpack-detail.webp', N'Grey fabric backpack against a red wall — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'b29dd3db-9eca-56f8-bd5b-193d561db685')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'b29dd3db-9eca-56f8-bd5b-193d561db685', N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'NV-0020', N'weekender-canvas-tote', N'Weekender Canvas Tote', N'Weekender Canvas Tote brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Heavyweight canvas | Inner pocket | Reinforced handles', 49, NULL, 2, 0, 1, 0, 90, 1, 1, N'2026-11-07T10:00:00+00:00', N'/assets/products/weekender-canvas-tote.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'f81c065a-0d57-5abc-ad65-e51a1cc23702')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'f81c065a-0d57-5abc-ad65-e51a1cc23702', N'b29dd3db-9eca-56f8-bd5b-193d561db685', N'/assets/products/weekender-canvas-tote.webp', N'White printed canvas tote bag — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'33710886-75fa-588d-8447-78cfa5c7239f')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'33710886-75fa-588d-8447-78cfa5c7239f', N'b29dd3db-9eca-56f8-bd5b-193d561db685', N'/assets/products/weekender-canvas-tote-detail.webp', N'White printed canvas tote bag — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'1ec15dcd-2653-5373-bad6-9df04ce4205f')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'1ec15dcd-2653-5373-bad6-9df04ce4205f', N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'NV-0021', N'pocket-tech-organizer', N'Pocket Tech Organizer', N'Pocket Tech Organizer brings considered design to the things you use most. A clay-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Elastic loops | Cable pockets | Zip closure', 29, NULL, 18, 0, 1, 0, 92, 1, 1, N'2026-11-06T10:00:00+00:00', N'/assets/products/pocket-tech-organizer.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'beda62ce-cb76-5da6-b995-cf8adc5ec286')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'beda62ce-cb76-5da6-b995-cf8adc5ec286', N'1ec15dcd-2653-5373-bad6-9df04ce4205f', N'/assets/products/pocket-tech-organizer.webp', N'Brown zippered organizer pouch on a notebook — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'5be03227-d795-549e-a4db-3ee56a52700f')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'5be03227-d795-549e-a4db-3ee56a52700f', N'1ec15dcd-2653-5373-bad6-9df04ce4205f', N'/assets/products/pocket-tech-organizer-detail.webp', N'Brown zippered organizer pouch on a notebook — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'1a07edb7-37ec-5ede-998b-f30f77fc9bf4')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'1a07edb7-37ec-5ede-998b-f30f77fc9bf4', N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'NV-0022', N'metro-crossbody-bag', N'Metro Crossbody Bag', N'Metro Crossbody Bag brings considered design to the things you use most. A ink-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Adjustable strap | Compact profile | Water-resistant finish', 39, NULL, 19, 0, 1, 0, 94, 1, 1, N'2026-11-05T10:00:00+00:00', N'/assets/products/metro-crossbody-bag.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'56bf98e6-1f0e-597f-9ed4-6f97e617ba01')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'56bf98e6-1f0e-597f-9ed4-6f97e617ba01', N'1a07edb7-37ec-5ede-998b-f30f77fc9bf4', N'/assets/products/metro-crossbody-bag.webp', N'Black crossbody bag with a shoulder strap — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'3bb38b40-1379-5937-ab46-b10ae3e8ad2a')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'3bb38b40-1379-5937-ab46-b10ae3e8ad2a', N'1a07edb7-37ec-5ede-998b-f30f77fc9bf4', N'/assets/products/metro-crossbody-bag-detail.webp', N'Black crossbody bag with a shoulder strap — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'6eadefca-1d6a-582d-9085-1e1b5f77530d')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'6eadefca-1d6a-582d-9085-1e1b5f77530d', N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'NV-0023', N'travel-document-wallet', N'Travel Document Wallet', N'Travel Document Wallet brings considered design to the things you use most. A sand-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Passport pocket | Card slots | Soft lining', 25, NULL, 20, 0, 1, 0, 96, 1, 1, N'2026-11-04T10:00:00+00:00', N'/assets/products/travel-document-wallet.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'1e6343b7-2720-590b-9d34-d52c8dc23f3a')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'1e6343b7-2720-590b-9d34-d52c8dc23f3a', N'6eadefca-1d6a-582d-9085-1e1b5f77530d', N'/assets/products/travel-document-wallet.webp', N'Patterned passport cover held outdoors — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'8871239f-6236-5464-b3df-3ec42f047a85')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'8871239f-6236-5464-b3df-3ec42f047a85', N'6eadefca-1d6a-582d-9085-1e1b5f77530d', N'/assets/products/travel-document-wallet-detail.webp', N'Patterned passport cover held outdoors — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'6a8ec34c-1d41-581e-80e4-e2a1ac0170a6')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'6a8ec34c-1d41-581e-80e4-e2a1ac0170a6', N'20b0407f-4f9c-50a7-be7d-7511ab9d3bb0', N'NV-0024', N'contour-laptop-sleeve', N'Contour Laptop Sleeve', N'Contour Laptop Sleeve brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'13–14 inch fit | Padded shell | Zip closure', 35, NULL, 21, 0, 1, 0, 98, 1, 1, N'2026-11-15T10:00:00+00:00', N'/assets/products/contour-laptop-sleeve.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'b69f522f-5748-5417-83e4-c711f6e1fe78')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'b69f522f-5748-5417-83e4-c711f6e1fe78', N'6a8ec34c-1d41-581e-80e4-e2a1ac0170a6', N'/assets/products/contour-laptop-sleeve.webp', N'Brown laptop sleeve held at a person''s side — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'06e34d3f-e9e6-53ab-98f1-c4f33b7a3e8c')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'06e34d3f-e9e6-53ab-98f1-c4f33b7a3e8c', N'6a8ec34c-1d41-581e-80e4-e2a1ac0170a6', N'/assets/products/contour-laptop-sleeve-detail.webp', N'Brown laptop sleeve held at a person''s side — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'43a039c2-3fb3-5253-babd-92f5728bc0ae')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'43a039c2-3fb3-5253-babd-92f5728bc0ae', N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'NV-0025', N'everyday-ceramic-mug', N'Everyday Ceramic Mug', N'Everyday Ceramic Mug brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'350 ml | Glazed ceramic | Dishwasher safe', 19, NULL, 22, 0, 1, 0, 100, 1, 1, N'2026-11-14T10:00:00+00:00', N'/assets/products/everyday-ceramic-mug.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'811aa2df-04f1-5c70-8426-f124691052b1')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'811aa2df-04f1-5c70-8426-f124691052b1', N'43a039c2-3fb3-5253-babd-92f5728bc0ae', N'/assets/products/everyday-ceramic-mug.webp', N'White ceramic mug on a white plinth — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'a868a2fe-6b4d-599e-9bcf-b247ec8338aa')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'a868a2fe-6b4d-599e-9bcf-b247ec8338aa', N'43a039c2-3fb3-5253-babd-92f5728bc0ae', N'/assets/products/everyday-ceramic-mug-detail.webp', N'White ceramic mug on a white plinth — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'abc6bbaa-fb0f-5ec7-8c0b-4408938be12e')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'abc6bbaa-fb0f-5ec7-8c0b-4408938be12e', N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'NV-0026', N'slow-morning-kettle', N'Slow Morning Kettle', N'Slow Morning Kettle brings considered design to the things you use most. A ink-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Gooseneck spout | 800 ml | Stainless steel body', 69, NULL, 23, 0, 1, 0, 102, 1, 1, N'2026-11-13T10:00:00+00:00', N'/assets/products/slow-morning-kettle.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'4feda374-5d36-5287-82ec-9c44ae73c45e')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'4feda374-5d36-5287-82ec-9c44ae73c45e', N'abc6bbaa-fb0f-5ec7-8c0b-4408938be12e', N'/assets/products/slow-morning-kettle.webp', N'White gooseneck kettle with a wooden handle — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'dcfcd2ba-757f-559c-a46b-a7551321c705')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'dcfcd2ba-757f-559c-a46b-a7551321c705', N'abc6bbaa-fb0f-5ec7-8c0b-4408938be12e', N'/assets/products/slow-morning-kettle-detail.webp', N'White gooseneck kettle with a wooden handle — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'69b6a1ca-be7c-54a5-85fc-6de767fe6612')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'69b6a1ca-be7c-54a5-85fc-6de767fe6612', N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'NV-0027', N'still-aroma-diffuser', N'Still Aroma Diffuser', N'Still Aroma Diffuser brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Ultrasonic mist | Automatic shut-off | 150 ml reservoir', 45, NULL, 24, 0, 1, 0, 104, 1, 1, N'2026-11-12T10:00:00+00:00', N'/assets/products/still-aroma-diffuser.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'fa924f83-20af-58cd-a2dc-7e46a9ddf679')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'fa924f83-20af-58cd-a2dc-7e46a9ddf679', N'69b6a1ca-be7c-54a5-85fc-6de767fe6612', N'/assets/products/still-aroma-diffuser.webp', N'White ultrasonic aroma diffuser on a shelf — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'e3aa1ff7-ff62-5f70-85fd-569dd579248d')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'e3aa1ff7-ff62-5f70-85fd-569dd579248d', N'69b6a1ca-be7c-54a5-85fc-6de767fe6612', N'/assets/products/still-aroma-diffuser-detail.webp', N'White ultrasonic aroma diffuser on a shelf — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'079d9b60-29d9-51e8-b126-ca6851fd01ee')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'079d9b60-29d9-51e8-b126-ca6851fd01ee', N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'NV-0028', N'sunday-soft-throw', N'Sunday Soft Throw', N'Sunday Soft Throw brings considered design to the things you use most. A clay-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'130 × 170 cm | Soft woven texture | Machine washable', 55, NULL, 25, 0, 1, 0, 106, 1, 1, N'2026-11-11T10:00:00+00:00', N'/assets/products/sunday-soft-throw.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'0cd7394a-274e-5970-bba1-804594692036')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'0cd7394a-274e-5970-bba1-804594692036', N'079d9b60-29d9-51e8-b126-ca6851fd01ee', N'/assets/products/sunday-soft-throw.webp', N'Cream fringed throw draped over a grey armchair — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'10c496b9-aec9-52c7-9d43-5e5199c436b2')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'10c496b9-aec9-52c7-9d43-5e5199c436b2', N'079d9b60-29d9-51e8-b126-ca6851fd01ee', N'/assets/products/sunday-soft-throw-detail.webp', N'Cream fringed throw draped over a grey armchair — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'747e4841-b46f-5b3a-acd0-45d47b64ffd2')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'747e4841-b46f-5b3a-acd0-45d47b64ffd2', N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'NV-0029', N'stone-catchall-tray', N'Stone Catchall Tray', N'Stone Catchall Tray brings considered design to the things you use most. A sand-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Cast mineral finish | Felt base | 24 cm wide', 25, NULL, 0, 0, 1, 0, 108, 1, 1, N'2026-11-10T10:00:00+00:00', N'/assets/products/stone-catchall-tray.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'2dc606d2-0db2-5a5c-824a-869248183632')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'2dc606d2-0db2-5a5c-824a-869248183632', N'747e4841-b46f-5b3a-acd0-45d47b64ffd2', N'/assets/products/stone-catchall-tray.webp', N'Pink stone catchall tray with decorative containers — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'ce69a19f-d26c-5874-8e20-01bb492f22d9')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'ce69a19f-d26c-5874-8e20-01bb492f22d9', N'747e4841-b46f-5b3a-acd0-45d47b64ffd2', N'/assets/products/stone-catchall-tray-detail.webp', N'Pink stone catchall tray with decorative containers — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'11388a7c-2a6f-535a-8ba1-4a479b34f208')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'11388a7c-2a6f-535a-8ba1-4a479b34f208', N'2a5c2f5c-05c9-52a6-9034-fe177a43a42f', N'NV-0030', N'stem-ceramic-vase', N'Stem Ceramic Vase', N'Stem Ceramic Vase brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Hand-finished texture | Watertight | 22 cm height', 35, NULL, 27, 0, 1, 0, 110, 1, 1, N'2026-11-09T10:00:00+00:00', N'/assets/products/stem-ceramic-vase.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'7fe43e85-1af4-5a7d-81a8-d5bcd2bc0728')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'7fe43e85-1af4-5a7d-81a8-d5bcd2bc0728', N'11388a7c-2a6f-535a-8ba1-4a479b34f208', N'/assets/products/stem-ceramic-vase.webp', N'White ceramic vase with eucalyptus stems — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'4579c1b4-af2a-5757-b5e3-c89cc0ea648c')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'4579c1b4-af2a-5757-b5e3-c89cc0ea648c', N'11388a7c-2a6f-535a-8ba1-4a479b34f208', N'/assets/products/stem-ceramic-vase-detail.webp', N'White ceramic vase with eucalyptus stems — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'4070eda3-0fe4-5a0f-9c1b-00c690e3052b')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'4070eda3-0fe4-5a0f-9c1b-00c690e3052b', N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'NV-0031', N'loop-insulated-bottle', N'Loop Insulated Bottle', N'Loop Insulated Bottle brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'500 ml | Double-wall insulation | Leak-resistant lid', 29, NULL, 28, 0, 1, 0, 112, 1, 1, N'2026-11-08T10:00:00+00:00', N'/assets/products/loop-insulated-bottle.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'c5673302-c1b0-534d-aab9-5fc3058fa6fa')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'c5673302-c1b0-534d-aab9-5fc3058fa6fa', N'4070eda3-0fe4-5a0f-9c1b-00c690e3052b', N'/assets/products/loop-insulated-bottle.webp', N'White reusable metal bottle — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'9b1d7d42-d16d-52a1-a0e4-ae50a2df0dbe')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'9b1d7d42-d16d-52a1-a0e4-ae50a2df0dbe', N'4070eda3-0fe4-5a0f-9c1b-00c690e3052b', N'/assets/products/loop-insulated-bottle-detail.webp', N'White reusable metal bottle — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'8e3c8673-4ac9-54ea-b605-e4c872022a79')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'8e3c8673-4ac9-54ea-b605-e4c872022a79', N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'NV-0032', N'daybook-hardcover-notebook', N'Daybook Hardcover Notebook', N'Daybook Hardcover Notebook brings considered design to the things you use most. A clay-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'160 ruled pages | Lay-flat binding | Ribbon marker', 15, NULL, 29, 0, 1, 0, 114, 1, 1, N'2026-11-07T10:00:00+00:00', N'/assets/products/daybook-hardcover-notebook.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'ae810cd0-94e9-5ec6-b1c6-c5e47995fa48')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'ae810cd0-94e9-5ec6-b1c6-c5e47995fa48', N'8e3c8673-4ac9-54ea-b605-e4c872022a79', N'/assets/products/daybook-hardcover-notebook.webp', N'Closed cream notebook with a pen on yellow — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'503b32d2-bfdf-5d84-bfc4-4328fec452b4')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'503b32d2-bfdf-5d84-bfc4-4328fec452b4', N'8e3c8673-4ac9-54ea-b605-e4c872022a79', N'/assets/products/daybook-hardcover-notebook-detail.webp', N'Closed cream notebook with a pen on yellow — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'9f47a013-0a52-51ee-937b-1c56bfc3dbbb')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'9f47a013-0a52-51ee-937b-1c56bfc3dbbb', N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'NV-0033', N'cloud-compact-umbrella', N'Cloud Compact Umbrella', N'Cloud Compact Umbrella brings considered design to the things you use most. A ink-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Automatic opening | Compact case | Reinforced canopy', 35, NULL, 30, 0, 1, 0, 116, 1, 1, N'2026-11-06T10:00:00+00:00', N'/assets/products/cloud-compact-umbrella.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'b5a05c1c-f11c-55e7-ad0e-acfaeaeff50f')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'b5a05c1c-f11c-55e7-ad0e-acfaeaeff50f', N'9f47a013-0a52-51ee-937b-1c56bfc3dbbb', N'/assets/products/cloud-compact-umbrella.webp', N'Folded patterned compact umbrella with its sleeve — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'2b515f66-610a-53cb-b870-84814f8ca239')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'2b515f66-610a-53cb-b870-84814f8ca239', N'9f47a013-0a52-51ee-937b-1c56bfc3dbbb', N'/assets/products/cloud-compact-umbrella-detail.webp', N'Folded patterned compact umbrella with its sleeve — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'89dd99ec-2548-5885-abe4-81d4074f1b7c')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'89dd99ec-2548-5885-abe4-81d4074f1b7c', N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'NV-0034', N'minute-everyday-watch', N'Minute Everyday Watch', N'Minute Everyday Watch brings considered design to the things you use most. A sand-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by NOVA for this academic demonstration catalogue.', N'NOVA', N'Quartz movement | Silicone strap | Minimal dial', 79, NULL, 14, 0, 1, 0, 118, 1, 1, N'2026-11-05T10:00:00+00:00', N'/assets/products/minute-everyday-watch.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'2cc8d4af-e902-527e-b8ed-c0344df64b94')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'2cc8d4af-e902-527e-b8ed-c0344df64b94', N'89dd99ec-2548-5885-abe4-81d4074f1b7c', N'/assets/products/minute-everyday-watch.webp', N'Analogue wristwatch with a light strap — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'6649ee09-eded-5f07-b35d-edafadf0e827')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'6649ee09-eded-5f07-b35d-edafadf0e827', N'89dd99ec-2548-5885-abe4-81d4074f1b7c', N'/assets/products/minute-everyday-watch-detail.webp', N'Analogue wristwatch with a light strap — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'2afbeb9c-8eb1-5b92-b199-77c7bfa1c303')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'2afbeb9c-8eb1-5b92-b199-77c7bfa1c303', N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'NV-0035', N'frame-everyday-sunglasses', N'Frame Everyday Sunglasses', N'Frame Everyday Sunglasses brings considered design to the things you use most. A cream-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Form for this academic demonstration catalogue.', N'Form', N'Lightweight frame | Protective case | Everyday fit', 39, NULL, 15, 0, 1, 0, 120, 1, 1, N'2026-11-04T10:00:00+00:00', N'/assets/products/frame-everyday-sunglasses.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'19e19320-341a-5ff6-804c-ecd7e7c7876f')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'19e19320-341a-5ff6-804c-ecd7e7c7876f', N'2afbeb9c-8eb1-5b92-b199-77c7bfa1c303', N'/assets/products/frame-everyday-sunglasses.webp', N'Amber rectangular sunglasses on a white tray — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'874585ba-73bc-54f4-b87b-87aa5831894c')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'874585ba-73bc-54f4-b87b-87aa5831894c', N'2afbeb9c-8eb1-5b92-b199-77c7bfa1c303', N'/assets/products/frame-everyday-sunglasses-detail.webp', N'Amber rectangular sunglasses on a white tray — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Products] WHERE [Id]=N'19057ef8-69b1-5b57-8a9a-21835db61806')
    INSERT INTO [Products] ([Id], [CategoryId], [Sku], [Slug], [Name], [Description], [Brand], [Specifications], [Price], [CompareAtPrice], [StockQuantity], [ReservedQuantity], [IsActive], [IsFeatured], [Popularity], [CatalogVersion], [StockVersion], [CreatedAtUtc], [ImageUrl])
    VALUES (N'19057ef8-69b1-5b57-8a9a-21835db61806', N'3d6ec1ae-3de5-5d95-ad37-4a70aa6ebd57', N'NV-0036', N'flow-aluminium-pen', N'Flow Aluminium Pen', N'Flow Aluminium Pen brings considered design to the things you use most. A sage-toned finish, thoughtful proportions and practical details make it an easy part of your daily routine. Designed by Orbit for this academic demonstration catalogue.', N'Orbit', N'Refillable | Twist mechanism | Brushed finish', 12, NULL, 16, 0, 1, 0, 122, 1, 1, N'2026-11-15T10:00:00+00:00', N'/assets/products/flow-aluminium-pen.webp');
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'1c25cd5e-21f9-56ed-b0ca-c98df8ef68fa')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'1c25cd5e-21f9-56ed-b0ca-c98df8ef68fa', N'19057ef8-69b1-5b57-8a9a-21835db61806', N'/assets/products/flow-aluminium-pen.webp', N'Silver Parker Jotter ballpoint pen — representative photograph', 0);
IF NOT EXISTS (SELECT 1 FROM [ProductImages] WHERE [Id]=N'27965cb5-bff8-5fc2-b61d-e75b16e4e2f6')
    INSERT INTO [ProductImages] ([Id], [ProductId], [Url], [AltText], [SortOrder])
    VALUES (N'27965cb5-bff8-5fc2-b61d-e75b16e4e2f6', N'19057ef8-69b1-5b57-8a9a-21835db61806', N'/assets/products/flow-aluminium-pen-detail.webp', N'Silver Parker Jotter ballpoint pen — detail crop of the same photograph', 1);
IF NOT EXISTS (SELECT 1 FROM [Orders] WHERE [Id]=N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e')
    INSERT INTO [Orders] ([Id], [CheckoutKey], [Number], [UserId], [Status], [ShippingMethod], [Subtotal], [Shipping], [Tax], [Total], [Currency], [Recipient], [Phone], [AddressLine1], [AddressLine2], [City], [Region], [PostalCode], [Country], [Note], [RejectionReason], [TrackingNumber], [CancellationRequested], [WarehouseSequence], [CreatedAtUtc], [UpdatedAtUtc])
    VALUES (N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', N'521c9dfb-9994-5e92-b18f-ef013adb2913', N'NV-DEMO-0001', N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8', 6, 0, 114, 0, 5.70, 119.70, N'USD', N'Demo Customer', N'+96100000000', N'Demo delivery address', NULL, N'Beirut', N'Beirut', N'', N'Lebanon', NULL, NULL, N'NOVA-DEMO-000001', 0, 4, N'2026-10-29T11:30:00+00:00', N'2026-10-29T11:30:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [OrderItems] WHERE [Id]=N'd8093c26-be5d-5dfa-b43a-9632eb7290d5')
    INSERT INTO [OrderItems] ([Id], [OrderId], [ProductId], [Sku], [ProductName], [ImageUrl], [Quantity], [UnitPrice])
    VALUES (N'd8093c26-be5d-5dfa-b43a-9632eb7290d5', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', N'baf0eff7-57f9-5817-8be6-622c50a4e485', N'NV-0007', N'Studio Mechanical Keyboard', N'/assets/products/studio-mechanical-keyboard.webp', 1, 89);
IF NOT EXISTS (SELECT 1 FROM [StockReservations] WHERE [Id]=N'2e81ece0-1b93-55dc-8733-eae7f9202311')
    INSERT INTO [StockReservations] ([Id], [OrderId], [ProductId], [Quantity], [IsActive], [CreatedAtUtc])
    VALUES (N'2e81ece0-1b93-55dc-8733-eae7f9202311', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', N'baf0eff7-57f9-5817-8be6-622c50a4e485', 1, 0, N'2026-10-29T11:30:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [OrderItems] WHERE [Id]=N'3231cb0e-8fb3-5d88-8ede-87972e0d47e3')
    INSERT INTO [OrderItems] ([Id], [OrderId], [ProductId], [Sku], [ProductName], [ImageUrl], [Quantity], [UnitPrice])
    VALUES (N'3231cb0e-8fb3-5d88-8ede-87972e0d47e3', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', N'6eadefca-1d6a-582d-9085-1e1b5f77530d', N'NV-0023', N'Travel Document Wallet', N'/assets/products/travel-document-wallet.webp', 1, 25);
IF NOT EXISTS (SELECT 1 FROM [StockReservations] WHERE [Id]=N'66f69f33-eaae-56b6-8695-dc976b646eca')
    INSERT INTO [StockReservations] ([Id], [OrderId], [ProductId], [Quantity], [IsActive], [CreatedAtUtc])
    VALUES (N'66f69f33-eaae-56b6-8695-dc976b646eca', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', N'6eadefca-1d6a-582d-9085-1e1b5f77530d', 1, 0, N'2026-10-29T11:30:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [Payments] WHERE [Id]=N'dd3d3d2f-2a2e-53f5-8ace-d661a5a76aa1')
    INSERT INTO [Payments] ([Id], [OrderId], [IdempotencyKey], [Amount], [Status], [TransactionId], [Last4], [Brand], [FailureReason], [RefundTransactionId], [CreatedAtUtc], [RefundedAtUtc])
    VALUES (N'dd3d3d2f-2a2e-53f5-8ace-d661a5a76aa1', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', N'521c9dfb-9994-5e92-b18f-ef013adb2913', 119.70, 1, N'mock_521c9dfb99945e92b18fef013adb2913', N'4242', N'Visa (test)', NULL, NULL, N'2026-10-29T11:30:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'c0846b85-cbd1-534e-9758-c4a5fa461dde')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'c0846b85-cbd1-534e-9758-c4a5fa461dde', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', 1, N'Seeded demonstration: Paid.', N'2026-10-29T12:30:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'2b711714-74a9-5b9c-bce5-7e9e0ad90036')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'2b711714-74a9-5b9c-bce5-7e9e0ad90036', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', 3, N'Seeded demonstration: Accepted.', N'2026-10-29T14:30:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'b3103ff2-dcb3-5f20-b5b2-799c9526b97e')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'b3103ff2-dcb3-5f20-b5b2-799c9526b97e', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', 4, N'Seeded demonstration: Packing.', N'2026-10-29T15:30:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'e966e136-24fe-569f-bbc0-4e2e000b471f')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'e966e136-24fe-569f-bbc0-4e2e000b471f', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', 5, N'Seeded demonstration: Shipped.', N'2026-10-29T16:30:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'4868c120-c829-50b1-ae19-769ecf511b45')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'4868c120-c829-50b1-ae19-769ecf511b45', N'97a96a2c-6d8d-579f-8dd5-c3f9caf82f0e', 6, N'Seeded demonstration: Delivered.', N'2026-10-29T17:30:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [Orders] WHERE [Id]=N'acbe3b07-1c0f-5a73-8c2f-9508742e271a')
    INSERT INTO [Orders] ([Id], [CheckoutKey], [Number], [UserId], [Status], [ShippingMethod], [Subtotal], [Shipping], [Tax], [Total], [Currency], [Recipient], [Phone], [AddressLine1], [AddressLine2], [City], [Region], [PostalCode], [Country], [Note], [RejectionReason], [TrackingNumber], [CancellationRequested], [WarehouseSequence], [CreatedAtUtc], [UpdatedAtUtc])
    VALUES (N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', N'15332cd9-ed63-5268-87ea-012c7909e903', N'NV-DEMO-0002', N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8', 5, 0, 39, 6, 1.95, 46.95, N'USD', N'Demo Customer', N'+96100000000', N'Demo delivery address', NULL, N'Beirut', N'Beirut', N'', N'Lebanon', NULL, NULL, N'NOVA-DEMO-000002', 0, 3, N'2026-11-10T09:20:00+00:00', N'2026-11-10T09:20:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [OrderItems] WHERE [Id]=N'32ab01e7-e86d-588a-b8c1-6dcbc75b7e59')
    INSERT INTO [OrderItems] ([Id], [OrderId], [ProductId], [Sku], [ProductName], [ImageUrl], [Quantity], [UnitPrice])
    VALUES (N'32ab01e7-e86d-588a-b8c1-6dcbc75b7e59', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', N'3b4d1019-a3c0-567e-988c-d72f8696110f', N'NV-0017', N'Moon Bedside Light', N'/assets/products/moon-bedside-light.webp', 1, 39);
IF NOT EXISTS (SELECT 1 FROM [StockReservations] WHERE [Id]=N'9637a25a-6425-5d8f-8862-e4ad839a4dc7')
    INSERT INTO [StockReservations] ([Id], [OrderId], [ProductId], [Quantity], [IsActive], [CreatedAtUtc])
    VALUES (N'9637a25a-6425-5d8f-8862-e4ad839a4dc7', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', N'3b4d1019-a3c0-567e-988c-d72f8696110f', 1, 0, N'2026-11-10T09:20:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [Payments] WHERE [Id]=N'f137766d-0aad-57f2-9d62-660ddee9695c')
    INSERT INTO [Payments] ([Id], [OrderId], [IdempotencyKey], [Amount], [Status], [TransactionId], [Last4], [Brand], [FailureReason], [RefundTransactionId], [CreatedAtUtc], [RefundedAtUtc])
    VALUES (N'f137766d-0aad-57f2-9d62-660ddee9695c', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', N'15332cd9-ed63-5268-87ea-012c7909e903', 46.95, 1, N'mock_15332cd9ed63526887ea012c7909e903', N'4242', N'Visa (test)', NULL, NULL, N'2026-11-10T09:20:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'ff8995d0-ff35-5ae6-b5ff-cb83252a9eec')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'ff8995d0-ff35-5ae6-b5ff-cb83252a9eec', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', 1, N'Seeded demonstration: Paid.', N'2026-11-10T10:20:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'dd5d1e86-340a-5705-96a1-b7df6c8a02ce')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'dd5d1e86-340a-5705-96a1-b7df6c8a02ce', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', 3, N'Seeded demonstration: Accepted.', N'2026-11-10T12:20:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'57409bf2-1627-5f70-9d47-ed164f943ba9')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'57409bf2-1627-5f70-9d47-ed164f943ba9', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', 4, N'Seeded demonstration: Packing.', N'2026-11-10T13:20:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'e500ac29-cf29-5575-9a08-037fd412405c')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'e500ac29-cf29-5575-9a08-037fd412405c', N'acbe3b07-1c0f-5a73-8c2f-9508742e271a', 5, N'Seeded demonstration: Shipped.', N'2026-11-10T14:20:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [Orders] WHERE [Id]=N'a436bc32-2aa2-556a-a73f-4d4b348f58c1')
    INSERT INTO [Orders] ([Id], [CheckoutKey], [Number], [UserId], [Status], [ShippingMethod], [Subtotal], [Shipping], [Tax], [Total], [Currency], [Recipient], [Phone], [AddressLine1], [AddressLine2], [City], [Region], [PostalCode], [Country], [Note], [RejectionReason], [TrackingNumber], [CancellationRequested], [WarehouseSequence], [CreatedAtUtc], [UpdatedAtUtc])
    VALUES (N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', N'929df435-6db2-5782-bc9b-38149a74d3c3', N'NV-DEMO-0003', N'ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8', 1, 0, 129, 0, 6.45, 135.45, N'USD', N'Demo Customer', N'+96100000000', N'Demo delivery address', NULL, N'Beirut', N'Beirut', N'', N'Lebanon', NULL, NULL, NULL, 0, 0, N'2026-11-14T14:10:00+00:00', N'2026-11-14T14:10:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [OrderItems] WHERE [Id]=N'0f53cbc1-0c94-54a8-acfa-ccc09bbdaa4c')
    INSERT INTO [OrderItems] ([Id], [OrderId], [ProductId], [Sku], [ProductName], [ImageUrl], [Quantity], [UnitPrice])
    VALUES (N'0f53cbc1-0c94-54a8-acfa-ccc09bbdaa4c', N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', N'c9df05c6-4dfe-5565-853f-7141d41d8b83', N'NV-0001', N'Halo Wireless Headphones', N'/assets/products/halo-wireless-headphones.webp', 1, 129);
IF NOT EXISTS (SELECT 1 FROM [StockReservations] WHERE [Id]=N'98d99e0a-c430-5b27-ad29-3ca5ae491ec2')
    INSERT INTO [StockReservations] ([Id], [OrderId], [ProductId], [Quantity], [IsActive], [CreatedAtUtc])
    VALUES (N'98d99e0a-c430-5b27-ad29-3ca5ae491ec2', N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', N'c9df05c6-4dfe-5565-853f-7141d41d8b83', 1, 1, N'2026-11-14T14:10:00+00:00');
IF NOT EXISTS (SELECT 1 FROM [Payments] WHERE [Id]=N'723d557d-ff84-53b9-ba00-13febeacefc8')
    INSERT INTO [Payments] ([Id], [OrderId], [IdempotencyKey], [Amount], [Status], [TransactionId], [Last4], [Brand], [FailureReason], [RefundTransactionId], [CreatedAtUtc], [RefundedAtUtc])
    VALUES (N'723d557d-ff84-53b9-ba00-13febeacefc8', N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', N'929df435-6db2-5782-bc9b-38149a74d3c3', 135.45, 1, N'mock_929df4356db25782bc9b38149a74d3c3', N'4242', N'Visa (test)', NULL, NULL, N'2026-11-14T14:10:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [Id]=N'7b99543d-ebfa-51d3-840f-de4dc31b6b7b')
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [Status], [Note], [OccurredAtUtc], [SourceMessageId])
    VALUES (N'7b99543d-ebfa-51d3-840f-de4dc31b6b7b', N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', 1, N'Seeded demonstration: Paid.', N'2026-11-14T15:10:00+00:00', NULL);
IF NOT EXISTS (SELECT 1 FROM [OutboxMessages] WHERE [Id]=N'cd4e614b-0383-523b-ac5a-9d6536e06ac0')
    INSERT INTO [OutboxMessages] ([Id], [CorrelationId], [Type], [RoutingKey], [Payload], [State], [CreatedAtUtc], [SentAtUtc], [Attempts], [LastError])
    VALUES (N'cd4e614b-0383-523b-ac5a-9d6536e06ac0', N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', N'OrderPlacedMessage', N'store.order.placed.v1', N'{"messageId":"cd4e614b-0383-523b-ac5a-9d6536e06ac0","correlationId":"a436bc32-2aa2-556a-a73f-4d4b348f58c1","version":1,"occurredAtUtc":"2026-11-14T14:10:00+00:00","orderId":"a436bc32-2aa2-556a-a73f-4d4b348f58c1","orderNumber":"NV-DEMO-0003","customer":{"customerId":"ff3058ff-dfc1-58d2-a0e9-3a7ef24cece8","name":"Demo Customer","email":"demo@nova.local","phone":"+96100000000"},"shippingAddress":{"recipient":"Demo Customer","phone":"+96100000000","line1":"Demo delivery address","line2":null,"city":"Beirut","region":"Beirut","postalCode":"","country":"Lebanon"},"items":[{"productId":"c9df05c6-4dfe-5565-853f-7141d41d8b83","sku":"NV-0001","name":"Halo Wireless Headphones","quantity":1,"unitPrice":129}],"totals":{"subtotal":129.0,"shipping":0.0,"tax":6.45,"total":135.45,"currency":"USD"},"shippingMethod":"Standard","paymentStatus":"Succeeded","paymentTransactionId":"mock_929df4356db25782bc9b38149a74d3c3"}', 0, N'2026-11-14T14:10:00+00:00', NULL, 0, NULL);
IF NOT EXISTS (SELECT 1 FROM [OutboxMessages] WHERE [Id]=N'bbd148a5-26b9-5ca9-9070-e25e3d7f3892')
    INSERT INTO [OutboxMessages] ([Id], [CorrelationId], [Type], [RoutingKey], [Payload], [State], [CreatedAtUtc], [SentAtUtc], [Attempts], [LastError])
    VALUES (N'bbd148a5-26b9-5ca9-9070-e25e3d7f3892', N'a436bc32-2aa2-556a-a73f-4d4b348f58c1', N'PaymentResultMessage', N'store.payment.result.v1', N'{"messageId":"bbd148a5-26b9-5ca9-9070-e25e3d7f3892","correlationId":"a436bc32-2aa2-556a-a73f-4d4b348f58c1","version":1,"occurredAtUtc":"2026-11-14T14:10:00+00:00","orderId":"a436bc32-2aa2-556a-a73f-4d4b348f58c1","paymentId":"723d557d-ff84-53b9-ba00-13febeacefc8","status":"Succeeded","amount":135.45,"currency":"USD","transactionId":"mock_929df4356db25782bc9b38149a74d3c3","failureReason":null}', 0, N'2026-11-14T14:10:00+00:00', NULL, 0, NULL);

    COMMIT;
END;
GO
SELECT DB_NAME() AS DatabaseName;
SELECT COUNT(*) AS Products FROM Products;
SELECT COUNT(*) AS Categories FROM Categories;
SELECT COUNT(*) AS Orders FROM Orders;
