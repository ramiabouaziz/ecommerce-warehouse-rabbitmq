# E-Commerce Store + Warehouse Back-Office

Advanced Programming project, 2026-2027, Université Antonine. Two separate ASP.NET Core MVC applications, each with its own SQL Server database, that talk to each other only through RabbitMQ.

- **NOVA** (`src/Client.Web`) is the customer store: catalogue, cart, checkout with a test payment gateway, order tracking.
- **Warehouse** (`src/Warehouse.Web`) is the back-office for staff: it receives orders, reserves stock, packs and ships them, and reports on activity.
- **Shared.Contracts** holds the message classes both apps use. **Shared.Messaging** holds the RabbitMQ code (publisher, consumer, queue layout).

Neither app reads the other's database or calls its URLs. If one app is stopped, the other keeps working and the messages wait in RabbitMQ.

## How the two apps talk

```
 NOVA store                        RabbitMQ                       Warehouse
 ----------                  ------------------                   ---------
 order saved + outbox row    exchange commerce.events (topic)     inbox check, save order
        |                                                                |
        |-- store.order.placed.v1 ------> warehouse.orders.v1 ---------->|
        |-- store.payment.result.v1 ----> (queue)                        |
        |-- store.order.cancellation-requested.v1 / cancelled.v1 ------->|
        |                                                                |
        |<--------- store.updates.v1 <---- warehouse.order.status.v1 ----|
        |<--------- (queue)          <---- warehouse.stock.changed.v1 ---|
        |<---------                  <---- warehouse.product.updated.v1 -|
 inbox check, update order,
 SignalR push to the customer
```

### Message catalogue

| Message | Direction | Routing key | Queue |
|---|---|---|---|
| OrderPlacedMessage | Store to Warehouse | `store.order.placed.v1` | `warehouse.orders.v1` |
| PaymentResultMessage | Store to Warehouse | `store.payment.result.v1` | `warehouse.orders.v1` |
| OrderCancellationRequestedMessage | Store to Warehouse | `store.order.cancellation-requested.v1` | `warehouse.orders.v1` |
| OrderCancelledMessage (unpaid order) | Store to Warehouse | `store.order.cancelled.v1` | `warehouse.orders.v1` |
| OrderStatusChangedMessage | Warehouse to Store | `warehouse.order.status.v1` | `store.updates.v1` |
| StockChangedMessage | Warehouse to Store | `warehouse.stock.changed.v1` | `store.updates.v1` |
| ProductUpdatedMessage | Warehouse to Store | `warehouse.product.updated.v1` | `store.updates.v1` |

All messages go through one durable topic exchange, `commerce.events`. The warehouse queue is bound to `store.#` and the store queue to `warehouse.#`. Messages are JSON, camelCase, and carry a `MessageId`, a `CorrelationId` (the order or product id) and a version.

The warehouse publishes `ProductUpdatedMessage` whenever a product is created, edited, activated or deactivated. Each product carries a `CatalogVersion`, and the store ignores any update that is not newer than the one it has.

### Reliability

- **Outbox.** A business change and its outgoing message are saved in one database transaction. A background dispatcher then publishes unsent rows with publisher confirms and marks them sent only after the broker confirms. If the app crashes between the two steps, the message is still in the table.
- **Inbox.** Each consumer records every `MessageId` it has handled and skips repeats. Delivery is at-least-once, so repeats are normal.
- **Manual acknowledgement.** A message is acknowledged only after it was processed and saved. Prefetch is 1.
- **Retry and dead letters.** A failed message goes to `*.retry.v1`, waits 10 seconds, and returns to the main queue. After 5 attempts, or immediately if the message is malformed, it goes to `*.dead.v1` with the reason in the headers.
- **Order and staleness.** Status messages carry a per-order sequence number that only increases, and stock messages carry the absolute available quantity plus a version, so a late or repeated message cannot undo newer information. A payment result that arrives before its order is retried until the order exists.
- **Business rules.** The warehouse never accepts an unpaid order. A customer cancellation of a paid order is only a request until the warehouse confirms it, and the warehouse refuses it once the order has shipped.

## What each app does

**NOVA store.** Registration and login (Customer role), 36 products in 6 categories with search, filters and sorting, guest and saved carts, addresses, wishlist, checkout with a dummy gateway (test card 4242 succeeds, 0002 is declined, 9995 is insufficient funds), order history with a live timeline, cancellation requests, receipts. Status changes appear without a refresh through SignalR. Full details are in [docs/STORE_SETUP.md](docs/STORE_SETUP.md), [HANDOFF.md](HANDOFF.md) and [INTEGRATION.md](INTEGRATION.md).

**Warehouse.** Login with three roles: Admin (everything, creates Staff and Manager accounts), Manager (everything Staff can do, plus Reports), Staff (orders, stock and products). Product catalogue and inventory with on-hand, reserved and available quantities, stock receiving and adjustments with a movement history, and order handling: accept (reserves stock), start packing, ship (tracking number required), deliver, reject, cancel (releases the reserved stock). The dashboard and the Orders page update live through SignalR when an order arrives or changes. The Reports page has statistics, charts and export to Excel and PDF.

## Status against the assignment

