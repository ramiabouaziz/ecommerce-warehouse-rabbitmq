# Member 1 ↔ Members 2/3 integration agreement

## Boundary and ownership

There are two runtime applications: `src/Client.Web` (NOVA, Member 1; assembly/namespace `OnlineStore.Web`) and `src/Warehouse.Web` (operations by Member 2; reporting and RabbitMQ integration by Member 3). The original `Shared.Contracts/Messages.cs` draft records are preserved. NOVA types are in `StoreMessages.cs`; the two catalogues differ in fields and identifiers and are not wire-compatible. Agree a final protocol before implementing adapters or transport. Shared.Contracts is a class library, not a web application. Its definitions are **proposed v1 contracts** requiring team agreement before transport integration. Do not independently rename fields/statuses or generate unrelated product IDs in the warehouse.

No cross-app REST calls, shared DbContext, or direct warehouse access to OnlineStoreDb. Member 3's publisher/consumer runs **inside each app**, and may access that app's own local database. The only wire between applications is RabbitMQ. This package deliberately has no broker connection dependency and no transport stubs claiming delivery.

Store authority: customers, addresses, carts, payment outcomes and immutable order line/price/address snapshots. Warehouse authority: catalogue/master inventory and fulfilment decisions. Store Product/Stock rows are a local projection; the store never synchronously asks the warehouse to validate availability.

## Proposed topology (Member 3 implements it)

Exchange `commerce.events`, durable topic exchange. Queues `warehouse.orders.v1` and `store.updates.v1`, durable, non-exclusive, not auto-delete. Use persistent published messages, publisher confirms and mandatory/unroutable handling. A broker confirm alone does not establish that the warehouse processed an order, and an unroutable return must not be marked successful.

| Contract | Direction | Routing key | Receiving queue |
|---|---|---|---|
| OrderPlacedMessage | Store → warehouse | store.order.placed.v1 | warehouse.orders.v1 |
| PaymentResultMessage | Store → warehouse | store.payment.result.v1 | warehouse.orders.v1 |
| OrderCancellationRequestedMessage | Store → warehouse | store.order.cancellation-requested.v1 | warehouse.orders.v1 |
| OrderCancelledMessage | Store → warehouse | store.order.cancelled.v1 | warehouse.orders.v1 |
| OrderStatusChangedMessage | Warehouse → store | warehouse.order.status.v1 | store.updates.v1 |
| ProductUpdatedMessage | Warehouse → store | warehouse.product.updated.v1 | store.updates.v1 |
| StockChangedMessage | Warehouse → store | warehouse.stock.changed.v1 | store.updates.v1 |

Configure retry/DLQ policies and names with the team; suggested queues are `store.updates.retry.v1`, `store.updates.dead.v1` and corresponding warehouse queues. Retry transient errors with bounded backoff. Malformed/unsupported/poison messages need a dead-letter path and an operator-readable reason, not endless immediate requeue.

## Envelope and JSON

Each message has `messageId` (globally unique GUID, **preserved on retransmission**), `correlationId`, `version` (1), and `occurredAtUtc` (ISO-8601 DateTimeOffset). Order messages correlate to orderId; product/stock messages correlate to productId. JSON uses System.Text.Json web defaults (camelCase). Status fields are case-sensitive documented strings. Decimal values are JSON numbers, not localized currency strings. Currency is USD in this store edition.

Do not serialize EF entities/navigation graphs. Publish the exact plain contract from Shared.Contracts. Code examples in `docs/message-examples/*.json` show all seven shapes. Limits match Shared.Contracts and the receiving handler/entity mappings. Messages contain shipping/contact details, so secure broker credentials, access, storage, logs and retention. Never put password hashes, reset tokens, PAN or CVC into messages.

## Outgoing implementation seam

`IOrderEventPublisher.Queue(IntegrationMessage)` in `Services/OrderEvents.cs` **stages** a row in the same scoped StoreDbContext. OrderService saves the order/payment/reservations/outbox in one SQL transaction. It does not publish remotely. Do not replace this transactional staging with a fire-and-forget network call.

Member 3 adds an outbox dispatcher BackgroundService and registers it in `Program.cs`. Its iteration must:

