# E-Commerce Store + Warehouse Back-Office

Advanced Programming project 2026–2027. This repository combines NOVA, the completed Member 1 storefront, with the existing warehouse starter. The two applications keep separate databases and will communicate through RabbitMQ once Member 3 implements the transport.

| Project | Owner / current state |
|---|---|
| `src/Client.Web` | Member 1: NOVA online store |
| `src/Warehouse.Web` | Member 2: warehouse operations; existing starter preserved |
| `src/Shared.Contracts` | Shared draft and proposed v1 messages; agreement required before transport |
| `tests/OnlineStore.Tests` | Store unit and opt-in SQL integration tests |

Member 3 owns reporting and RabbitMQ integration. See [integration verification](docs/INTEGRATION_VERIFICATION.md) for the tests rerun against this combined checkout.

## NOVA storefront

Customer storefront using **ASP.NET Core MVC / .NET 10**, Razor, bundled Bootstrap 5.3.6, custom CSS and vanilla JavaScript. EF Core and Identity use **SQL Server LocalDB**, database **OnlineStoreDb**, instance **(localdb)\MSSQLLocalDB**. There is no npm frontend build.

Start with [HANDOFF.md](HANDOFF.md), [the responsibility audit](docs/MEMBER1_AUDIT.md), [executed QA results](docs/QA_REPORT.md), and [INTEGRATION.md](INTEGRATION.md). Team ownership follows the repository mapping above. Older NOVA notes mention an external API feature; confirm that against the assignment before expanding scope.

## Run the existing project in VS Code

Open the folder containing `EcommerceWarehouse.slnx` and use the integrated PowerShell terminal. Required: .NET 10 SDK, SQL Server LocalDB, C# Dev Kit (`ms-dotnettools.csdevkit`) and C# (`ms-dotnettools.csharp`). Verify these prerequisites on your machine; no Codex installation is required.

```powershell
dotnet --list-sdks
dotnet restore EcommerceWarehouse.slnx
dotnet build EcommerceWarehouse.slnx -c Release --no-restore
.\scripts\Run.ps1
```

Open **https://localhost:7143**. HTTP 5143 redirects to HTTPS. Authentication, guest-session and antiforgery cookies require HTTPS. On a new machine, trust its development certificate using `dotnet dev-certs https --trust`.

`Run.ps1` disables demo seeding by default and does not run migrations. Keep this checkout's existing database and connection string. Equivalent direct launch:

```powershell
dotnet run --project src/Client.Web --launch-profile https -- --DevelopmentTools:SeedDemoData=false
```

The app checks for the schema; it does not create/migrate it automatically. It creates the Customer role only if missing. The committed Development configuration and run script both disable demo seeding by default. Only the explicit new-install command below enables it.

## First installation on another machine

