# EShop - Pending Work: Gap Analysis, Scenarios and Implementation Plan

Status date: 2026-10-11. Baseline: commit `6a8224a` on `Vikas_Microservices_16_07` (PR #1).
This document **supersedes** `FEATURE_ROADMAP_PLAN.md`. It re-checks every claim against the code as it is now.

---

## 1. Where we are

### Done and verified
| Area | State |
|---|---|
| Angular storefront (Phases 0-9) | Catalog, auth with refresh, basket, async checkout, orders, admin |
| Phase 10 | Rupee formatting, notification service, shared validators, `app-field` |
| Redesign (concept 1d "Mango & Grape") | All 6 designed screens plus orders, account, admin, dialog, 404 |
| Backend fixes | ZipCode column widened, address/payment validators, ownership checks on order endpoints |
| Tests | 103 unit tests, 1 happy-path E2E (all green) |

### Facts found while preparing this plan (verified in code)
These drive the priorities below.

| # | Finding | Evidence | Risk |
|---|---|---|---|
| F1 | **Basket price is trusted.** Checkout only checks `Price > 0`; it never compares with Catalog. | `CheckoutBasketHandler.ValidateBasketForCheckout` | A user can POST a basket at Rs 1 and check out |
| F2 | **Card number and CVV are persisted** in the Orders table (and travel on RabbitMQ). | `OrderConfiguration` Payment columns, `BasketCheckoutEvent` | PCI-DSS violation if ever real; bad practice even for a demo |
| F3 | **Basket is deleted right after publishing** the checkout event. If Ordering's consumer fails (validation, DB down), the customer has no basket and no order. | `CheckoutBasketHandler` | Silent data loss |
| F4 | **No backend tests at all** (no xunit/NUnit project in the solution). | solution has 11 projects, none are tests | Every backend change is unprotected |
| F5 | **No CI.** `.github/workflows` is empty. | repo | Nothing stops a broken merge |
| F6 | **MassTransit fault publishing is broken** (`Guid` cannot be serialised as a header value). | seen in ordering.api logs earlier | Failed messages cannot be moved to the error queue cleanly |
| F7 | **Catalog search/category counts are partly in memory**, and the UI derives categories from the first 50 products only. | `GetProductHandler`, `product-list.ts` | Wrong chips/counts beyond 50 products |
| F8 | **Order dates exist but are never shown.** `CreatedAt` is set by an interceptor but not in `OrderDto`. | `AuditableEntityInterceptor` | Orders list has no date |
| F9 | **No order state machine.** Admin can set any status to any other (Completed -> Draft). `PUT /orders` replaces the whole order (lost-update risk). | `Order.Update` | Data integrity |
| F10 | **Customers cannot cancel, and there is no GET-order-by-id for customers.** The detail page downloads all orders and filters client-side. | `order-detail.ts` | Slow with many orders |
| F11 | **Tokens live in localStorage; no CSP.** Documented tradeoff, but XSS would expose the refresh token. | `token-storage.service.ts` | Security |
| F12 | **No footer, legal pages, meta description; favicon is the default file.** | `index.html`, `public/` | Looks unfinished |
| F13 | **Phone-width layouts and hover/focus states were never visually verified** (the preview pane kept resetting emulation). | redesign sessions | Unknown defects |
| F14 | **Discount service still has old coupon amounts** until the container is rebuilt (migration `RescaleCouponsToRupees` is committed, not applied). | running stack | Wrong discounts in demo |
| F15 | **Docker build takes ~20 minutes on a flaky network** (NuGet restore timeouts). | build log | Slow feedback |
| F16 | **Secrets are safe**: `src/.env` is gitignored, `.env.example` is committed. | `git check-ignore` | OK |

---

## 2. Pending features (your original list, re-scoped)

| # | Feature | State now | Phase |
|---|---|---|---|
| 1 | Gen-Z UI | Done (redesign). Needs phone/hover verification | 11 |
| 2 | Pop-up messages | Done (`NotificationService`) | - |
| 3 | Validations | Done for forms; backend audit of Catalog/Basket/Identity still open | 12, 18 |
| 4 | Saved addresses and profile (Flipkart-style) | Missing | 14 |
| 5 | GPS | Missing | 15 |
| 6 | Delivery status | Missing | 16 |
| 7 | Order status | Partial (4 states, no rules/history) | 16 |
| 8 | Login and home UI | Login done; **no home/landing page** (hero, trending) | 17 |
| 9 | Multiple pagination | Numbered pages done; page-size, infinite scroll and server-side everything open | 17 |
| 10 | Product images | Missing (tiles are a placeholder by design) | 13 |
| 11 | Rupee | Done | - |

---

## 3. Scenario catalogue

Legend: OK = handled and verified. PART = partly handled. GAP = not handled. UNV = not verified yet.
Each GAP/PART/UNV row is owned by a phase (last column) and becomes a test case there.

### 3.1 Authentication and session
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| A1 | Wrong password | Inline banner, no navigation | OK | - |
| A2 | Access token expires while browsing | Silent refresh, request retried | OK | - |
| A3 | Several requests fail at once after expiry | One refresh, others wait (refresh tokens are single-use) | OK | - |
| A4 | Refresh token expired or revoked | Redirect to login **with a "session expired" message**, returnUrl kept | PART (silent logout) | 18 |
| A5 | User logs out in tab 1 | Tab 2 also drops to signed-out state (storage event) | UNV | 18 |
| A6 | Role removed while logged in | Admin screens stop working within one token lifetime (15 min); consider shorter / revocation | PART | 18 |
| A7 | Register with taken username or email | Field-level message from API | OK (banner) | 18 |
| A8 | Brute-force login | Rate limit + lockout + generic message | UNV (gateway has a fixed-window policy; is it attached to `/auth`?) | 18 |
| A9 | Forgot password / change password / verify email | Flow exists | GAP | 18 |
| A10 | Account deletion / data export (privacy) | Available | GAP | 18 |
| A11 | Open `/admin/*` as customer | Redirect + "Access denied" toast; API returns 403 | OK | - |
| A12 | Open `/login` while already signed in | Redirect to products | UNV | 11 |

### 3.2 Catalog and discovery
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| C1 | More than 50 products | Chips and counts stay correct | GAP (F7) | 17 |
| C2 | Search with accents, special characters, 200 chars, only spaces | No error, sensible result | UNV | 17 |
| C3 | `?page=99` beyond the last page | Clamp to last page or clear empty state | UNV | 17 |
| C4 | Category or search yields nothing | Empty state with "Clear filters" | OK | - |
| C5 | Catalog service down | Error banner + "Try again" | OK | - |
| C6 | Slow network | Skeleton cards; no layout jump | OK (list only; detail/basket/orders use a spinner) | 11 |
| C7 | Product with no image | Category illustration | OK | - |
| C8 | Product with a real image that 404s | Falls back to illustration | OK (component), UNV end-to-end | 13 |
| C9 | Product has no category / unknown category | Neutral tile, no crash | OK | - |
| C10 | Same product name twice | Admin warned | GAP | 19 |
| C11 | Price filter, availability, ratings | Not required now | out of scope (no data) | later |
| C12 | Product deleted while someone views it | "Product not found" state | OK | - |

### 3.3 Basket
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| B1 | Anonymous clicks Add | Redirect to login, return and add | PART (redirects; item is **not** added after login) | 12 |
| B2 | Basket survives logout / another device | Same basket | OK (server-side) | - |
| B3 | Two tabs change the basket | No lost update | PART (whole-cart replace; small race) | 12 |
| B4 | **Price changed in Catalog after adding** | Checkout shows "prices changed", user confirms | GAP | 12 |
| B5 | **Price tampered via API** | Server rejects / reprices from Catalog | GAP (F1) | 12 |
| B6 | Product deleted while in basket | Line flagged "no longer available", cannot check out | GAP | 12 |
| B7 | Quantity 0, negative, 10 000 | Min 1, sensible max (e.g. 10), server enforces | PART (UI min 1; no max; server only >0) | 12 |
| B8 | Coupon added/removed between add and checkout | Total recalculated and shown before payment | PART (recalculated on store only) | 12 |
| B9 | Discount service unavailable | Basket still works, discount skipped with a notice | UNV (likely a 500) | 12 |
| B10 | Abandoned basket | Expires (TTL), e.g. 30 days | GAP | 12 |
| B11 | Anonymous basket then login (merge) | Guest items merged | GAP (guests cannot add at all) | 12 (decision) |

### 3.4 Checkout and payment
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| K1 | Double-click Place order | One order | OK (button disabled + idempotency key) | - |
| K2 | Refresh the page while "Confirming your order..." | Resumes and lands on the order | GAP (polling lost; basket empty) | 12 |
| K3 | **Consumer fails after the basket was deleted** | Customer is told, basket restored or order retried | GAP (F3) | 12 |
| K4 | RabbitMQ down at checkout | Clear error, basket intact | UNV | 12 |
| K5 | Order takes longer than 20 s | Message tells user to check "My orders" and the order appears | PART (message exists) | 12 |
| K6 | Token expires during checkout | Refresh then continue; form data kept | UNV | 11 |
| K7 | Invalid PIN, short card, expired card, 4-digit CVV | Field errors; nothing sent | OK (CVV limited to 3 digits by column) | - |
| K8 | Card data at rest | Last 4 digits only; **no CVV stored** | GAP (F2) | 12 |
| K9 | Saved address chosen at checkout | One-tap | GAP | 14 |
| K10 | Payment gateway (test mode), failure and retry | Payment status separate from order status | out of scope today (demo payment) | decision |
| K11 | Out of stock | Cannot order | GAP (no inventory model) | decision |
| K12 | Confirmation email / receipt | Sent | GAP | 16 |
| K13 | Browser Back after placing the order | Does not resubmit | UNV | 12 |

### 3.5 Orders and delivery
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| O1 | Order list shows date and sorts newest first | Yes | GAP (F8) | 16 |
| O2 | 200 orders | Paged list; detail loaded by id | GAP (F10) | 16 |
| O3 | Customer opens another customer's order id | 404/403 | OK (ownership checks) | - |
| O4 | Customer cancels before shipping | Allowed, stock/payment reverted | GAP | 16 |
| O5 | Cancel after shipping | Blocked with reason | GAP | 16 |
| O6 | Admin jumps Pending to Delivered / Delivered back to Pending | Only legal transitions | GAP (F9) | 16 |
| O7 | Two admins change one order at once | Second gets a conflict message | GAP (no concurrency token) | 16 |
| O8 | Status history with who/when/note | Timeline in UI | GAP | 16 |
| O9 | Estimated delivery date | Shown, editable by admin | GAP | 16 |
| O10 | Customer notified on status change | Toast/email | GAP | 16 |
| O11 | Reorder | One click rebuilds basket | GAP | 16 |
| O12 | Return/refund | Requested and tracked | later |  |

### 3.6 Profile, addresses, GPS
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| P1 | First-time user, no address | Form opens inline at checkout | GAP | 14 |
| P2 | Add, edit, delete, set default | Works; exactly one default | GAP | 14 |
| P3 | Delete the default address | Another becomes default or none | GAP | 14 |
| P4 | Edit an address used by an old order | Old order unchanged (orders snapshot) | by design, needs a test | 14 |
| P5 | Address limit (e.g. 10) | Clear message | GAP | 14 |
| P6 | User A requests user B's addresses | 403/404 | needs a test | 14 |
| P7 | Phone number format and uniqueness | 10 digits starting 6-9 | validator ready, no field | 14 |
| P8 | PIN code gives city/state | Autofill, editable | GAP | 14 |
| G1 | Location permission denied | Explain, offer manual entry | GAP | 15 |
| G2 | Timeout or low accuracy (>500 m) | Warn, let user move the pin | GAP | 15 |
| G3 | Insecure origin (http, not localhost) | Hide button with explanation | GAP | 15 |
| G4 | Reverse geocoding fails or rate-limited | Keep coordinates, fill nothing, manual entry | GAP | 15 |
| G5 | Location outside India | Warn (service area) | GAP | 15 |
| G6 | Privacy | Coordinates optional, stored only on explicit save, clear wording | GAP | 15 |

### 3.7 Admin
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| M1 | Upload image (type, size, corrupt, duplicate name) | Validated, previewed, replace/remove | GAP | 13 |
| M2 | Delete a product that is in baskets | Baskets show it as unavailable | GAP | 12 |
| M3 | Product list over 50 | Paged | GAP (loads 50) | 19 |
| M4 | Find an order by customer/status/date | Filters | GAP | 19 |
| M5 | Admin order detail | Items, address, history | GAP | 19 |
| M6 | Accidental delete | Confirm dialog | OK | - |
| M7 | Audit trail of admin actions | Who changed what | GAP | 19 |

### 3.8 UI, accessibility and platform
| ID | Scenario | Expected | Now | Phase |
|---|---|---|---|---|
| U1 | 375 px phone | Every screen usable, no horizontal scroll | UNV (F13) | 11 |
| U2 | 768 px tablet and 1100-1280 px laptop | No cramped tables | PART (basket/orders use container queries) | 11 |
| U3 | Keyboard only | Logical order, visible focus, menus close on Esc | UNV | 11 |
| U4 | Screen reader | Names, `aria-invalid`, live regions | PART (fields done) | 11 |
| U5 | Contrast AA | All text/background pairs | UNV (grey text on cream, subtle colours) | 11 |
| U6 | Reduced motion | No animation | OK | - |
| U7 | Dark mode | Optional | GAP (tokens make it feasible) | 20 |
| U8 | Slow 3G, large bundle | Initial JS under budget | PART (518 kB, budget 600 kB) | 20 |
| U9 | Footer, About, Contact, Terms, Privacy | Present | GAP (F12) | 17 |
| U10 | Branded favicon, title, meta description, social preview | Present | GAP | 17 |
| U11 | Offline / network error page | Friendly | PART (toast only) | 20 |
| U12 | Browser matrix | Chrome, Edge, Firefox, Safari (container queries, `:is`) | UNV | 11 |
| U13 | Session-expired modal instead of a hard redirect | Optional | GAP | 18 |

---

## 4. Implementation plan

Order is chosen by **risk first, then visible value**. Each phase ends with: build + unit tests + new tests green, live check against the Docker stack, a written report. **Nothing is committed until you say so.**

Effort: S = under 1 day, M = 1-3 days, L = 3-6 days.

### Phase 11 - Quality gate and verification of what exists  (M)
Why first: everything later builds on the redesign, and parts of it were never verified.
1. **Responsive audit.** Playwright projects at 375, 768, 1100, 1440 with full-page screenshots of every screen; fix defects found (U1, U2). Use real emulation in Playwright, not the preview pane.
2. **Accessibility audit.** Add `@axe-core/playwright`; zero serious/critical violations on every route; contrast check of the token palette (U5); keyboard walkthrough (U3); fix findings.
3. **Hover/focus/active parity** against the handoff, including the `:focus-visible` ring on cards and chips.
4. **Loading skeletons** for detail, basket and orders (C6).
5. **Tooling**: ESLint (`angular-eslint`) + Prettier, `npm run lint`, `npm run e2e:smoke`.
6. **CI** (GitHub Actions): frontend build + unit tests + lint; .NET build; later add backend tests. (F5)
7. **Housekeeping:** rebuild Discount (F14), update PR #1 description, root `README.md` (run/deploy/credentials, architecture diagram), commit design handoff under `docs/design/`.
8. Redirect signed-in users away from `/login` and `/register` (A12); keep form values if the token refreshes during checkout (K6).
**Done when:** CI green on PR; axe clean; screenshots reviewed by you at 4 widths.

### Phase 12 - Cart and checkout integrity  (L)  **highest risk reduction**
1. **Server-side pricing (F1, B5).** Basket resolves each item's price from Catalog (new gRPC `GetProductPrice` on Catalog, or a typed HTTP client with a service token). Client price is ignored. Reject unknown/deleted products (B6) with a field-level problem.
2. **Stale price handling (B4, B8).** On checkout, Basket re-prices; if totals differ it returns 409 with the diff and the UI shows "Prices changed - review" with old/new values and a confirm button.
3. **Quantity rules (B7).** Server max (configurable, default 10), UI stepper max, message.
4. **Resilience (B9).** Discount.Grpc down -> skip discount, log, flag `DiscountUnavailable` so the UI shows "discounts may be missing".
5. **Basket TTL (B10)** and concurrency token on the cart (B3: `If-Match`/version).
6. **Pending-checkout recovery (K2, K5, K13).** Persist `{checkoutEventId, existingOrderIds}` in `sessionStorage`; on load, resume polling; show "Still working" state with a link to My orders.
7. **Do not lose the basket on failure (K3, F3).** Choose one:
   - (a) **Transactional outbox** in Basket: publish, and delete the basket only after Ordering confirms via an `OrderCreated` event; or
   - (b) simpler: keep the basket until the `OrderCreated` reply arrives, mark it "checkout in progress", restore on failure event.
   Recommended: (b) first (small), outbox later.
8. **Payment data minimisation (F2, K8).** Ordering stores `Last4` + brand only; **CVV and full number are never persisted or published** (event carries them only if a gateway is added, and then via the gateway, not our DB). EF migration + data migration masking old rows; update DTOs and validators; order page shows `•••• 1111`.
9. **Fix fault publishing (F6).** Configure MassTransit error/fault with string correlation headers; retry + dead-letter queue policy; admin-visible alert in logs.
10. **Anonymous Add (B1):** after login, auto-add the item the user clicked (carry `pendingAdd` in `returnUrl` state).
11. **Backend tests start here (F4):** new `Basket.Tests`, `Ordering.Tests` (xunit + FluentAssertions + Testcontainers for Postgres/SQL Server). Cover pricing, idempotency, consumer failure, payment masking.
**Done when:** a tampered basket cannot produce a cheaper order (test), consumer failure leaves the basket restorable (test), no CVV in DB (query), E2E for "price changed" path.

### Phase 13 - Product images  (M)
1. Catalog: `POST /products/{id}/image` (multipart; allow `png/jpg/webp`; max 2 MB; magic-byte check, not just extension; GUID file names; strip metadata), `DELETE`; files on a Docker volume (decision D1); `UseStaticFiles` with long-cache headers; gateway route `/catalog-service/images/**`.
2. Image pipeline: generate 320/640/1280 px variants (ImageSharp) -> `srcset`.
3. Seed: generate 7 placeholder images so a fresh DB looks complete; migrate `ImageFile` values (`product-N.png`) to real files.
4. Frontend: `ProductImage` gets `src` from `IMAGE_BASE_URL + imageFile`, `srcset/sizes`, `loading="lazy"`, `decoding="async"`, fixed aspect box (no layout shift), blur-up optional; admin file picker with drag-and-drop, preview, progress, replace/remove.
5. Scenarios: oversized/corrupt/wrong-type upload (M1), upload fails halfway (no orphan row), concurrent replace, deleting a product removes files (orphan cleanup job), 404 image falls back (C8), cache invalidation on replace (content-hash names).
**Done when:** upload -> visible on grid/detail/basket/orders at correct size; invalid files rejected with clear messages (tests).

### Phase 14 - Profile and address book  (L)
1. **Identity DB:** `UserProfile` (full name, phone), `UserAddress` (label, name, phone, line1/2, landmark, city, state, PIN, country, `IsDefault`, lat/lng nullable), unique partial index "one default per user", limit 10.
2. **API:** `GET/PUT /profile`, `GET/POST/PUT/DELETE /addresses`, `PUT /addresses/{id}/default`; FluentValidation (PIN, phone); always filter by the caller's id from the token (P6).
3. **UI:** `/account` tabs Profile | Addresses | Orders shortcut; address cards (default badge), add/edit dialog or page, delete confirm, empty state.
4. **Checkout:** address picker (radio cards, default preselected), "Add new address" inline (P1), "Save to my addresses" checkbox, edit from checkout. Orders **snapshot** the chosen address (P4) - never reference it live.
5. **PIN autofill (P8):** static PIN-prefix -> state table, or India Post API through a backend proxy (cache, timeout, failure ignored).
6. Tests: default uniqueness, deleting the default, ownership, limit, validation.

### Phase 15 - GPS and map  (M)
1. "Use my current location" in the address form: `navigator.geolocation` with `enableHighAccuracy`, 10 s timeout, handling for denied / unavailable / timeout (G1, G2) and secure-context check (G3).
2. Reverse geocode through a **backend proxy** to Nominatim (our User-Agent, 1 req/s limit, 24 h cache); failure keeps coordinates and asks for manual entry (G4). Decision D3 for provider.
3. Leaflet + OSM tiles preview with a draggable pin; accuracy circle; "Confirm location".
4. Coordinates stored only when the user saves; wording explains why (G6); service-area warning outside India (G5).
5. Tests with a mocked geolocation (granted/denied/timeout) and mocked geocoder.

### Phase 16 - Order lifecycle, delivery tracking and notifications  (L)
1. **Domain:** statuses `Pending -> Confirmed -> Packed -> Shipped -> OutForDelivery -> Delivered`; `Cancelled`, `Returned`; transition table enforced in the aggregate (O5, O6); `OrderStatusHistory(status, at, by, note)`; `EstimatedDeliveryDate`, `ShippedAt`, `DeliveredAt`; **row-version** for optimistic concurrency (O7). Data migration maps old `Completed` -> `Delivered`, `Draft` stays internal.
2. **API:** `PUT /orders/{id}/status` (Admin, with expected version), `POST /orders/{id}/cancel` (owner), `GET /orders/{id}` (owner/admin) and `GET /orders/{id}/tracking` (F10), `GET /orders?customer=&status=&from=&to=` with paging; expose `createdAt` (F8).
3. **Events:** `OrderStatusChanged` on RabbitMQ; a Notification consumer writes in-app notifications (and sends email via MailHog in dev) (O10, K12).
4. **UI:** order list with date, status filter and paging (O1, O2); detail with vertical **tracking timeline**, ETA, cancel with confirm; admin dropdown limited to legal next states + note + version conflict toast; "Reorder" (O11); bell/notifications list in the header.
5. Tests: every legal/illegal transition pair, history rows, owner-only cancel, conflict handling, snapshot of address.

### Phase 17 - Home page, catalog at scale and site shell  (M)
1. **Home page** (`/`): hero, category tiles, "New arrivals"/"Popular" rails, footer; products grid moves to `/products` (feature 8).
2. **Server-side everything (C1, C2, C3, F7):** `GET /products/categories` (names + counts), DB-side search/filter/sort (Marten query, `ILIKE`, optional trigram index), price range, `page` clamped; chips read the new endpoint.
3. **Pagination options (feature 9):** page-size selector (12/24/48), "go to page", optional infinite scroll with scroll restoration; paginate My orders and admin lists.
4. **Search UX:** suggestions dropdown, recent searches (local), highlighted match.
5. **Site shell (U9, U10):** footer, About, Contact, Terms, Privacy, branded favicon + `theme-color`, meta description and Open Graph tags, 404/500 pages.
6. Tests: `?page` bounds, search edge cases, categories >50.

### Phase 18 - Account lifecycle and security hardening  (L)
1. Password change, forgot/reset (token by email via MailHog dev), optional email verification (A9).
2. Lockout (e.g. 5 failures/15 min) and confirm the gateway rate-limit policy is attached to `/auth/*` (A8); generic error text; audit log of sign-ins.
3. Session expiry UX (A4, U13): "session expired" toast/modal with returnUrl; cross-tab logout via the `storage` event (A5); shorter admin access token / role re-check (A6).
4. Refresh-token table cleanup job (expired/revoked rows).
5. **Token storage decision (F11, D5):** keep localStorage + strict CSP, **or** move to httpOnly `SameSite=Strict` cookies behind a small BFF/gateway route (recommended for production).
6. Security headers at the gateway: CSP, `X-Content-Type-Options`, `Referrer-Policy`, HSTS (when HTTPS), `frame-ancestors`.
7. Backend validation audit (Catalog, Basket, Identity) mirroring Ordering's; length limits everywhere; problem-details consistency.
8. Account deletion / data export (A10) if you want GDPR-style completeness.

### Phase 19 - Admin and operations  (M)
Dashboard (orders today, revenue, pending count, low-activity products); product table paging, search and bulk actions (M3); order filters and an admin order detail with history (M4, M5); duplicate-name warning (C10); deleting a product marks baskets (M2); CSV export; audit trail of admin actions (M7).

### Phase 20 - Production readiness  (L)
1. **Config:** runtime `config.json` for `apiBaseUrl` instead of baked `environment.ts`; separate dev/stage/prod compose; secrets via environment/Key Vault.
2. **Deploy:** HTTPS (reverse proxy + certs), IIS hosting guide (ASP.NET Core Module) *and* Docker/cloud guide; DB migration strategy (run migrations as a job, not at app start in prod).
3. **Observability:** health + readiness endpoints for every service, central log search (Seq/Loki), metrics (OpenTelemetry), error reporting (Sentry) in the SPA, correlation id surfaced in error toasts.
4. **Performance:** bundle under 450 kB initial, image optimisation (WebP/AVIF), HTTP caching headers, Lighthouse >= 90 on mobile.
5. **Build speed (F15):** Docker `--mount=type=cache` for NuGet, optional private NuGet mirror, parallelism limit, documented `dotnet restore` warm-up.
6. Optional: dark mode from the existing tokens (U7), PWA/offline shell (U11), i18n (en-IN, Hindi, Marathi) with ICU messages, SSR for SEO.

---

## 5. Cross-cutting test strategy
| Layer | Tooling | Covers |
|---|---|---|
| Frontend unit | Vitest (103 today) | Pipes, validators, components, services |
| Frontend E2E | Playwright | Happy path plus **failure paths**: wrong password, expired session, price changed, consumer failure, offline, 404 |
| Visual | Playwright screenshots at 4 widths, committed baselines | Responsive regressions |
| Accessibility | axe in every E2E route | WCAG AA |
| Backend unit | xunit + FluentAssertions | Domain rules (transitions, pricing, masking) |
| Backend integration | Testcontainers (Postgres, SQL Server, RabbitMQ) | Endpoints, ownership, migrations, consumers |
| Contract | Event schema tests | `BasketCheckoutEvent`, `OrderStatusChanged` |
| Security | Authorisation matrix test (every endpoint x role), dependency audit (`npm audit`, `dotnet list package --vulnerable`) | Access control |
| Load (light) | k6, 50 users browse + checkout | Search, checkout polling |

Each phase's scenarios in section 3 become named test cases (IDs in the test titles so coverage is traceable).

---

## 6. Decisions I need from you
| ID | Question | Recommended |
|---|---|---|
| D1 | Image storage: Docker volume on Catalog, or MinIO/S3? | Volume now, interface so S3 can be swapped in |
| D2 | Guest browsing exists; **guest basket** (merge on login)? | No: keep login required, but auto-add after login (B1) |
| D3 | Reverse geocoding: Nominatim (free) or Google Maps (paid, key)? | Nominatim via backend proxy |
| D4 | Real payment gateway (e.g. Razorpay test mode) or stay demo? | Stay demo; store only last 4 + brand |
| D5 | Tokens: localStorage + CSP, or httpOnly cookie + BFF? | Cookie + BFF before any real deployment |
| D6 | Inventory/stock: model it (blocks ordering when 0)? | Yes if you want it to feel real; adds a Catalog field + reservation |
| D7 | Shipping fee/GST on the summary? | Not yet; the README forbids invented data |
| D8 | Order cancellation window and who can cancel? | Customer until `Packed`; admin any time before `Shipped` |
| D9 | Email: MailHog in dev only, real SMTP later? | Yes |
| D10 | Target scope: portfolio demo, internal pilot, or public launch? | Decides how far Phases 18-20 go |

---

## 7. Recommended sequence and cut lines
```
 Phase 11  Quality gate  ----+
 Phase 12  Cart/checkout integrity (+ first backend tests)   <- "safe to demo"
 Phase 13  Images        ----+
 Phase 14  Address book  ----+
 Phase 17  Home + catalog scale (can run in parallel with 14)
 Phase 16  Orders & delivery tracking                          <- "feature complete"
 Phase 15  GPS (needs 14)
 Phase 18  Account/security
 Phase 19  Admin/ops
 Phase 20  Production readiness                                <- "launchable"
```
- **Portfolio-ready cut:** 11, 12, 13, 14, 16, 17 (about 4-5 weeks of focused work).
- **Pilot-ready:** add 15, 18, 19.
- **Launch-ready:** add 20 and decisions D4-D6.

## 8. Risks
| Risk | Mitigation |
|---|---|
| Phase 12 changes event contracts and the Orders schema | Versioned events, expand/contract migrations, tests first |
| Image upload is a classic attack surface | Magic-byte validation, size limits, no execution, separate content type headers, random names |
| Nominatim limits | Backend cache and rate limiter; manual entry always available |
| Docker builds are slow | Phase 11 item: cache mounts; develop frontend against a running stack |
| Scope creep from "all scenarios" | Each scenario has an ID and a phase; anything not listed is explicitly "later" |
| Demo data drift (my live re-pricing, test orders) | Provide a `reset-demo-data` script in Phase 11 |