1. Create a DI scope. Read/claim a batch of Pending rows from the store's own OutboxMessages, with stable ordering by CreatedAtUtc and an additional stable key. This package assumes a single dispatcher until Member 3 adds proper leases/claims for multiple publishers.
2. Publish each persisted Payload to its persisted RoutingKey, preserving row Id as RabbitMQ MessageId and CorrelationId. Set content type application/json, persistent delivery, version/type headers as agreed.
3. Await publisher confirmation and check unroutable returns. Only then call `IOutboxDeliveryRecorder.MarkDeliveredAsync(row.Id)`.
4. On failure call `RecordFailureAsync(row.Id, sanitizedError)` and leave the row Pending for retry. Log metadata, not full personal payloads. No credentials in logs.

A crash after publish but before recording delivery can produce a duplicate: this is **at-least-once**, not exactly-once delivery. The receiver must deduplicate by MessageId. Do not generate a new MessageId on retry. Do not delete a Pending event when the warehouse is offline.

MarkDeliveredAsync changes Paid → SentToWarehouse only after the order publication is confirmed (or a successful payment publication follows an already confirmed order). It is not evidence of warehouse acceptance. No synthetic successful publisher is provided. Outbox rows remain visible during standalone demos.

## Incoming implementation seam

Use a new DI scope per message; never resolve scoped StoreDbContext once into a singleton BackgroundService. Deserialize using Shared.Contracts, then call:

```csharp
var handler = scope.ServiceProvider.GetRequiredService<IOrderStatusUpdateHandler>();
var outcome = await handler.ApplyAsync(statusMessage, cancellationToken);
// ACK after successful return, including Duplicate / IgnoredStale.
```

For catalogue/stock, resolve `ICatalogUpdateHandler` and call `ApplyProductAsync` / `ApplyStockAsync`. These are in-process methods for a trusted consumer, **not public HTTP callbacks**. The dev simulator is gated separately and must not be repurposed into an internet-facing integration endpoint.

Status handling commits its inbox marker and business changes in one SQL transaction. Only after commit does it notify the customer's SignalR connection. A browser notification failure is logged and does not undo the SQL update. Browser reconnect/polling can retrieve the persisted state.

ACK after the local handler has committed. Database deadlocks/concurrency/transient connection failures should be retried with a fresh scope and the same MessageId. Unknown orders/products can occur when related messages arrive out of order: retry/defer them; do not silently drop them. Do not ACK a thrown validation failure without deliberately routing it to a DLQ. Consumers must not run these handlers concurrently for the same aggregate without appropriate retry/ordering strategy.

## Fulfilment and payment semantics

Local flow: `PendingPayment → Paid → SentToWarehouse → Accepted → Packing → Shipped → Delivered`.

The warehouse can send only `Accepted`, `Packing`, `Shipped`, `Delivered`, `Rejected`, `Cancelled`. It cannot set Paid or SentToWarehouse. Valid later full-state messages may skip earlier progress steps to recover from out-of-order delivery. PendingPayment cannot move to fulfilment without a successful payment. Terminal Rejected/Cancelled/Delivered cannot regress. Rejection needs a reason; shipping needs a tracking reference. Sequence is strictly increasing **per order**. A new MessageId with an older/equal WarehouseSequence is recorded as IgnoredStale. A reused MessageId is Duplicate.

Store emits OrderPlaced even when the first payment is declined, so warehouse staff may see an unpaid order. **Never fulfil until a successful payment result is known.** PaymentResult may arrive before OrderPlaced and must be deferred. A retry emits PaymentResult for the same order, not a second OrderPlaced.

Payment statuses are separate: Pending, Succeeded, Declined, Refunded. The latest display is not a ledger of cash settlement. Use PaymentId to distinguish attempts, TransactionId for the processor outcome and MessageId for transport deduplication. Do not double-count the embedded payment result in OrderPlaced and the separate PaymentResult; the separate payment message is the reporting record. For the same PaymentId, Refunded is terminal and must not be overwritten by a delayed Succeeded event. A refund is not a new sale; warehouse revenue reports must distinguish successful amounts, refunded amounts and net totals. Declined attempts contribute zero revenue.

### Cancellation

