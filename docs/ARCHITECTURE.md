# Architecture and entity relationships

## Scope

```text
Customer browser
    │ HTTPS MVC forms / AJAX / authenticated SignalR
    ▼
OnlineStore.Web (Member 1)
    Controllers → application services → repositories / StoreDbContext
       │                        │
       │                        ├─ Mock payment adapter (local, no money moved)
       │                        └─ Development/SMTP email adapter
       ▼
OnlineStoreDb (SQL Server)
    Identity, catalogue projection, carts, order snapshots, payment attempts,
    local stock reservations, history, inbox and transactional outbox
       │
       ├── Member 3 outbox dispatcher ── RabbitMQ ── warehouse consumer
       └── Member 3 store consumer  ◀── RabbitMQ ◀── warehouse publisher

Warehouse application + its own database + reports (Members 2/3, not included)
```

The contracts library has no runtime website. MVC controllers perform authorization and form validation. Services enforce totals, stock rules and transactions. Repositories centralize catalogue/order read queries; transactional services use the scoped DbContext directly. The SQL Server provider is the only database provider. AddDistributedMemoryCache is an in-process guest-session cache, not an alternate application database.

## Entity relationship diagram

```mermaid
erDiagram
  AspNetUsers ||--o{ Addresses : owns
  AspNetUsers ||--o| Carts : owns
  Carts ||--o{ CartItems : contains
  Categories ||--o{ Products : classifies
  Products ||--o{ ProductImages : illustrates
  Products ||--o{ CartItems : selected
  AspNetUsers ||--o{ Orders : places
  Orders ||--|{ OrderItems : snapshots
  Products ||--o{ OrderItems : references
  Orders ||--o{ Payments : attempts
  Orders ||--o{ OrderStatusHistory : tracks
  Orders ||--o{ StockReservations : reserves
  Products ||--o{ StockReservations : allocated
  AspNetUsers ||--o{ WishlistItems : saves
  Products ||--o{ WishlistItems : wished
  AspNetUsers ||--o{ AspNetUserRoles : assigned
  AspNetRoles ||--o{ AspNetUserRoles : contains
```

InboxMessages and OutboxMessages use message IDs as primary keys and correlation IDs as indexed references, not cross-database foreign keys. DevelopmentEmails stores development-only messages. Identity also creates claims, logins and tokens tables. There is no separate CustomerProfiles table because FullName and PhoneNumber are part of ApplicationUser.

## Relational rules

Identity uses its v1 relational schema explicitly, without passkey tables in this edition. User email and username indexes are unique when non-null. Each signed-in user has at most one Cart. A cart has at most one line per product. An order has one snapshot line per product. A customer has at most one default address (filtered unique index); address edits do not alter already-saved order shipping snapshots.

Money uses decimal(18,2), never float/double. Quantity/price constraints reject invalid persisted values. Product, Order and Outbox have SQL rowversion concurrency tokens. Referenced products are restricted from destructive deletion; warehouse messages deactivate them instead. Order children cascade with their order, but the customer cannot delete historical orders through the UI.

## Atomicity and recovery

Checkout serializes the local stock/order write and commits order, items, payment, reservations, cart removal and outbox together. The deterministic local mock is not a remote transaction. Unique checkout/payment keys make repeated submissions idempotent. The SQL stock projection is not a global inventory lock; warehouse acceptance remains authoritative.

Inbox deduplication and business updates commit together. Sequence numbers reject stale order states. SignalR notifies only after SQL commit, so a disconnected browser cannot roll back an accepted warehouse message. Outbox delivery recording happens only after Member 3 confirms actual publication. See INTEGRATION.md for at-least-once and ordering requirements.

## Security

Identity password hashing/lockout; Customer-role authorization; per-user read/write filtering; ViewModels instead of unrestricted entity binding; EF parameters; Razor output encoding; global anti-forgery validation on unsafe MVC methods; HTTPS Secure/HttpOnly cookies; limited login/checkout rate limits; CSP/frame protection; private development-only loopback simulator. Development reset links and email logs are intentionally sensitive: never enable them on a public endpoint.

## Design

NOVA uses warm neutral surfaces, forest-green typography, sage accents, generous spacing and original product illustrations. Bootstrap is bundled locally; custom styles do not require npm. Google Fonts enhance typography when available, with system fallbacks. No font binary is included. The application remains usable without those external fonts. JavaScript progressively enhances forms; server validation is authoritative.