1. Install .NET 10 SDK and SQL Server LocalDB, or use your team's SQL Server instance. SSMS is an optional management application, not the database engine.
2. Run restore/build above. `global.json` allows newer .NET 10 feature bands. EF/Identity and the local EF tool are pinned to 10.0.15.
3. The committed connection uses Windows authentication, `(localdb)\MSSQLLocalDB`, and `OnlineStoreDb`. For another server, set a local user-secret override without committing credentials:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_INSTANCE;Database=OnlineStoreDb;Trusted_Connection=True;TrustServerCertificate=True" --project src/Client.Web
```

4. **Only for an intentionally new installation**, choose one initialization route: run `Database/OnlineStore_Schema_and_Seed.sql` in SSMS against the intended instance, or apply the supplied initial migration and seed once:

```powershell
dotnet tool restore
dotnet ef database update --project src/Client.Web --startup-project src/Client.Web --configuration Release
.\scripts\Run.ps1 -SeedDemoData
```

5. Use `.\scripts\Run.ps1` subsequently. Do not reset an existing database to fix connection problems. User secrets and `ConnectionStrings__DefaultConnection` override JSON. The app never substitutes SQLite or another provider.

## Build and test

Use **PowerShell 7** for HTTP QA scripts. Node 22+ runs dependency-free frontend tests only; it is not needed to run the website.

```powershell
dotnet build EcommerceWarehouse.slnx -c Release
$env:NOVASTORE_TEST_SQL = 'Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true'
dotnet test EcommerceWarehouse.slnx -c Release --no-build
node --test tests/frontend.test.cjs
```

SQL tests create unique `NovaStoreTests_<guid>` databases and remove only those generated databases. CREATE DATABASE permission is needed. Without `NOVASTORE_TEST_SQL`, SQL tests are explicitly skipped; skipped is not passed.

Run real HTTP acceptance tests with a fresh, seeded QA database:

```powershell
.\scripts\Start-QA.ps1
try {
    .\scripts\Test-Storefront.ps1
    .\scripts\Test-ProductPhotos.ps1 -BaseUrl https://localhost:7243
} finally {
    .\scripts\Stop-QA.ps1
}
```

`Start-QA.ps1` starts a hidden process at HTTPS 7243 / HTTP 5243 using a per-process database override. It never edits configuration files. The acceptance script refuses to run without generated QA metadata. Use a fresh QA session for each complete run so authentication limits and stock fixtures start cleanly. For manual QA, keep the instance running until finished, then call `Stop-QA.ps1`. Synthetic login details in `artifacts/qa/browser-fixture.json` are disposable test data.

`scripts/Validate-Project.ps1` runs restore, build/analyzers, tests, JS syntax checks and EF model consistency. It does not apply migrations unless explicitly passed `-CreateDatabase`. Its `-Clean` option removes only project bin/obj directories and uses a fresh temporary NuGet cache. Stop running store processes before cleaning/building.

No ESLint/stylelint pipeline existed. C# analyzers, JavaScript parsing, behavior tests and browser inspection provide the current checks. No runtime or npm dependencies were added.

## Features and demo data

| Area | Routes / behavior |
|---|---|
| Catalogue | `/Catalog`, `/products/{slug}`; category/brand/price/stock filters, search suggestions, sorting, pagination, gallery |
| Account | Register/login/logout, remembered login, lockout, profile and password change/recovery |
| Saved items | `/Addresses` with owner/default rules; `/Wishlist` |
| Bag | `/Cart`; guest session, signed-in SQL cart, login merge, AJAX quantities and mini-bag |
| Checkout | Server prices, shipping/tax, mock payment, idempotency, stock reservations, retry |
| Orders | `/Orders`; owner-scoped details/receipt, timeline, cancellation request/refund, live notifications |
| Local simulator | `/Dev`, `/Dev/Outbox`, `/Dev/Emails`; Development + loopback + authenticated owner only |

Fresh fixtures contain 6 categories, 36 fictional products, two customers and three sample orders. Demo accounts `demo@nova.local` and `alex@nova.local` use `NovaDemo!2026`. Existing accounts are not reset by this handoff.

Mock cards: `4242 4242 4242 4242` succeeds, `4000 0000 0000 0002` declines, `4000 0000 0000 9995` reports insufficient funds. Use the fill buttons, a future expiry and CVC `123`. Never enter real payment data. The app stores the reference/outcome, brand and last four digits, not PAN/CVC.

Demo amounts: USD; standard shipping $6, free from $100; express $12; illustrative tax 5% of subtotal (not a tax-law claim). Paid cancellation awaits warehouse confirmation. Development emails are stored locally; real SMTP delivery needs separate configuration. Outbox messages remain Pending until Member 3 adds transport.

## Design and photography

`wwwroot/css/site.css` retains layout primitives. `design-system.css`, loaded afterward, owns refreshed tokens, typography, surfaces, controls and responsive refinements. NOVA green/cream branding, Manrope/DM Sans with system fallbacks, routes and page structure remain. Light/dark modes, visible focus, reduced motion and print receipts are supported.

All 72 product WebPs remain local: 36 photographs plus one detail crop each. Fictional products use clearly disclosed representative photos. Preserve [photo credits](src/Client.Web/wwwroot/assets/products/photo-credits.html), the source/license manifest and captions. No new photographs/licenses were introduced during this redesign. Google Fonts is optional; system fonts work without it.

## Folder map

```text
src/Client.Web/
  Controllers/          MVC HTTP endpoints
  Domain/               Entities and statuses
  Data/                 EF mappings, initial migration, SQL
  Services/             Cart, orders, pricing, customer and message handlers
  Repositories/         Product and owner-scoped order queries
  ViewModels/           Request validation and page models
  Views/                Razor screens and shared components
  wwwroot/              CSS, JS, Bootstrap and licensed local photos
src/Warehouse.Web/      Existing warehouse starter, own future database
src/Shared.Contracts/   Original draft messages plus seven proposed v1 store contracts
tests/                  xUnit/SQL tests and Node frontend tests
scripts/                Run, validate, isolated QA, image/data checks
Database/               Installation SQL and catalogue/photo manifests
docs/                   Architecture, audit, QA report and evidence
artifacts/qa/           Ignored temporary QA process/log/fixture metadata
```

## Warehouse and RabbitMQ

Keep the existing Compose configuration. From the repository root:

```powershell
docker compose up -d
dotnet run --project src/Warehouse.Web --urls http://localhost:5244
```

The warehouse starter responds at **http://localhost:5244**. Its operations/reporting UI is still team work. RabbitMQ management is **http://localhost:15672**, with local defaults `guest` / `guest`; override `RABBITMQ_USER` and `RABBITMQ_PASS` in an uncommitted `.env` as appropriate. Starting the broker alone does not dispatch NOVA's outbox: the publisher and consumers remain to be implemented.

`Shared.Contracts/Messages.cs` retains the team's four original draft records. NOVA's seven proposed v1 contracts live in `StoreMessages.cs`, with routing keys in `MessageNames.cs`. These are distinct types, not interchangeable wire formats (including integer versus GUID product IDs). Agree on one versioned protocol before integrating the warehouse. See INTEGRATION.md.

The store keeps its `OnlineStore.Web` namespace and assembly name inside `Client.Web`; this preserves embedded migration SQL, existing type references and launch scripts. Use `EcommerceWarehouse.slnx` as the single team solution.

## Troubleshooting

- SDK/NETSDK1045: install .NET 10 SDK and reopen the terminal; do not retarget the project.
- NuGet timeouts: retry restore with connectivity. The clean audited restore recovered after two interrupted downloads without package changes.
- LocalDB connection: check `sqllocaldb info MSSQLLocalDB`, the Windows identity, and configuration overrides. Preserve database and connection settings.
- Schema not ready: check the intended database; initialize only a deliberate new installation. Do not add a second initial migration.
- EF tool unavailable: run `dotnet tool restore`. Use `--configuration Release`; EF's `-c` selects a DbContext.
- Locked build output: stop the running store/QA process. `Stop-QA.ps1` targets only its recorded QA executable and generated database.
- Cookie/login failure: use HTTPS and a trusted development certificate.
- Queued orders: the real publisher belongs to Member 3. `/Dev` exercises local handlers and is not RabbitMQ.

Cross-engine browser/screen-reader checks and the warehouse/broker round trip remain team acceptance work; see HANDOFF.md for the exact limits.
