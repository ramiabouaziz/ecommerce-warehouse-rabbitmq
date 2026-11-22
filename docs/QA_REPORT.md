# NOVA Member 1 — executed QA report

> Historical NOVA audit, completed before repository integration. See [INTEGRATION_VERIFICATION.md](INTEGRATION_VERIFICATION.md) for checks rerun in the combined repository. Raw machine logs, account fixtures and database snapshots referenced below are intentionally not published. The three public storefront screenshots in `qa/` are retained; other local evidence remains on the original workstation. Paths below have been adapted to the team layout.

Date: 22 November 2026. Windows, .NET SDK 10.0.302, Node 22.20.0, SQL Server LocalDB. Existing C# Dev Kit 3.40.215 and C# 2.160.4 verified; nothing was reinstalled. Tests used the original solution, not a newly generated app.

## Results

| Check | Executed result | Evidence |
|---|---|---|
| Clean install | Removed only the three projects' bin/obj directories; restored into an empty private NuGet cache using --force/--no-http-cache; passed | `qa/restore.log` |
| Baseline build | 0 errors, 12 test-analyzer warnings | `qa/baseline-build.log` |
| Final full Release build | 0 errors, 0 warnings | `qa/build.log` |
| Complete validation script | Restore, local-tool restore, build, all .NET tests, EF model check, JS syntax, frontend tests passed | `qa/validation.log` |
| .NET tests | 61 passed, 0 failed, 0 skipped: 52 non-SQL + 9 real SQL integration tests | `qa/member1-tests.trx`, `qa/tests.log` |
| Frontend regressions | 9 passed, no dependencies installed | `qa/frontend-tests.log` |
| HTTP acceptance | 85 passed against fresh generated QA database | `qa/http-tests.json` |
| Local photography | 72 WebPs and SHA256/MIME checks, 36 detail galleries/alt texts, 7 public routes passed | `qa/photo-tests.json` |
| Responsive/theme DOM checks | 10 screens × 3 widths × 2 themes = 60 combinations passed | `qa/browser-layouts.json` |
| Actual browser purchase | Required field blocked empty submission; test-card helper, mock checkout, saved confirmation and order details passed | Browser run; `qa/order-live.jpg` |
| Actual browser realtime | Two tabs; applying Accepted in the simulator changed the order page and displayed a notification without reloading | `qa/order-live.jpg` |
| Existing DB preservation | All-column SHA256 + row counts of 23 tables unchanged, including RowVersion | `qa/database-before.json`, `qa/database-after.json`, `qa/database-preservation.json` |
| Final QA runtime log | No warn/fail entries after final application rebuild | `qa/runtime-log-check.json` |

NuGet initially timed out downloading Roslyn Workspaces and interrupted SqlClient; its retries completed without changing package versions. The first separate EF invocation needed local-tool restore and the full `--configuration Release` option; the final validation script passed the correct model check. Initial HTTP assertions were corrected to match actual NOVA wording/cookie names, and a new inbox-count assertion was corrected to count unique messages. These were test-harness corrections, distinct from product bugs below.

No npm package.json/node_modules frontend exists. C# compiler/analyzers and JavaScript parser checks were run; there was no existing ESLint/stylelint suite. No claim is made that the folder was cloned remotely during this task.

## Flows exercised

- Public home, catalogue pages, filtered search, suggestions, empty search, invalid filters, missing product/route errors, detail galleries and images.
- Antiforgery rejection; zero/over-limit quantities; sold-out add rejection; guest add/update; registration validation and successful account creation; guest-to-SQL cart merge.
- Empty/add/remove wishlist; profile save; address create/edit/default/delete; cross-owner address denial and SQL default reassignment.
- Standard and express quotes, invalid shipping enum, incomplete checkout, saved-address availability, success/decline/insufficient mock cards, retry, duplicate idempotency key, saved totals, receipt and local confirmation email.
- Outbox records, status replay deduplication, cancellation request/confirmed refund, rejection/refund, Accepted→Packing→Shipped→Delivered, tracking number and all order/receipt/live/result/retry owner-isolation checks.
- Change password, logout, failed and remembered login, safe external return URL handling, development password reset, subsequent login, five-failure lockout and rejection of a correct password during lockout.
- SQL atomic order/payment/reservation/outbox behavior, stale stock reservation reconciliation, confirmed delivery recording, product/stock create/update/duplicate/stale inbox behavior.
- Actual browser AJAX add, gallery photo/alt/pressed-state changes, ArrowUp first-selection regression, mobile navigation, theme toggle, native invalid-field focus, mock checkout and second-tab live order event.
- Native confirmation dialog focused its safe action; Escape dismissed it and returned focus to the request button without changing the order.
- Node regressions for disabled checkout links, theme/gallery state, menu Escape, suggestion selection/cancellation, unavailable-WebSocket polling, delayed-refresh message and no anonymous order polling.

