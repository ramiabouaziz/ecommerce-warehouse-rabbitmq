# Full-project verification — 30 November 2026

Latest team `main` was pulled at `df44f6f` (PR #9). Both applications, SQL Server LocalDB, and RabbitMQ were then run together. The local application checks below pass after the fixes in this change. A real Gemini response is still **unverified** because a Google API key has not been configured.

## Run the isolated demonstration

Use Windows **PowerShell 7.4+**, .NET 10 SDK, SQL Server LocalDB, Docker Desktop, and Node 22 for frontend tests. C# and C# Dev Kit are the VS Code extensions. There is no npm installation step: the application uses Razor and bundled JavaScript. The verified SDK was 10.0.302 and Node was 22.20.0.

From the folder containing `EcommerceWarehouse.slnx`, with Docker Desktop running:

```powershell
dotnet tool restore
dotnet restore EcommerceWarehouse.slnx
dotnet build EcommerceWarehouse.slnx --configuration Release --no-restore
docker compose up -d
./scripts/Start-FullDemo.ps1
```

If HTTPS has not previously been configured, run `dotnet dev-certs https --trust` once. The certificate was already trusted on the verified machine.

| Application | URL | Demonstration login |
|---|---|---|
| NOVA store | https://localhost:7143 | `demo@nova.local` / `NovaDemo!2026` |
| Warehouse | https://localhost:53006 | `admin@nova.local` / `NovaDemo!2026` |
| RabbitMQ management | http://localhost:15672 | `guest` / `guest` |

These are public local-demo credentials, not production credentials. The helper assumes the compose broker's default local guest account. Do not expose this demonstration to the internet.

`Start-FullDemo.ps1` creates only new generated databases named `NovaDemoStore_<run-id>` and `NovaDemoWarehouse_<run-id>`. It installs the store seed into the former, applies warehouse migrations only to the latter, and creates a dedicated `nova-demo-<run-id>` broker virtual host. Application connection strings and integration settings are overridden in the child processes; tracked configuration and existing user secrets are not changed. Both apps use their existing HTTPS ports.

The state, process identities and logs are saved under ignored `artifacts/full-demo/`. Starting again reuses the same databases. The helper refuses occupied ports and unexpected database/process identities. Stop only the recorded apps with:

```powershell
./scripts/Stop-FullDemo.ps1
```

This preserves demo data, RabbitMQ, and other applications. Do not delete `session.json` expecting to reset the existing demo; the helpers deliberately have no destructive reset operation. When rebuilding, stop the demo apps first to release their executable files, then start them again.

## Repeat the checks

```powershell
./scripts/Stop-FullDemo.ps1
dotnet clean EcommerceWarehouse.slnx --configuration Release
./scripts/Validate-Project.ps1 -SqlTests
./scripts/Start-FullDemo.ps1
./scripts/Test-FullDemo.ps1 -Suite Core
./scripts/Test-FullDemo.ps1 -Suite Messaging
./scripts/Test-FullDemo.ps1 -Suite Validation
```

Run the three full-demo suites sequentially. They use the demo customer cart and create products, staff accounts, orders, stock movements, and test messages in the isolated environment. `Messaging` depends on the fixture saved by `Core`; it temporarily stops and restarts the demo apps. Do not use the demo interactively while those suites are running.

The existing `Start-QA.ps1`, `Test-Storefront.ps1`, `Test-ProductPhotos.ps1`, and `Stop-QA.ps1` cover the store independently in a disposable database. `Validate-Project.ps1 -SqlTests` enables the real SQL integration tests; without `-SqlTests`, those nine tests are intentionally skipped. `-Clean` additionally clears project build outputs and uses a fresh private NuGet cache; that cache-isolation option was not part of this final run. The final run used `dotnet clean`, restore, and rebuild with the existing package cache.

## Observed results

| Check actually executed | Result |
|---|---|
| Restore and Release build after `dotnet clean` | Pass; 0 warnings, 0 errors |
| .NET tests with SQL Server integration enabled | 72 pass, 0 skipped |
| Node frontend tests | 9 pass |
| Both EF model snapshots | No pending model changes |
| Both applications' JavaScript syntax | Pass |
| Existing store HTTP acceptance suite | 85 pass |
| Product photo HTTP audit | 72 local WebP files, 36 product galleries, 7 public routes pass |
| Full-demo Core suite | 57 pass |
| Full-demo Messaging suite | 11 pass |
| Tracking-number validation regression suite | 6 pass |
| Both `/health` endpoints | Database and RabbitMQ healthy |
| Original `OnlineStoreDb` | All-column SHA-256 fingerprints and row counts match in all 23 tables |

Core checks cover anonymous access, Staff/Manager/Admin restrictions, antiforgery, invalid/missing records, product create/edit/activation events, duplicate SKU validation, stock receipt propagation and stock limits, paid order fulfilment, cancellation/refund, warehouse rejection/refund, declined payments, fallback advice, and both outboxes draining. PDF and Excel export downloads passed status, size and file-signature checks; export content and print layout were not exhaustively reviewed.

Messaging checks used the real broker: duplicate delivery did not create another order; orders waited while Warehouse was offline; shipment events waited while Store was offline; restart processed both queues; malformed JSON was dead-lettered with its reason; an early payment entered retry and succeeded after its order arrived.

Actual browser checkout was also completed: product → bag → saved address → mock success card → paid order → warehouse accept, pack, ship and deliver. The new order appeared in the warehouse without a manual reload. Customer tracking and Delivered status updated live. Light/dark mode toggled correctly.

Chromium browser layout checks at **375, 768 and 1440 px** covered seven store pages (home, catalogue, product, profile, orders, addresses, wishlist), checkout, and eight warehouse pages (orders, products, order details with a 100-character tracking number, inventory, stock operations, stock history, staff, reports). After fixes, none of these checks showed document-width overflow, broken loaded images or unlabeled visible form controls. This is a focused layout/accessibility check, not WCAG certification or cross-browser/device acceptance.

Local evidence is ignored by Git: `artifacts/full-project-check-2026-11-30/` contains build output and original database fingerprints; `artifacts/full-demo/` contains suite JSON, logs and report downloads; `TestResults/` contains TRX output; `docs/qa/http-tests.json` contains the existing store acceptance results.

## Bugs fixed

| Finding | Correction and evidence |
|---|---|
| A 101-character tracking number was accepted by Warehouse and dead-lettered by Store, leaving their order statuses different | `OrdersController.UpdateStatus` now checks ModelState before fulfilment. Live regression proves 101 characters are rejected without shipping, while 100 characters reach Store intact |
| Warehouse orders overflowed the document on mobile/tablet | Added the missing `.table-responsive` scrolling rule; retested both order list and detail pages |
| A valid long tracking reference overflowed order details | `.details-list strong` now wraps unbroken values; 100-character case passes all three widths |
| Warehouse search/filter controls and stock-operation labels lacked accessible associations | Added search/filter labels and connected labels to the existing custom control IDs; retested rendered controls |
| Empty catalogue search showed installation/synchronization instructions | Distinguish filtered results from an empty catalogue; describe warehouse catalogue ownership accurately |
| Validation script omitted the new messaging project from cleanup and warehouse model/JS checks | Include Shared.Messaging, both EF snapshots, and both applications' JS syntax checks |

No customer application source, payment/authentication services, message contracts, RabbitMQ implementation, database schema, catalogue seed, photo assets or connection-string files were changed. Initial test-harness SQL incorrectly looked for payment status on store Orders; the harness was corrected to read Payments before the successful rerun.

The isolated demo retains test fixtures. Its dead-letter queues intentionally contain the malformed-message test and the pre-fix overlong-tracking reproduction. The original database was never used for these mutations.

## Gemini: remaining interactive step

Warehouse already contains the Gemini HTTP integration. No additional SDK package is needed. Create or select a permitted API key in [Google AI Studio](https://aistudio.google.com/apikey), then run:

```powershell
./scripts/Set-GeminiKey.ps1
./scripts/Stop-FullDemo.ps1 -App Warehouse
./scripts/Start-FullDemo.ps1 -App Warehouse
```

The helper prompts with hidden input and pipes JSON into .NET user-secrets. The key is not put in Git, command arguments, or shell history. User-secrets is local development storage, not an encrypted production vault. The helper has been syntax-checked; saving a real key and making a real Gemini request remain pending.

Open Warehouse → Reports → Get restock advice. A successful live test must display **Gemini AI**, not **Rule-based fallback**. Missing/invalid credentials, unavailable quota or an API failure can trigger fallback. Do not count fallback as proof of Gemini working. Google sign-in and any key/account authorization must be completed by the account owner. No billing was enabled during this work.

## Remaining verification limits

- Live Gemini success is the outstanding external dependency.
- Native Chrome/Edge/Firefox/Safari, real mobile devices, screen readers, concurrency/load testing and production deployment were not verified.
- Payments are the intended mock gateway; real payment processing and real email delivery were not tested.
- Broker restart/data-volume durability was not tested. Compose currently provides RabbitMQ only and has no named data volume; application-offline queue recovery was tested.
- Repository CI uses the normal validation command; the real-broker suites require the Windows demo environment and must be run separately.
