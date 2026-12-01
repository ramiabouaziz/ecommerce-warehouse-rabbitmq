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
| External AI API | Live Gemini restock advice verified locally on 1 December 2026. Each laptop needs a configured API key; failures are labeled as rule-based fallback |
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

## Set up real password-reset emails on each laptop

NOVA uses SMTP to send real password-reset emails. **Each teammate must complete this setup once on their own laptop. Pulling the repository does not copy another developer's saved email credentials.** This setup applies to NOVA (`src/Client.Web`); Warehouse does not use it.

### 1. Prepare the local project

Get the latest project code and complete the application setup under [Running it](#running-it). NOVA should already open at [https://localhost:7143](https://localhost:7143). Email setup does not require database resets or migrations.

Open **PowerShell 7.4 or later** in the repository root: the folder containing `scripts`, `src` and `EcommerceWarehouse.slnx`. Check the PowerShell version with:

```powershell
$PSVersionTable.PSVersion
```

If it shows Windows PowerShell 5.1, open PowerShell 7 instead. The setup script requires .NET to be installed as part of the project prerequisites.

### 2. Create a Google App Password for the sender

Each teammate can use their own Gmail account to send mail from their local NOVA installation. The sender address and the customer's registered email address can be different.

1. Sign in to the Google account that will send the emails.
2. Enable **2-Step Verification** in that account's security settings.
3. Open [Google App Passwords](https://myaccount.google.com/apppasswords).
4. Create an App Password named `NOVA - my laptop` and copy the generated 16-character password.

Use this App Password in the next step, not the account's normal Google password. If your team uses one shared sender, its owner must provide an authorized App Password for that sender; a password from a different Gmail account will not work. See [Google's App Password help](https://support.google.com/accounts/answer/185833?hl=en) if the option is unavailable.

### 3. Run the email setup script

Replace `your-sender@gmail.com` with the Gmail account used in step 2:

```powershell
.\scripts\Set-Email.ps1 -SenderEmail "your-sender@gmail.com"
```

At `SMTP / Google App Password (hidden):`, paste the App Password and press Enter. Enter it only at this hidden prompt; do not put it in a command, source file, screenshot or chat.

The script uses `smtp.gmail.com` on port `587` with STARTTLS. It sends a setup email to the sender's own inbox and saves the settings only after SMTP accepts that email. The settings are stored in NOVA's local .NET user-secrets, outside Git. No edits to `appsettings.json` are needed.

### 4. Confirm setup succeeded

Look for this terminal message:

```text
SMTP accepted the setup email and settings were saved. Check your inbox/spam, then restart the store.
```

Check Inbox and Spam for **NOVA email setup test**. SMTP acceptance confirms that the server accepted the message; checking the inbox confirms delivery. This test email does not reset a password.

### 5. Restart NOVA

For a normal local launch, stop the running NOVA terminal with **Ctrl+C**, then run:

```powershell
dotnet run --project src/Client.Web --launch-profile https
```

If you already started the project using `Start-FullDemo.ps1`, use these commands instead to restart the same demo store and retain its database:

```powershell
.\scripts\Stop-FullDemo.ps1 -App Store
.\scripts\Start-FullDemo.ps1 -App Store
```

Choose the method you used to start NOVA; do not run two copies on port `7143`. Warehouse does not need restarting for email setup.

### 6. Test the complete password-reset flow

1. Open [NOVA](https://localhost:7143) and register an account with a real email address you can access, or use an existing account in this laptop's NOVA database.
2. Sign out, open **Login > Forgot password**, and enter that registered email address.
3. Check its Inbox and Spam for **Reset your NOVA password**. For privacy, the page shows the same confirmation for registered and unknown addresses; unknown addresses do not receive an email.
4. Open the link **on the same laptop that requested it**, with the same NOVA instance still running. A `localhost` link will not open that laptop's NOVA installation from a phone or another computer.
5. Choose a new password with at least 10 characters, including uppercase, lowercase, a number and a symbol. Confirm that you can log in using it. Reset links expire after one hour and cannot be reused after a successful reset.

Each laptop has its own database and reset tokens. Pulling code does not copy registered accounts between laptops. Once setup succeeds, no App Password entry is needed on each application start; repeat setup if you change or revoke the sender credentials.

### Troubleshooting email setup

| Problem | What to check |
|---|---|
| `Use the 16-character Google App Password. Nothing has been saved.` | Create an App Password for the sender account and enter it at the hidden prompt. Do not enter the normal Google password. |
| SMTP authentication fails | The sender address and App Password must belong to the same Google account. If the App Password was revoked, create a new one and rerun setup. |
| Connection fails or times out | Check internet access and whether your network permits outbound SMTP to `smtp.gmail.com:587`. |
| NOVA says email delivery is disabled | Complete setup for `src/Client.Web` on this laptop and restart the NOVA process. |
| Setup email arrives, but the reset email does not | Check Spam and confirm the recipient is registered in the database used by the currently running NOVA instance. Check the NOVA terminal for SMTP failures. |
| Reset link opens the wrong address | Rerun setup with `-PublicBaseUrl "https://localhost:YOUR_PORT"`, using NOVA's actual HTTPS port, then restart NOVA and request a new link. |
| Reset link is invalid or expired | Request a new link and open it on the same laptop and NOVA instance within one hour. |

For other SMTP providers and configuration details, see [the email setup guide](docs/EMAIL_SETUP.md). NOVA's order-confirmation emails also use the configured sender.

## Optional Google features

**Each teammate must configure these credentials once on their own laptop. Pulling the repository does not copy another developer's keys or secrets.** These features belong to NOVA (`src/Client.Web`).

| Feature | Credentials needed on each laptop |
|---|---|
| **Continue with Google** | A Google OAuth **Client ID and Client secret** for a **Web application** |
| **Use my current location** | A separate **Google Maps API key** with access to **Geocoding API v4** |

The Warehouse Gemini API key and the Gmail SMTP App Password are separate credentials; neither enables these features. Each teammate can create their own Google credentials, or use team credentials supplied privately with the owner's permission. They still need to save them locally using the steps below. Never commit secrets or put them in `appsettings.json`.

### 1. Set up Continue with Google

1. Open [Google Cloud Console](https://console.cloud.google.com/) and select or create your project.
2. Open **Google Auth Platform**. Set the app name to **NOVA** and provide your support/contact email. For a local demo, use an **External** audience with publishing status **Testing**, and add the Google accounts that will test the app under **Audience > Test users**. If using a team-owned client, its owner manages these settings.
3. Open **Clients > Create client**. Choose **Web application** and name it `NOVA local`. Leave **Authorised JavaScript origins** empty for this server-side login flow.
4. Under **Authorised redirect URIs**, add exactly:

   ```text
   https://localhost:7143/signin-google
   ```

   Create the client and keep its **Client ID** and **Client secret** available. A different NOVA HTTPS port requires a matching registered redirect URI.
5. Open **PowerShell 7.4+** in the repository root, where `scripts`, `src` and `EcommerceWarehouse.slnx` are located. Run:

   ```powershell
   .\scripts\Set-Google.ps1 -Feature SignIn
   ```

6. Paste the **Client ID**, press Enter, then paste the **Client secret** into the hidden prompt and press Enter. Wait for **Settings saved outside Git**.
7. Restart NOVA using step 3 below. Open [NOVA login](https://localhost:7143/Account/Login), select **Continue with Google**, and sign in. A new customer completes their name and phone number. If that email already has a NOVA account, sign in with the existing password first, then connect Google through **My account > Sign-in options**.

### 2. Set up Use my current location

1. For a university prototype, follow [Google's Maps Demo Key instructions](https://developers.google.com/maps/documentation/javascript/demo-key). Eligible personal Google accounts can get a demo key without billing; daily limits apply and Geocoding API v4 is supported. For a standard key, follow [Google's Geocoding API v4 setup](https://developers.google.com/maps/documentation/geocoding/get-api-key-v4), including enabling the API, billing, restrictions and quotas. Review any charges before enabling billing.
2. In the same repository-root PowerShell window, run:

   ```powershell
   .\scripts\Set-Google.ps1 -Feature Location
   ```

3. Paste the **Maps API key** into the hidden prompt and press Enter. Wait for **Settings saved outside Git**, then restart NOVA.
4. Sign in and open **My account > Addresses > Add an address**, or enter a new address at checkout. Click **Use my current location** and allow browser location access. Review the suggestion, click **Use this address**, then check the fields before saving. Add apartment/building details manually when necessary.

### 3. Restart and check your setup

For a normal local instance, stop NOVA with **Ctrl+C** in its running terminal, then run:

```powershell
dotnet run --project src/Client.Web --launch-profile https
```

If you are using an **already prepared full-demo session**, restart that same instance instead:

```powershell
.\scripts\Stop-FullDemo.ps1 -App Store
.\scripts\Start-FullDemo.ps1 -App Store
```

The scripts save settings in NOVA's local **.NET user-secrets**, outside Git, and retain existing email settings. Repeat setup only when credentials change or you move to another laptop. No database reset or migration is needed for these Google features.

Without the corresponding credentials, the optional Google button stays hidden; password login and manual address entry remain available. If a button is missing after setup, confirm you configured `src/Client.Web` and restarted the correct NOVA instance. Details and troubleshooting: [Google setup guide](docs/GOOGLE_SETUP.md).

**Verification:** on 1 December 2026, the project owner confirmed Google login worked after the verification-field fix. A live Maps lookup through NOVA also passed with the configured key and fixed public test coordinates. Browser location permission, accuracy and address review still need the owner's test. See [the Google verification report](docs/GOOGLE_VERIFICATION.md).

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