## Reproduced bugs and corrections

| Bug | Impact | Fix and retest |
|---|---|---|
| EF Include after wishlist product projection | `/Wishlist` returned HTTP 500, including empty state | Load Product.Category before projection; SQL and HTTP empty/add/remove/owner tests pass |
| Related-products Take without ordering | EF warning; unstable product choice | Explicit popularity and ID ordering; runtime warning cleared |
| Invalid shipping enum bound to default value | `/Checkout/Quote?method=999` returned a normal quote | Check ModelState; HTTP 400 regression passes |
| Unavailable checkout anchor only styled as loading | Keyboard/programmatic click could still navigate | aria-disabled + removed tab stop + activation guard; Node regression |
| Gallery/theme state not announced | Selected photo/theme ambiguous to assistive technology | aria-pressed synchronized; real browser and Node tests |
| Initial ArrowUp chose penultimate suggestion | Incorrect keyboard result selection | Explicit initial index; actual browser and Node regression |
| Escape could allow delayed search to reopen | Stale suggestions reappeared | Cancel timeout/request; Node regression |
| Menus lacked Escape/focus recovery | Keyboard navigation incomplete | Close disclosures/navigation and restore trigger focus |
| Saved-address label pointed to a different ID | Checkout select had no accessible label | Match label for to saved-address; all 60 DOM checks pass |
| Heading accent had 2.93:1 light contrast | Below large-text contrast threshold | Use green token; repeated light/dark scans pass |
| Very small mobile controls/text | Poor touch/readability | Shared design-system refinements; checked 375/768/1440 layouts |
| Silent refresh/search failures and debug log | Missing useful error status | Search status/toast and visible order retry label; frontend tests |
| Test analyzer warnings | Noisy handoff build | Fact source metadata, cancellation tokens, correct Assert.Single overload; final build zero warnings |
| Stale README validation and illustration claims | Misleading setup/handoff | Current run/seed/QA guidance and licensed-photo documentation |

## Responsive and accessibility evidence

Tested home, catalogue, product detail, populated cart, checkout, profile, addresses, wishlist, order list and order detail at **375, 768 and 1440 CSS pixels** in both themes. Final checks found one H1 per screen, no horizontal page overflow, no visible unlabelled input/select/textarea, no missing image alt attribute, and no failures in the simple opaque-background text-contrast scan. Decorative images may correctly have empty alt text.

Runtime screenshots: `qa/home-desktop.jpg`, `qa/home-mobile.jpg`, `qa/catalogue-mobile.jpg`, `qa/order-live.jpg`. The previous `docs/screenshots/` files are historical static previews. A duplicate/stale tablet capture was discarded instead of labeling it as evidence; the 768 px DOM results remain in the JSON.

This is basic accessibility verification, not a complete WCAG AA certification. Browser zoom, screen-reader announcements in real assistive software, all colors/states, and physical touch devices still require review.

## Basic performance

Five warm, sequential localhost GETs per route, after one warmup; no browser rendering/network throttling included:

| Route | Mean | Maximum | HTML bytes |
|---|---:|---:|---:|
| Home | 6.6 ms | 8.9 ms | 27,820 |
| Catalogue | 8.3 ms | 10.7 ms | 25,941 |
| Product details | 6.7 ms | 7.4 ms | 17,153 |
| Empty guest cart | 5.5 ms | 5.8 ms | 7,804 |

Raw samples: `qa/performance.json`. Photos remain optimized local WebPs with declared dimensions and lazy loading outside the hero. The hero has high fetch priority. These timings are not a load test, Lighthouse result or Core Web Vitals measurement.

## Unverified / blocked layers

- Native Chrome inspection was blocked when the computer-use tool could not determine the current browser URL safely on Windows. Browser automation ended; no alternate browser-control mechanism was used to bypass the stop. The completed in-app Chromium checks remain valid. Firefox/WebKit/Safari and physical mobile devices are unverified.
- Real RabbitMQ, warehouse processing, publisher confirms across a broker, queue restart/offline recovery, SMTP delivery and external AI integration remain team work.
- Polling failure behavior was tested with the shipped script in Node and an actual owner-authorized HTTP endpoint. A real network-loss/reconnect session across browser engines was not executed.
- The exact provided definition of done is therefore not universally met: cross-browser/full accessibility acceptance remains open. Local Member 1 functionality, clean build, data preservation and documented handoff are verified.
