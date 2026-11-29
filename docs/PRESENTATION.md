# Presentation guide (Member 3: RabbitMQ integration and reporting)

The assignment gives the most weight to explaining the code, so this guide has three parts: what to prepare, a timed demo, and answers to the questions most likely to come up.

## Before the demo

- Docker Desktop is running and `docker compose up -d` has started RabbitMQ. Open http://localhost:15672 (guest / guest) on the Queues tab.
- Both apps are running with `Integration:Transport` set to `RabbitMq`. The warehouse has the `Gemini:ApiKey` secret set.
- Purge `store.updates.dead.v1` and `warehouse.orders.dead.v1` so the dead-letter queues start empty, unless you want to show one on purpose.
- Log in to the warehouse as Admin and to the store as a customer, in separate browser windows side by side.
- Have one order already placed and unpaid or unprocessed only if you plan to use it. Otherwise place everything live.
- Remove leftover test data first: the `manager.test@warehouse.local` account and the "Demo Desk Lamp" product (or reuse it for the product step).
- Rotate the Gemini key if it was ever shown on screen or in a screenshot, then set the new one with `dotnet user-secrets set "Gemini:ApiKey" "<key>" --project src/Warehouse.Web`.

## Timed demo (about 5 minutes)

| Time | What you do | What you say |
|---|---|---|
| 0:00 | Show the diagram from the README. | Two apps, two databases, no direct calls. Everything goes through one topic exchange, `commerce.events`. |
| 0:25 | RabbitMQ page, Queues tab. | `warehouse.orders.v1` receives `store.#`, `store.updates.v1` receives `warehouse.#`. Each has a retry queue and a dead-letter queue. |
| 0:50 | In the store, add a product and pay with card 4242. | The order and an outbox row are saved in one transaction. A background dispatcher publishes it. |
| 1:20 | Warehouse dashboard. | The order appeared without a refresh. SignalR pushes it from the consumer. |
| 1:40 | Accept, Start Packing, Ship with a tracking number. | Accept reserves stock. Every step publishes a status message. |
| 2:20 | Store order page. | The timeline moves by itself, driven by `warehouse.order.status.v1`. |
| 2:40 | Stop the warehouse. Place another order. Show `warehouse.orders.v1` with 1 ready message. | The broker is durable, so the message waits. The store never failed. |
| 3:20 | Start the warehouse again. | The message drains within seconds and the order shows up. The inbox makes a repeated delivery harmless. |
| 3:50 | Edit a product price in the warehouse. Open that product in the store. | Product changes travel as `ProductUpdated`. The store ignores any version that is not newer. |
| 4:15 | Reports page, click Ask Gemini. | The AI sees only SKUs, names and quantities, never customer data. If the API is down it falls back to a rule-based answer. |
| 4:40 | Close on the dead-letter queue and the Excel or PDF export. | Failed messages are retried 5 times, then parked with the reason in the headers. |

If time is short, drop the Reports step first, then the product edit. Keep the offline step: it is the one the assignment asks for.

## Questions you should be ready for

**Why two databases and no HTTP between the apps?**
So each app can be stopped, changed or scaled without the other. The only contract is the message format in `Shared.Contracts`.

**What is the outbox and why do we need it?**
Saving the order and publishing the message are two different systems, and one can fail after the other. The outbox saves the message as a row in the same database transaction as the order. A background service then publishes unsent rows and marks them sent only after the broker confirms. If the app crashes in between, the row is still there and goes out later.

**What is the inbox?**
RabbitMQ delivers at least once, so the same message can arrive twice. Each consumer stores every `MessageId` it has handled and skips repeats. The check and the business change happen in one transaction.

**When exactly is a message acknowledged?**
Only after it was processed and saved. Acknowledgement is manual and prefetch is 1, so a consumer holds one message at a time. If the app dies before the ack, RabbitMQ gives the message to the consumer again.

**What happens when processing fails?**
The message goes to the retry queue, waits 10 seconds (a TTL), and returns to the main queue. After 5 attempts it goes to the dead-letter queue. A malformed message skips the retries and goes straight there.

**Why a topic exchange?**
The routing key says what happened, like `store.order.placed.v1`. Each side binds one queue with a wildcard (`store.#` or `warehouse.#`), so adding a new message type needs no new queue. The `v1` in the key lets us introduce a v2 later without breaking v1 consumers.

**What if messages arrive late or out of order?**
Order status messages carry a sequence number that only increases, so an old one cannot overwrite a newer state. Stock messages carry the absolute available quantity plus a version, and product messages carry `CatalogVersion`. A payment result that arrives before its order is retried until the order exists.

**Why is a paid order not the same as an accepted one?**
Payment happens in the store. Acceptance is the warehouse deciding it can fulfil the order and reserving stock. The warehouse never accepts an unpaid order.

**Can a customer cancel after the order is accepted?**
They can ask. It stays a request until the warehouse confirms and releases the reserved stock. After the order has shipped, the warehouse refuses.

**Why is deleting a product really a deactivation?**
Orders and stock history point at products. Deactivating keeps that history valid and tells the store to hide the product.

**How does the AI feature work, and what if it fails?**
`RestockAdviceService` collects the lowest-stock products and their last 30 days of sales, sends that table to the Gemini API, and shows the answer. With no key, a timeout or a bad response it builds a rule-based answer instead and labels it as the fallback. Low stock is 5 or fewer available units.

**Why do you have repositories on top of EF Core?**
The controller deals with the web request, the service holds the business rules (for example, stock cannot drop below the reserved quantity), and the repository is the only place with database queries. That makes the rules readable and testable without a database. EF Core's context already acts as a repository, so some people skip the extra layer; we kept it because the assignment asks for it. The one exception is the Reports controller, which only runs read-only aggregation queries and exports.

## What is not done

State these before they are asked.

- Docker Compose starts RabbitMQ only, not the two apps.
- The Reports controller still queries the database context directly.
- The messaging tests cover the contracts, routing keys, malformed-message rules and queue layout. The publisher and consumer against a live broker were tested by hand, and the results are in `docs/QA_REPORT.md`.

Both apps answer `/health` with the database and RabbitMQ status, which is a quick thing to show if asked about monitoring.
