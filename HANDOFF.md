# NOVA — handoff to Members 2 and 3

## Google features prepared on 1 December 2026

The `feature/google` work adds optional Google sign-in and current-location address suggestions to NOVA only. Setup and the manual acceptance checklist are in [docs/GOOGLE_SETUP.md](docs/GOOGLE_SETUP.md). Google OAuth state/correlation and PKCE use Microsoft's official authentication handler. Existing accounts must explicitly connect the matching Google account while signed in; new Google accounts provide a name and phone number and can add a local password. Only reviewed address text is saved, through the existing address/checkout flow; raw coordinates are not stored.

The single new runtime dependency is `Microsoft.AspNetCore.Authentication.Google` 10.0.15. Database models, Warehouse, RabbitMQ contracts and payment logic are unchanged. The SMTP README instructions are included alongside the Google setup steps. See [GOOGLE_VERIFICATION.md](docs/GOOGLE_VERIFICATION.md) for executed checks and remaining live-provider tests.

Automated coverage includes verified Google email, account linking, lockout, local return URLs, registration cleanup, cart merging, coordinate validation, provider failures, geolocation permission/timeout handling and form updates. The owner confirmed successful Google login on 1 December 2026 after correcting the v3 `email_verified` mapping; all 117 .NET tests pass. Maps credentials are configured locally, and a live lookup through NOVA returned HTTP 200 for fixed public test coordinates. Browser location permission, accuracy and address review remain outstanding, as do separate existing-account linking and password-creation acceptance tests. The README includes per-laptop credential setup for teammates. The owner explicitly requested merging these features and the README on 1 December 2026. Public deployment also needs appropriate Google key restrictions, quotas and public privacy/terms pages.


**30 November update:** both apps now run together through RabbitMQ. See [the full-project verification report](docs/FULL_PROJECT_CHECK_2026-11-30.md) for reproducible demo scripts, fixes, current test evidence, and the remaining live Gemini check. The original Member 1 handoff below is historical.

**NOVA email update:** [EMAIL_SETUP.md](docs/EMAIL_SETUP.md) describes real password-reset delivery, per-laptop sender setup, and its verification limits. The forgot-password page no longer reveals reset links.

22 November 2026. Integrated into `ramiabouaziz/ecommerce-warehouse-rabbitmq`; current integration checks are in [INTEGRATION_VERIFICATION.md](docs/INTEGRATION_VERIFICATION.md). Keep ASP.NET Core MVC/.NET 10, Razor, Bootstrap, vanilla JavaScript, EF Core and SQL Server. Open `EcommerceWarehouse.slnx`; run the commands in README. Existing development URL: **https://localhost:7143**.

## Responsibility status

| Member 1 area | Status / evidence |
|---|---|
| Restore/build, schema/model and local setup | Verified; clean restore and zero-warning Release build, model check |
| Accounts, addresses, wishlist | Verified; HTTP and SQL tests, including the repaired wishlist query |
| Catalogue, photographs, cart and checkout | Verified; local image checks, HTTP tests, actual browser mock checkout |
| Orders, refunds, notifications and local integration handlers | Verified locally; SQL tests and two-tab SignalR update |
| Responsive design | Verified across 375/768/1440 px, light/dark, 10 screens |
| Cross-engine browser and full screen-reader/WCAG review | Outstanding; browser automation could not safely open native Chrome |
| Documentation and critical tests | Supplied and executed; README, this file, audit, QA report |

See [MEMBER1_AUDIT.md](docs/MEMBER1_AUDIT.md) for every responsibility, initial/final status and file/line evidence. [QA_REPORT.md](docs/QA_REPORT.md) describes exactly what ran and what did not.

## What changed and why

- Refreshed storefront typography, spacing, component surfaces, product cards, hero actions, forms, footer, responsive layouts and dark mode. Preserved routes, branding and architecture; no runtime/npm dependency was added.
- Fixed the wishlist's EF query, which returned HTTP 500 even for an empty wishlist. Navigation loading now precedes product projection; SQL and HTTP regressions cover it.
- Made related-product ordering deterministic, eliminating an EF runtime warning.
- Rejected malformed shipping-method queries using ModelState. Pricing, payment gateway, authentication rules and RabbitMQ contracts were not redesigned.
- Fixed unavailable-checkout activation, gallery/theme pressed states, search ArrowUp selection, Escape handling and pending-search cancellation. Added search loading/error announcements, AJAX busy state and an order-refresh retry message.
- Associated the saved-address label with its actual select ID, fixed the heading accent's contrast, and filled missing catalogue/wishlist heading levels.
- Removed the frontend debug log and corrected test-analyzer warnings. Added SQL, HTTP and dependency-free Node regressions.
- Added disposable QA start/stop tools and a read-only all-table database fingerprint. The normal run script disables demo seed writes by default.
- Replaced obsolete setup/validation claims with current evidence. Selected public-page screenshots from the original audit are in `docs/qa/`. Machine-specific logs and database snapshots are excluded from Git.

## Design system

`wwwroot/css/site.css` retains component geometry. The clearly separated `design-system.css` owns the refreshed presentation and breakpoint refinements. Edit the latter for new visual work; avoid scattering another layer of overrides across views.

