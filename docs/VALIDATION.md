# Historical authoring validation

> Historical NOVA audit, completed before repository integration. See [INTEGRATION_VERIFICATION.md](INTEGRATION_VERIFICATION.md) for checks rerun in the combined repository. Raw machine logs, account fixtures and database snapshots referenced below are intentionally not published. The three public storefront screenshots in `qa/` are retained; other local evidence remains on the original workstation. Paths below have been adapted to the team layout.

This report records the original authoring environment. Current executed build, SQL, HTTP and browser results are in [QA_REPORT.md](QA_REPORT.md), dated 22 November 2026. The historical limitations below are not the current handoff status.

# Validation record — 15 November 2026

## What this record means

This is a **source-code delivery with executed static checks and static browser previews**, not a certified successful .NET/SQL Server build. It is intentionally explicit about the difference between written test code and tests that ran.

The authoring environment contained Python, Node.js and Chromium/Playwright, but **no .NET SDK/compiler, SQL Server engine, or Docker**. Attempts to obtain an SDK were blocked by network restrictions. Thus none of the following was executed here: NuGet restore, C# or Razor compilation, EF runtime-model comparison, migration application, the SSMS script, xUnit tests, actual Identity login, live SignalR, or a full checkout against SQL Server. No guarantee of “first-run success” is made.

## Executed checks

The detailed, machine-readable records are `STATIC_AUDIT.json` and `STATIC_BROWSER_CHECKS.json`.

- JSON configuration and message examples parsed successfully.
- Project/props XML, project-reference targets and bundled SVG files checked.
- All three authored JavaScript files passed `node --check`.
- The custom stylesheet parsed without top-level CSS parse errors.
- Static schema/fixture checks covered required values, maximum lengths, primary/unique keys, foreign-key targets, monetary precision, 22 table declarations, schema/seed agreement between embedded SQL and the SSMS script, and migration-history identifiers.
- Both supplied Identity V3 password hashes were independently verified against the documented demo password using PBKDF2-HMAC-SHA512. This is **not** a live Identity login test.
- Sample order totals and active stock-reservation aggregates were checked against fixture data.
- Referenced catalogue image files and static view icon IDs exist. Literal Razor partial references resolve to existing files.
- The package contains one web application, uses the SQL Server EF provider, and contains no EF SQLite/InMemory provider, full-card/CVV database column, font binary or `NotImplementedException`/TODO core stub.
- Six self-contained DOM previews (home/catalogue/login × desktop/mobile) had no measured horizontal overflow and no missing images. No JavaScript page errors were observed in that harness.
- The mocked AJAX add-to-bag badge, theme toggle, mobile navigation expansion and password reveal controls passed the browser harness checks.
- Desktop/mobile images were visually inspected for layout. They are watermarked static previews, not a live ASP.NET run.
- The final ZIP is reopened, CRC-checked, checked for required files and compared against its SHA-256 manifest before delivery.

These checks cannot discover every type error, incorrect framework call, Razor tag-helper issue, SQL runtime behavior, concurrency race, authorization defect, or integration failure. They do not replace the next section.

## Included executable tests — not run here

`tests/OnlineStore.Tests` contains 38 test-method declarations, including parameterized cases:

- Calculation, rounding, shipping threshold, cart quantity/merge, conditional shipping-address validation and order-transition rules.
- Mock-card Luhn/allowlist behavior, expiry, outcomes, idempotent references and mock refunds.
- Incoming-status validation, duplicate/stale handling seams and notification failures using controlled test doubles.
- SQL Server provider selection, migration discovery, model-snapshot comparison, and Identity hash compatibility.
- Six opt-in real-SQL-Server tests: atomic/idempotent checkout; duplicate incoming status; cancellation/refund confirmation; declined-payment retry; out-of-order stock reconciliation; and preventing earlier declined messages from incorrectly marking a retried paid order as published.

SQL tests are skipped unless `NOVASTORE_TEST_SQL` is configured. They create and delete a randomly named `NovaStoreTests_<guid>` database; they never intentionally target `OnlineStoreDb`. Use a dedicated local development server, not a production instance.

## Run the missing checks on Windows

From the solution root in PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Validate-Project.ps1
```

The script checks each native command's exit code: restore, EF tool restore, Release build, tests, then `dotnet ef migrations has-pending-model-changes`. The last check validates the authored initial snapshot against the actual EF runtime model. It does not connect to the database by design.

For opt-in SQL tests, first make sure the connection is to your local SQL Server and the Windows account can create/delete test databases:

```powershell
$env:NOVASTORE_TEST_SQL = 'Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True'
powershell -ExecutionPolicy Bypass -File .\scripts\Validate-Project.ps1
Remove-Item Env:\NOVASTORE_TEST_SQL
```

Create the normal application database separately using README.md. Then perform `docs/DEMO.md` in the actual browser. Use a second customer account/incognito browser to verify order/address/receipt access is denied across users, refresh and retry declined payments, repeat a submitted checkout token, and exercise the simulator while the order page remains open.

The optional Windows GitHub Actions workflow is included as source only. It was not pushed, triggered or observed here. Its success must not be inferred from the workflow file's presence.

## Remaining scope limitations

RabbitMQ transport/server/setup, manual acknowledgements/retries/dead-letter handling, hosted broker consumers, warehouse application/reporting, external AI API and the true offline round-trip demo are Member 2/3 responsibilities. This package deliberately does not fake them. Local outgoing messages remain Pending until Member 3 actually publishes and records broker confirmation.

Payments/refunds are test-only. Replacing the mock with Stripe or another real processor requires a staged payment/webhook/idempotency design; it is not safe to perform an external charge inside the current local SQL transaction. Guest carts use in-process session cache and are lost when the app restarts; signed-in carts are in SQL. The warehouse must reconcile authoritative stock through the documented versioned messages. Demo credentials/reset-link logging and simulator are for local Development only. Taxes, catalogue prices, stock, delivery labels and sample orders are fictional teaching data. The custom minimal SignalR WebSocket client falls back to polling and has not had a live runtime compatibility test here.