Unpaid order: store may cancel immediately and emit OrderCancelledMessage. Warehouse must apply/remember this even when it arrives before the matching order.

Paid order before Packing: store sets CancellationRequested and emits OrderCancellationRequestedMessage. This is **not** a definitive cancellation. Warehouse decides: publish Cancelled when it is safe, or continue with its actual Packing/Shipped state if cancellation is too late. The store disables repeated requests while pending. Confirmation Cancelled/Rejected releases still-active local reservations and records a **mock** refund plus a PaymentResult Refunded event. After Packing, customer cancellation is disabled in this edition. Returns after delivery are outside scope.

If a cancellation is denied while the warehouse remains Accepted, there is no separate cancellation-decision contract in this edition; agree an extension before adding that business case. Do not imply the current schema covers every production return workflow.

## Stock projection and IDs

The included Database/CatalogSeed.json supplies stable product/category IDs and SKUs. The warehouse can independently seed its own database from that catalogue or publish its own canonical IDs agreed with Member 1; neither application reads the other's database.

ProductUpdatedMessage contains catalogue data and CatalogVersion; deactivation uses IsActive=false rather than deleting a product referenced by historical orders. StockChangedMessage is an **absolute available quantity**, with monotonic StockVersion, not a delta. New seeded products start at version 1; warehouse changes must use later versions or deliberately agree an initial bootstrap.

The store keeps ReservedQuantity for its successful orders not yet reflected in an incoming warehouse snapshot. Store availability is max(0, StockQuantity - ReservedQuantity). When a warehouse quantity already accounts for an order allocation, list that order in CoveredOrderIds. The handler releases that local reserve exactly once. Warehouse snapshots are cumulative as of StockVersion. A delayed older snapshot cannot replace current StockQuantity, but its covered-order evidence can still reconcile a reservation already reflected in the newer quantity. Repeat relevant covered IDs until reconciliation is safe; the current contract limits the list to 500, so agree a batching/reconciliation extension for larger deployments.

Example: local snapshot 10, local order quantity 2 => available 8. Warehouse allocates the same 2 and publishes absolute 8 with that OrderId covered. Store sets stock 8 and releases its local reserve 2, leaving availability 8, not 6. A rejected allocation must eventually be reflected in a new warehouse snapshot if the warehouse had already reduced stock; store does not invent warehouse inventory adjustments.

Category data rides inside product updates and has no independent category version. The warehouse must serialize/coordinate category edits or extend the contract before concurrent category renames. ProductUpdated currently updates the primary product image, not a full gallery feed; additional gallery synchronization is an extension.

## SignalR ownership

`OrderHub` requires the Customer role. There is no arbitrary group-join method. `SignalROrderNotifier` targets `Clients.User(order.UserId)`. The browser's `/Orders/Live/{id}` fallback is authorized and owner-filtered. This is store-to-own-browser communication, not app-to-app HTTP communication.

## Real payment integration warning

The current deterministic mock can safely run inside the local SQL transaction because it makes no remote call. A real processor cannot participate atomically in that SQL transaction. Before swapping to Stripe/PayPal: introduce a staged order/payment intent, provider-side idempotency, authenticated/signed webhook handling, retry/reconciliation, and outbox events only after verified outcomes. Keep raw card collection off this MVC app in a real deployment; use provider-hosted/tokenized collection. Never merely replace ChargeAsync with a network request while claiming SQL rollback reverses a remote charge.

## Team integration acceptance checklist

Both apps use their own databases, authenticate independently, and never call each other directly. Agree JSON/contracts/IDs first; implement transport and handlers; then verify order → payment → warehouse decision → store update, confirmed publication, duplicate replay, stale update, out-of-order dependencies, cancellation race, stock reconciliation, malformed-message DLQ, and offline recovery. The final 3–5-minute project demo must show the actual broker/queue and stopped/restarted warehouse, not only this simulator. Reports/export and the AI API are team deliverables outside Member 1's scope.

### Optional delivery note
`OrderPlacedMessage.CustomerNote` carries the checkout delivery note (maximum 500 characters); it may be null. Treat it as untrusted text and HTML-encode it in the warehouse UI. Do not interpret it as a fulfilment command.