| Token / convention | Value / use |
|---|---|
| Light surfaces | paper `#f7f8f4`, white surface, soft `#edf0e8` |
| Light text/accent | ink `#213c32`, muted `#59665d`, green `#355b48` |
| Dark surfaces/text | paper `#17251e`, surface `#21342a`, ink `#f0f4e9`, muted `#c0ccbd` |
| Status / focus | danger/warning variables; visible three-pixel focus outline; light/dark focus tokens |
| Type | Manrope headings; DM Sans body; system fallbacks; 16 px body; fluid page/hero headings |
| Spacing | 4/8/12/16/24/32/48 px tokens; wider section gaps |
| Components | shared button/input/card/panel/navigation/dialog/toast/skeleton rules; primary controls generally 44–48 px high |
| Surfaces | 12 px controls, 14–24 px cards/panels, restrained shadows |
| Breakpoints | 1100, 800, 560 px; explicitly checked at 1440/768/375 |
| Photography | existing local square WebPs, object-fit contain, meaningful alt text, representative-photo captions |
| Motion | short hover transitions; existing reduced-motion override retained |

Native forms remain the baseline; JavaScript enhances carts, galleries, search, payment helpers and live orders. Do not remove server validation or owner authorization when changing the UI.

## Data preservation and assumptions

- Existing **OnlineStoreDb** on **(localdb)\MSSQLLocalDB** was not reset, migrated, reseeded or recreated. All-column fingerprints of all 23 tables matched, including RowVersion. Existing customers, prices, stock, carts, orders, payments and relationships are unchanged.
- All database-writing acceptance tests used generated `NovaStoreTests_<guid>` databases. Their cleanup checks the exact generated-name pattern and recorded executable before deleting anything. QA fixtures are not real customers.
- The existing connection string, schema, seed catalogue, licensed photos, photo manifest and authentication/payment service were preserved. In the integrated checkout, demo seeding defaults to false, and both families of shared contracts are retained. The checkout change is a narrow validation correction.
- Member 1 scope was inferred from repository ownership documents because the request's context fields were blank and the original assignment PDF was unavailable. Confirm that ownership mapping with the team's actual grading document before submission.
- No node_modules directory or npm build existed. Clean .NET outputs and a fresh NuGet cache are the relevant clean-install workflow.
- The 36 products remain fictional, using 36 representative photos and 36 detail crops. Captions and source/license credits remain required. No image-generation service or new photographs were used.
- The original NOVA folder was not a Git checkout. This handoff is now integrated into a clone of the team repository: store files are under `src/Client.Web`; the warehouse starter, Compose file and original draft message records are preserved. Raw local audit files remain outside version control.

## Member 2 next steps

1. Build the separate warehouse app/database; use the agreed stable category/product IDs from `Database/CatalogSeed.json`.
2. Implement warehouse product/inventory CRUD and fulfilment states. Coordinate report data with Member 3, who owns reporting in this repository.
3. Publish versioned ProductUpdated/StockChanged and monotonic order status messages through Member 3's transport; follow the stock-reservation semantics in INTEGRATION.md.
4. Keep customer records in the store. Do not connect the warehouse directly to OnlineStoreDb.
5. Run cross-engine/mobile/screen-reader acceptance and preserve the source/photo attribution when expanding the catalogue.

## Member 3 next steps

1. Reconcile the original draft records in `Messages.cs` with NOVA's seven v1 types in `StoreMessages.cs`. Agree IDs, routing keys and state transitions before changing payloads. They coexist for source compatibility but are not wire-compatible.
2. Add real RabbitMQ provisioning and per-app BackgroundServices. Dispatch pending outbox messages, use publisher confirms, and call IOutboxDeliveryRecorder only after confirmed publication.
3. Use manual acknowledgements, retry/backoff, dead-letter handling and existing inbox/version guards for incoming messages. Retry stock messages arriving before product creation.
4. Wire the real warehouse round trip, cancellation race, duplicate/stale messages and offline/restart recovery. The simulator is not proof of these transport behaviors.
5. Implement the assigned reporting/charts/export features and provide team deployment/run instructions. Older NOVA documents mention an external API feature; confirm its assignment scope separately. Configure real SMTP only when the team intends to deliver email.

## Known limits / remaining acceptance

- In-app Chromium layouts and interactions passed. Native Chrome checking was stopped by the computer-use safety layer because it could not determine the URL on Windows; no workaround was attempted. Firefox/WebKit/Safari and physical devices were not tested.
- The automated DOM check covers labels, alt attributes, heading count, overflow and simple text contrast. It is not a complete WCAG AA certification; test screen readers, browser zoom, all interaction states and physical-device behavior before claiming conformance.
- Polling fallback/error behavior has Node regression coverage and the HTTP live endpoint passed. Real network interruption/recovery under different browsers remains a team test.
- Real RabbitMQ, warehouse, external AI and SMTP are not supplied/verified by this Member 1 handoff. Mock payments never move funds.
- Performance numbers are warm local HTTP timings, not Lighthouse, Core Web Vitals, load testing or mobile network measurements.

## Handoff commands

```powershell
dotnet restore EcommerceWarehouse.slnx
dotnet build EcommerceWarehouse.slnx -c Release
.\scripts\Validate-Project.ps1 -SqlTests
.\scripts\Start-QA.ps1
.\scripts\Test-Storefront.ps1
.\scripts\Test-ProductPhotos.ps1 -BaseUrl https://localhost:7243
.\scripts\Stop-QA.ps1
.\scripts\Run.ps1
```

Run QA with PowerShell 7 and Node 22+. Keep the initial migration/frozen model intact unless deliberately adding a reviewed future migration. Do not use `-CreateDatabase` or `-SeedDemoData` on an existing store as a troubleshooting shortcut.
