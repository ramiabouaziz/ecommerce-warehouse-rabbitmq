# Member 1 responsibility audit

> Historical NOVA audit, completed before repository integration. See [INTEGRATION_VERIFICATION.md](INTEGRATION_VERIFICATION.md) for checks rerun in the combined repository. Raw machine logs, account fixtures and database snapshots referenced below are intentionally not published. The three public storefront screenshots in `qa/` are retained; other local evidence remains on the original workstation. Paths below have been adapted to the team layout.

Audited 22 November 2026 against the existing NOVA checkout. Scope comes from `REQUIREMENTS_TRACEABILITY.md`, the previous README, and `INTEGRATION.md`. The original assignment PDF was not available in this pass. The blank project/scope placeholders in the request were resolved from these repository documents.

**Done** means exercised by the checks listed below. **Partial** means implemented but some required acceptance evidence is outstanding. **Broken** records a reproduced defect. **Missing** records a requested deliverable absent at takeover. The initial column combines the source audit with tests run before the relevant correction; it is not a claim that the old authoring report had executed these tests.

| Member 1 responsibility | At takeover | Final status | Source evidence (file:line) and executed verification |
|---|---|---|---|
| Existing MVC / .NET 10 stack and separate SQL database | Done | Done | `src/Client.Web/Program.cs:17`; clean restore, Release build, real LocalDB tests; no architecture/provider change |
| Reproducible restore/build and developer setup | Partial | Done | `scripts/Run.ps1:1`, `scripts/Validate-Project.ps1:1`; clean output/cache restore and final validation script passed; existing SDK/extensions verified |
| EF schema, mappings, migrations and fresh seed | Done | Done | `src/Client.Web/Data/Migrations/20261115000100_InitialCreate.cs:8`, `Database/OnlineStore_Schema_and_Seed.sql:1`; isolated installation and nine SQL tests; model consistency passed |
| Preserve existing customer database | Done | Done | `scripts/Get-DatabaseFingerprint.ps1:1`; all columns/row counts of 23 tables match before/after, including RowVersion |
| Registration/login/logout/remembered login/lockout | Done | Done | `Controllers/AccountController.cs:12`, `:28`, `:41`; HTTP invalid registration, success, wrong password, cookie expiry, safe return URL and lockout tests |
| Profile and password change/recovery | Done | Done | `Controllers/AccountController.cs:45`, `:61`, `:78`, `:89`; profile change, reset link, password reset, subsequent login and password change passed on synthetic accounts |
| Owned shipping addresses, edit/delete/default | Done | Done | `Controllers/AddressesController.cs:8`, `Services/CustomerServices.cs:13`; HTTP CRUD/owner checks plus SQL reassignment and default-on-delete regression |
| Catalogue/search/category/brand/price/stock/sort/pages | Partial | Done | `Repositories/ProductRepository.cs:5`, `:39`; HTTP query/empty/invalid/page checks, real browser suggestions; stable related-product ordering removes runtime warning |
| Product details, gallery and local photographs | Partial | Done | `Views/Catalog/Details.cshtml:5`, `wwwroot/js/site.js:169`; all 36 details pages/72 WebPs verified, gallery selection and alt changes tested in-browser and Node |
| Wishlist | Broken | Done | `Services/CustomerServices.cs:63`; reproduced HTTP 500 from EF Include-after-Select; corrected query; HTTP empty/add/remove and SQL category/owner regression pass |
| Guest cart, SQL cart, login merge, AJAX quantities | Done | Done | `Services/CartService.cs:24`, `:43`, `:80`; HTTP quantity limits/sold-out/add/update/merge/clear; actual browser AJAX add and badge update |
| Unavailable-cart checkout presentation | Broken | Done | `wwwroot/js/site.js:66`, `:165`; disabled anchor removes tab stop and prevents activation; Node regression verifies click prevention; server stock protection retained |
| Server pricing, shipping/tax and input validation | Partial | Done | `Services/OrderService.cs:14`, `Controllers/CheckoutController.cs:21`; calculated totals/quotes and invalid shipping code tested; malformed enum now returns 400; checkout label corrected |
| Three mock outcomes, transactions, retries, idempotency | Done | Done | `Services/OrderService.cs:14`, `:87`; SQL atomicity/idempotency, HTTP success/decline/insufficient/retry; real browser required-field validation and complete mock checkout |
| Confirmation, local development email and receipt | Done | Done | `Controllers/CheckoutController.cs:72`, `Views/Orders/Receipt.cshtml:1`; HTTP saved email, receipt totals and owner isolation; live confirmation inspected. External SMTP is not claimed |
| Owned orders/history/timeline/cancellation/refund | Done | Done | `Controllers/OrdersController.cs:8`, `Services/OrderService.cs:117`; HTTP full Accepted→Packing→Shipped→Delivered, request→Cancelled/refund, Rejected/refund, receipt/detail/live isolation |
| SignalR owner notifications and polling fallback | Partial | Done (local scope) | `Program.cs:120`, `wwwroot/js/realtime.js:10`, `:65`; real second-tab simulator update appeared without reload; Node tests cover unavailable WebSockets, polling, retry label and anonymous inactivity |
| Shared messages / outbox / inbox / stale-version guards | Done | Done (store side) | `src/Shared.Contracts/Messages.cs:4`, `Services/OrderEvents.cs:8`, `Services/OrderStatusUpdateHandler.cs:38`, `Services/CatalogUpdateHandler.cs:8`; SQL transactions, duplicate/stale catalogue/stock/status and delivery-recorder tests |
| Restricted development simulator | Done | Done (local scope) | `Controllers/DevController.cs:9`, `Services/CustomerServices.cs:114`; own-order apply/replay/outbox/mail and cross-owner rejection executed. Production/remote gate reviewed, not independently deployed |
| Professional responsive design and accessible interaction | Partial | Done for tested layouts | `wwwroot/css/design-system.css:1`, `Views/Shared/_Layout.cshtml:1`; 10 screens × 3 widths × 2 themes, no overflow/unlabelled visible fields/missing alt or simple text-contrast failures after fixes; keyboard gallery/search/menu/dialog checks |
| Cross-browser and complete WCAG AA acceptance | Partial | Partial | Chromium in-app browser verified. Native Chrome attempt was stopped by computer-use URL verification; no workaround attempted. Other engines, physical mobile devices and a screen-reader audit remain unverified |
| Critical regression tests, current run guide and handoff | Missing/Partial | Done | `tests/frontend.test.cjs:1`, `scripts/Test-Storefront.ps1:1`, `tests/OnlineStore.Tests/SqlServerIntegrationTests.cs:60`; executed suites; README/HANDOFF/QA report supplied |

Paths in the table beginning with `Controllers`, `Services`, `Repositories`, `Views` or `wwwroot` are relative to `src/Client.Web/`.

## Team responsibilities outside this handoff

| Item | Status | Owner / evidence |
|---|---|---|
| Warehouse product/inventory CRUD, fulfilment, reports, charts, PDF/Excel | Missing in this package by design | Member 2; `INTEGRATION.md:5` and original traceability |
| RabbitMQ provisioning, publisher/consumer BackgroundServices, confirms, manual acknowledgements, retries, DLQ | Missing in this package by design | Member 3; `INTEGRATION.md:33`, `:48` |
| External AI/API integration | Missing in this package by design | Member 3; `INTEGRATION.md:104` |
| Actual broker/warehouse/offline-recovery demonstration | Pending team integration | Simulator and local tests do not establish cross-application delivery |
| Product ratings/reviews | Optional, not implemented | No fake ratings added; original Member 1 scope marked them optional |

The storefront is runnable and locally verified. The full requested definition of done still has the cross-browser/accessibility acceptance limitation above; it is not labeled universally complete.