| Feature | Status |
|---|---|
| Separate apps, own databases, no direct calls | Done |
| Authentication and roles (Customer; Admin, Staff, Manager) | Done |
| EF Core with SQL Server, migrations for both databases | Done |
| RabbitMQ exchange, queues, routing keys | Done |
| Shared contracts, 4+ message types, both directions | Done (7) |
| Manual ack, retry, dead-letter queue, duplicate-safe consumers | Done and tested by hand |
| BackgroundService consumers | Done in both apps |
| SignalR: customer status, admin dashboard | Done |
| Reporting with charts and PDF/Excel export | Done |
| Validation, error handling, message logging | Done |
| Payment gateway (dummy) with result message | Done |
| Outbox pattern (bonus) | Done in both apps |
| Product CRUD in the warehouse, `ProductUpdated` publishing | Done |
| Service and repository layers | Done in both apps. In the warehouse only the Reports controller still queries the DbContext directly |
| Health checks (bonus) | Done: `/health` on both apps checks the database and RabbitMQ |
| Unit tests for messaging (bonus) | Done: routing keys, envelope, malformed-message rules, queue layout (`tests/OnlineStore.Tests/MessagingTests.cs`) |
| External AI API | Implemented; fallback verified locally. Live Gemini requires a valid key and a successful API test |
| Docker Compose for everything (bonus) | Not done. Compose currently starts RabbitMQ only |

## How the code is layered

Both apps follow controller, service, repository. The controller handles the web request and returns a view. The service holds the business rules. The repository is the only class that writes database queries.

In the store this is `Controllers`, `Services` and `Repositories` (`IProductRepository`, `IOrderRepository`). The warehouse has the same layers. Products use `ProductService` and `ProductRepository`. Stock levels, stock movements and stock operations use `InventoryService` and `InventoryRepository`. Orders are read through `OrderQueryService` and `OrderRepository`, and changed by `OrderFulfilmentService`. The dashboard numbers come from `DashboardService`, and the AI advice from `RestockAdviceService`. The Reports controller is the one exception: it still runs its read-only aggregation queries and the Excel and PDF exports against `WarehouseDbContext` directly.

## Running it

Requirements: .NET 10 SDK, SQL Server LocalDB, Docker Desktop. A fuller step-by-step guide with troubleshooting is in [docs/SETUP.md](docs/SETUP.md).

For a local demonstration that preserves existing databases, use the [isolated full-demo instructions and verification report](docs/FULL_PROJECT_CHECK_2026-11-30.md). They start both apps with separate demo databases and a dedicated RabbitMQ virtual host. The original setup below targets the configured application databases.

1. Start RabbitMQ from the repo root: `docker compose up -d`. The management page is http://localhost:15672 (user and password `guest`).
2. Create the databases. The store's steps are in [docs/STORE_SETUP.md](docs/STORE_SETUP.md). For the warehouse, run `dotnet ef database update --project src/Warehouse.Web`. The warehouse seeds its 36 products and stock on first start.
3. Set the secrets for each app. Credentials never go into Git. Run these once per project, replacing `src/Client.Web` with `src/Warehouse.Web` for the second run:

   ```powershell
   dotnet user-secrets set "RabbitMq:UserName" "guest" --project src/Client.Web
   dotnet user-secrets set "RabbitMq:Password" "guest" --project src/Client.Web
   dotnet user-secrets set "Integration:Transport" "RabbitMq" --project src/Client.Web
   ```

   For the warehouse, also set `InitialAdmin:Email` and `InitialAdmin:Password`. They create the first Admin account.
4. Start both apps in separate terminals:

   ```powershell
   dotnet run --project src/Client.Web --launch-profile https
   dotnet run --project src/Warehouse.Web
   ```

   The store is at https://localhost:7143 and the warehouse at https://localhost:53006.

Without `Integration:Transport` set to `RabbitMq`, each app runs on its own: the store keeps its outbox rows and does not publish them.

**NOVA password-reset emails:** follow [the email setup guide](docs/EMAIL_SETUP.md) on each laptop. `scripts/Set-Email.ps1` tests a Gmail/SMTP sender and saves its credentials outside Git. Local reset links open on the laptop running that NOVA instance.

## Trying the full round trip

1. In the store, add a product to the bag and place a test order with the Success card.
2. In the warehouse, the order appears on the dashboard without a refresh. Open it and click Accept Order and Reserve Stock, then Start Packing, then Mark as Shipped with a tracking number, then Mark as Delivered.
3. In the store, open the order and watch the timeline move through each step.

**Offline test.** Stop the warehouse, place an order in the store, and look at `warehouse.orders.v1` in the RabbitMQ page: the messages are waiting. Start the warehouse again and they are processed within seconds. Then stop the store, ship an order from the warehouse, and start the store again: `store.updates.v1` drains and the timeline catches up.

**Cancellation.** Place an order, accept it in the warehouse, then click Request cancellation in the store. The warehouse cancels it, the reserved stock goes back, and the store shows Cancelled. The store only offers this up to the Accepted stage.

## Repository layout

| Path | Contents |
|---|---|
| `src/Client.Web` | NOVA store |
| `src/Warehouse.Web` | Warehouse back-office |
| `src/Shared.Contracts` | Message classes and routing keys |
| `src/Shared.Messaging` | RabbitMQ publisher, consumer, queue layout |
| `tests/OnlineStore.Tests` | Store, SQL integration, and messaging contract/topology tests |
| `Database` | Store schema, seed data, product photo records |
| `docs` | Setup guides, architecture, QA report, [presentation guide](docs/PRESENTATION.md) |

## Team

Member 1: NOVA store. Member 2: warehouse operations. Member 3: RabbitMQ integration, reliability layer, warehouse order handling and reporting.

## Third-party components

Bootstrap 5.3.6 (store), the Microsoft SignalR JavaScript client 8.0.29 (warehouse, `src/Warehouse.Web/wwwroot/lib/signalr`) and Chart.js 4.6.2 (warehouse, `src/Warehouse.Web/wwwroot/lib/chartjs`) are bundled under the MIT license, so the apps need no internet connection for scripts. Product photographs and their licenses are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
