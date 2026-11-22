# NOVA integration into the team repository

Verified 22 November 2026 in a clone of `ramiabouaziz/ecommerce-warehouse-rabbitmq`, based on main commit `56f2815506d1450dc01deaeb00000fda1459572e`.

## Integration changes

- Replaced only the Client.Web starter with the existing NOVA storefront, including its redesigned interface, licensed local product photos, account/cart/checkout/order functionality and tests.
- Kept the existing `EcommerceWarehouse.slnx` as the canonical solution and added the store test project. Updated script, test and documentation paths to `src/Client.Web`.
- Preserved `OnlineStore.Web` as the store namespace and assembly name, including embedded migration resource names and the existing user-secrets ID.
- Preserved all Warehouse.Web source, `docker-compose.yml`, `Shared.Contracts.csproj` and the team's original `Shared.Contracts/Messages.cs`. Added NOVA's distinct message types as `StoreMessages.cs`, plus `MessageNames.cs`. They coexist but are not wire-compatible; team agreement is required before broker transport is implemented.
- Preserved the committed connection string, seed catalogue, schema/migrations, prices and all 72 licensed product WebPs. Development demo seeding defaults to false; a fresh installation can opt in explicitly.
- Added Node 22 setup to the Windows validation workflow. No new runtime dependencies were introduced for the integration.
- Excluded local database backups, private audit snapshots, generated test fixtures, logs, build outputs and user secrets from Git. Product-photo verification can run without the original private order-image backup; portable legacy-image behavior remains covered by unit tests.

## Checks rerun in this combined checkout

| Check | Result |
|---|---|
| Restore and complete Release build | Passed for Client.Web, Warehouse.Web, Shared.Contracts and tests; 0 errors, 0 warnings |
| .NET tests with real LocalDB enabled | 61 passed, 0 failed, 0 skipped, including 9 isolated SQL integration tests |
| Frontend behavior tests | 9 passed |
| JavaScript syntax checks | Passed |
| EF migration/model consistency | No pending model changes; no migration applied to OnlineStoreDb |
| HTTP storefront acceptance | 85 passed, including registration/login, wishlist, cart, mock checkout, orders, ownership and local integration handlers |
| Local product photography | 72 files passed SHA256/MIME checks; all 36 product galleries and alt text passed; 7 public routes passed |
| Warehouse starter smoke check | HTTP 200 and expected `Warehouse app is running` response on a separate temporary port |
| Existing database preservation | All-column SHA256 and row counts of all 23 OnlineStoreDb tables matched before/after |
| Disposable QA cleanup | Recorded test server stopped and only its generated NovaStoreTests database removed |
| Store runtime logs | No warning/error entries in the acceptance run |

Run `./scripts/Validate-Project.ps1 -SqlTests` to repeat build/unit/SQL/frontend checks. Use `Start-QA.ps1`, `Test-Storefront.ps1`, `Test-ProductPhotos.ps1 -BaseUrl https://localhost:7243`, then `Stop-QA.ps1` for disposable HTTP acceptance. See the root README for prerequisites and first-install instructions. Local raw reports are under ignored `artifacts/verification`, `docs/qa` and `TestResults`.

The initial fresh NuGet-cache restore stalled and was interrupted. The successful restore/build used the workstation's existing package cache after project outputs had been cleaned. This is not a claim that a fresh-cache download completed locally. The GitHub workflow restores on its Windows runner; consult the actual PR check for that result. Its default test command deliberately skips the 9 LocalDB tests unless `NOVASTORE_TEST_SQL` is configured; the full 61-test run above was performed locally.

## Remaining team work and limits

- The warehouse is still the original starter. Its existing static-file middleware logs a missing-wwwroot warning; the starter route works. This integration does not implement warehouse operations/reporting.
- Real RabbitMQ publishing/consuming, broker recovery, reporting and SMTP delivery are not validated by this merge. Outbox messages stay pending until transport is implemented. Payments remain simulated.
- This integration reran HTTP and code-based checks. It did not repeat the prior 60 desktop/tablet/mobile/theme browser combinations; the UI files are unchanged from that audit. See QA_REPORT.md for the historical results and outstanding cross-browser/screen-reader work.
- Original NOVA documents mention an external API feature. Repository ownership remains Member 1 store, Member 2 warehouse operations, Member 3 reporting and RabbitMQ; confirm additional assignment scope separately.

The original NOVA workspace remains in place. No existing customer account, cart, price, stock, order, payment or relationship was modified during repository integration.
