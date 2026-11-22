# Requirements traceability

Source: uploaded “Project Advanced-Prog CCE Proposal 2026-2027.pdf”, pages 1–3 and 5–6. The PDF calls the Option 1 feature list “Suggested Features (for Grading and Evaluation)”; this package treats them as grading coverage to track, not permission to silently omit team features. “Implemented in source” does not mean compiled or exercised here. See VALIDATION.md.

| PDF requirement | Delivery status | Implementation / ownership |
|---|---|---|
| Separate client MVC application and own database | Implemented in source | src/Client.Web/Program.cs; Data/StoreDbContext.cs; OnlineStoreDb connection |
| No shared database or direct cross-app calls | Implemented boundary | No warehouse connection/HTTP client; local handlers + Shared.Contracts only |
| Secure Customer authentication/authorization | Implemented in source | Controllers/AccountController.cs; Domain/ApplicationUser.cs; Program.cs Identity; owner-scoped repositories |
| CRUD on client main entities | Implemented in source | Controllers/AddressesController.cs; CartController.cs; AccountController.cs; Views/Addresses, Cart, Account; order creation/cancellation. Product CRUD belongs to warehouse. |
| EF Core and separate SQL database | Verified locally; see QA_REPORT.md | Data/StoreModelConfiguration.cs; Data/Migrations/*; Database/OnlineStore_Schema_and_Seed.sql |
| MVC + service/repository layering | Implemented in source | Controllers/; ViewModels/; Views/; Services/; Repositories/ |
| RabbitMQ exchange/queues/routing/publish/consume | Integration boundary; Member 3 pending | Shared.Contracts/MessageNames.cs; Services/OrderEvents.cs; INTEGRATION.md. No broker transport included. |
| Shared .NET contracts, at least four, both directions | Implemented library; team agreement required | src/Shared.Contracts/StoreMessages.cs: seven proposed v1 contracts; original Messages.cs draft records preserved; docs/message-examples/ |
| Manual ack, retries, dead-letter queues | Team-owned pending | Member 3 transport; INTEGRATION.md defines ack/retry/DLQ expectations, not an implementation claim |
| Duplicate-safe consumers | Store-side handler logic implemented | Services/OrderStatusUpdateHandler.cs; CatalogUpdateHandler.cs; Domain/InboxMessage.cs; SQL integration test sources |
| BackgroundService message consumers | Member 3 pending | Program.cs composition-root hand-off; not a fake/dummy background consumer |
| SignalR customer status notifications | Verified in the local browser; broker integration pending | Hubs/OrderHub.cs; Services/OrderStatusUpdateHandler.cs; wwwroot/js/realtime.js; Views/Orders/_OrderLive.cshtml |
| Admin/reporting charts and PDF/Excel export | Outside Member 1, team-owned | Warehouse application, not included. Store receipt print view is not a substitute for admin reporting. |
| Client/server validation and error handling | Implemented in source | ViewModels/*; Services/Money.cs; MockPaymentService.cs; Program.cs filters/error handling; Home/Error view; site.js |
| Logging published/consumed/failed messages | Local logging + integration seam | Services/OrderEvents.cs; OrderStatusUpdateHandler.cs; CatalogUpdateHandler.cs. Actual broker logs remain with transport. |
| External AI/advanced data API | Outside Member 1, team-owned pending | Member 3 integration; not implemented and not silently treated as an optional full-system requirement |
| Online payment, dummy gateway permitted; result message | Implemented mock in source | Services/MockPaymentService.cs; OrderService.cs; Controllers/CheckoutController.cs; Shared.Contracts/PaymentResultMessage |
| Optional Docker Compose | Not included in Member 1 package | Team deployment/infrastructure bonus |
| Optional transactional outbox | Implemented local transaction; dispatcher pending | Domain/OutboxMessage.cs; Services/OrderEvents.cs; OrderService.cs |
| Optional health/management UI | Not included | Team broker monitoring/health-check bonus |
| Optional publisher/consumer unit tests | Tests executed; see QA_REPORT.md | tests/OnlineStore.Tests; status tests, real SQL opt-in atomic outbox/inbox tests. Broker transport tests remain Member 3. |
| Complete VS solution with both apps + contracts | Integrated; warehouse functionality pending | EcommerceWarehouse.slnx contains Client.Web, Warehouse.Web, Shared.Contracts and store tests. Warehouse starter is preserved. |
| Migrations/scripts for both databases | Client delivered; warehouse team-owned | Data/Migrations; Database/* cover OnlineStoreDb only |
| RabbitMQ setup instructions or Compose | Original Compose preserved; transport pending | docker-compose.yml starts RabbitMQ; INTEGRATION.md proposes topology. Publisher/consumers still belong to Member 3. |
| Short documentation, diagram, catalogue, screenshots | Member 1 delivered | README.md; INTEGRATION.md; docs/ARCHITECTURE.md; message-examples; runtime screenshots in docs/qa; older static previews retained separately. |
| 3–5 minute full round trip/offline demo | Team-owned verification pending | docs/DEMO.md; simulator does not fulfil actual broker/offline demonstration |
| MVC/OOP, usability, maintainability, explanation | Addressed by design/source; instructor evaluates | Interfaces/DI/ViewModels; custom responsive views; docs/ARCHITECTURE.md; docs/DEMO.md |

## Additional Member 1 prompt requirements

| Prompt requirement | Files / outcome |
|---|---|
| SQL Server + SSMS only, explicit connection | appsettings.json; StoreDbContextFactory; README sections 4–8; Verify.sql |
| 5–8 categories / 30–40 products / demos | SeedV1.sql: 6 categories, 36 products, two customers, three sample orders |
| Foreign keys/indexes/money precision/RowVersion | StoreModelConfiguration.cs; SchemaV1.sql; model snapshot |
| Registration/reset/profile/addresses | AccountController; AddressesController; CustomerServices; Views/Account, Addresses |
| Catalogue/search/sort/filter/pagination/gallery | CatalogController; ProductRepository; Views/Catalog; site.js |
| Guest + persisted cart and merge | CartService; CartController; Views/Cart; site.js |
| Payment records, test outcomes, idempotency | MockPaymentService; OrderService; Payments/Orders unique keys; Checkout views |
| Confirmation/email/receipt | CheckoutController; StoreEmailSender; Views/Orders/Receipt.cshtml |
| Order history/timeline/cancellation/rejection | OrdersController; OrderStateRules; incoming handler; Orders views |
| Integration-ready shared contracts/outbox/inbox | Shared.Contracts; OrderEvents; OrderStatusUpdateHandler; CatalogUpdateHandler; INTEGRATION.md |
| Development-only simulator | DevController; DevelopmentAccess; Views/Dev; no remote/Production access |
| Wishlist optional | WishlistController; WishlistService; WishlistItems |
| Reviews/ratings optional | Deliberately not included; no fabricated ratings |
| Responsive/professional UI, local artwork | wwwroot/css/site.css; wwwroot/assets/products; complete Razor views; refreshed design-system.css |
| Unit tests | BusinessRulesTests, PaymentTests, StatusHandlerTests, ModelTests; opt-in SQL tests |
| ZIP, run guide, troubleshooting, known limitations | ZIP packaging; README; docs/VALIDATION; scripts/Validate-Project.ps1 |
| Guaranteed first-run compile | Clean restore/build verified on the current workstation; see QA_REPORT.md |

## Assumptions / reconciled conflicts

The PDF specifies two apps and an integrated broker demonstration. The Member 1 prompt explicitly forbids building the other app or RabbitMQ infrastructure now. The deliverable therefore covers the store and its integration seams; it is not a complete two-app submission. SQL Server/.NET 10/OnlineStoreDb/NOVA are prompt/environment decisions where the PDF leaves a choice. Dummy payments are allowed. Refunded is a payment state rather than mixing it into warehouse fulfilment states. Paid-order cancellation is a request until the warehouse confirms it.
