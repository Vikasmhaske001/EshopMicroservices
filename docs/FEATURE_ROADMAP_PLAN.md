> **Superseded** by `PENDING_WORK_PLAN.md` (2026-10-11), which re-checks every item against the current code.

# EShop - Remaining Features: Gap Analysis & Implementation Plan

Baseline: Angular 21 storefront (Phases 0-9 done) + .NET 8 microservices. Findings below come from the code as of commit `ab11272`.

## 1. Gap analysis

| # | Feature | Status | What exists today | What is missing |
|---|---|---|---|---|
| 1 | Gen-Z industry UI | Partial | Material 3 `azure-blue` default theme, Roboto, working layouts | No brand identity, no custom palette/typography, no motion, no dark mode, no skeleton loaders, default-looking cards/header |
| 2 | Pop-up messages | Partial | Snackbars in 5 places (error interceptor, order admin, product admin/detail, access denied); `ConfirmDialog` | No single notification service, inconsistent success feedback (login, register, add-to-basket, checkout, address save), no typed toast styles (success/error/info) |
| 3 | Validations | Partial | Basic `required`/`email`/`minLength`; card/expiry/CVV patterns; Ordering API has full FluentValidation (added in `d645027`) | Zip/phone/name patterns, password strength, max lengths on FE; no async checks (username taken); other services' validators not audited; no shared error-message map |
| 4 | Save addresses + user info (Flipkart-style) | Missing | Checkout re-types the address every time | `ApplicationUser` is empty (no name/phone); no address book anywhere (backend or UI); no profile edit |
| 5 | GPS support | Missing | - | Nothing: no geolocation, no reverse geocoding, no coordinates stored |
| 6 | Delivery status | Missing | - | No delivery concept at all |
| 7 | Order status | Partial | `OrderStatus` = Draft / Pending / Completed / Cancelled; admin dropdown | No lifecycle (Confirmed, Packed, Shipped...), no status history/timestamps, no customer-visible timeline, no cancel-by-customer |
| 8 | Login UI + home screen | Partial | Plain Material login/register forms; `/` redirects straight to the product grid | No landing/home page (hero, categories, featured), login/register not designed |
| 9 | Multiple pagination | Partial | One `PaginationControl` (prev/next only) on catalog + admin orders | No numbered pages, page-size selector, infinite scroll; no pagination on My Orders; categories derived from the first 50 products only; search/filter/sort not server-driven |
| 10 | Product images | Missing | `ImageFile` string ("product-1.png") on `Product`; every card shows a placeholder icon | No upload endpoint, no storage, no serving route through the gateway, admin only types a filename |
| 11 | Dollar to rupee | Missing | 13 `| currency` usages, defaulting to USD | Central formatter, INR/en-IN grouping (1,00,000), seed prices on a rupee scale |

## 2. Decisions needed before building (recommended defaults in bold)

1. **Image storage:** **files on a Docker volume served by Catalog.Api** (simple, no new infra) vs MinIO/S3 (production-grade, more setup).
2. **Where the address book lives:** **Identity service** (new `UserProfile` + `UserAddress` tables in IdentityDb; no new service) vs a new Profile microservice.
3. **GPS reverse geocoding:** **browser Geolocation API + OpenStreetMap Nominatim** (free, no key, rate-limited) vs Google Maps (paid, needs key).
4. **Rupee:** **display-only change plus re-seeded rupee-scale prices** (e.g. iPhone X = Rs 79,999) vs real currency conversion (not needed).
5. **"Multiple pagination" interpretation:** **numbered pages + page-size selector + jump on tables and lists, infinite scroll on the storefront grid** - correct me if you meant something else.
6. **Delivery tracking:** **status lifecycle with timestamps and an estimated-delivery date, updated by admin** (no courier integration, no live map) vs real courier API.

## 3. Phased implementation plan

Order is chosen so each phase builds on the previous one. Every phase ends with: build + tests green, live browser check against the Docker stack, report, no commit until you say so.

### Phase 10 - Foundations: rupee, notifications, validation kit (items 11, 2, 3 partly)
- `shared/utils/currency` + `InrPipe` (`en-IN`, no decimals when whole); replace all 13 `currency` pipes.
- Re-seed Catalog prices to rupee scale (change `CatalogInitialData`, document that existing DBs need a reset or an admin edit).
- `NotificationService` wrapping `MatSnackBar` with success/error/info/warning variants and consistent duration, icon, colour; migrate the 5 existing call sites; add feedback for login, register, add-to-basket, checkout placed, profile saved.
- `shared/validators` (zip, phone, name, strong password, whitespace-only) + `FormErrorPipe`/`<app-field-error>` so every form shows the same messages.
- Tests: pipe, notification service, validators.

### Phase 11 - Product images (item 10)
- Backend: `POST /products/{id}/image` (multipart, size/type limits, GUID filenames), store under a Docker volume, serve via `UseStaticFiles` at `/images`; add `/catalog-service/images/**` already covered by the existing gateway route.
- Store the final path in `ImageFile`; seed placeholder images (7 files) so the grid is never empty.
- Admin product form: file picker with preview and drag-drop.
- Frontend `ProductImage` component: `<img>` with `loading="lazy"`, `srcset`, blur/skeleton while loading, fallback icon on error; used by card, detail, basket, order lines.
- Tests: upload validation (backend), component fallback (frontend).

### Phase 12 - Gen-Z design system + home + login (items 1, 8)
- Design tokens in `styles.scss`: custom brand palette (bold primary + accent gradient), rounded 16-24px shapes, display font (e.g. Poppins/Plus Jakarta Sans) + Inter body, spacing/elevation scale, light + dark theme with a toggle (persisted).
- Components: redesigned header (search bar, cart badge, user menu), product card (hover lift, quick add, wishlist-style heart placeholder, discount badge), skeleton loaders, empty states with illustrations, page transitions.
- Home page (`/`): hero banner, category chips/tiles, "trending" and "new arrivals" rails, footer. Product grid moves to `/products`.
- Login/register: split-screen layout with brand artwork, password show/hide, inline validation, social-style button placeholders (disabled).
- Mobile-first, check at 375 / 768 / 1280, keyboard + contrast (WCAG AA).

### Phase 13 - Profile and address book (items 4, 3)
- Backend (Identity): `UserProfile` (full name, phone, DOB optional), `UserAddress` (label Home/Work/Other, name, phone, line1/2, landmark, city, state, pincode, country, `IsDefault`, lat/lng nullable). Migration, endpoints `GET/PUT /profile`, `GET/POST/PUT/DELETE /addresses`, `PUT /addresses/{id}/default`; FluentValidation (Indian 6-digit pincode, 10-digit mobile), per-user limit (e.g. 10), ownership checks.
- Frontend: `/account` with tabs Profile | Addresses; add/edit dialog, set default, delete with confirm.
- Checkout: address picker (radio cards, default preselected, "Add new address" inline); stop re-typing; save-this-address checkbox.
- Tests: ownership (user A cannot read user B), default-address uniqueness, validators.

### Phase 14 - GPS support (item 5)
- "Use my current location" button in the address form: `navigator.geolocation` with permission-denied/timeout handling and clear messaging (HTTPS/localhost only).
- Reverse-geocode via Nominatim through a small Identity/Catalog-side proxy endpoint (avoids exposing client IP and lets us cache + set the required User-Agent and rate limit); prefill pincode/city/state/line1; user can edit.
- Store lat/lng on the address; show a static map preview (Leaflet + OSM tiles) with a draggable pin to fine-tune.
- Tests: mock geolocation success/denied/timeout.

### Phase 15 - Order status + delivery tracking (items 6, 7)
- Domain: extend `OrderStatus` (Pending, Confirmed, Packed, Shipped, OutForDelivery, Delivered, Cancelled, Returned); new `OrderStatusHistory` (status, timestamp, note, changedBy); `EstimatedDeliveryDate`; transition rules enforced in the domain (no Delivered to Pending, cancel only before Shipped). EF migration + data migration mapping old `Completed` to `Delivered`.
- API: `PUT /orders/{id}/status` (Admin), `POST /orders/{id}/cancel` (owner), `GET /orders/{id}/tracking`, plus a customer-scoped `GET /orders/my/{id}` (today there is no customer get-by-id).
- Publish `OrderStatusChangedEvent` on RabbitMQ (hook for emails/push later).
- Frontend: order detail with a vertical tracking timeline (icons, timestamps, ETA), status chips on My Orders, cancel button with confirm, admin screen with allowed-next-status dropdown + optional note.
- Tests: transition matrix (every allowed/blocked pair), history written on each change, owner-only cancel.

### Phase 16 - Pagination and catalog browsing (item 9)
- Replace `PaginationControl` with a richer control: numbered pages with ellipsis, first/last, page-size selector (12/24/48), "go to page".
- Storefront grid: infinite scroll (IntersectionObserver) with a "Load more" fallback and scroll restoration; URL keeps page/filters.
- Backend: server-side search, category filter, sort and price-range on `GET /products`; a `GET /products/categories` endpoint (removes the "sample first 50" workaround).
- Add pagination to My Orders and Admin Products.
- Tests: page-window logic, query-param round trip.

### Phase 17 - Hardening and release
- Validation audit of Catalog, Basket, Identity (mirror what Ordering got); Basket `Price` must be taken from Catalog server-side (known gap).
- E2E: login, add to basket, address picker checkout, order tracking, admin status change, access denied.
- Accessibility pass, Lighthouse (target 90+), bundle budget check, README with run/deploy steps.

## 4. Size and risk

| Phase | Effort | Main risk |
|---|---|---|
| 10 | S | Existing DB prices need re-seed |
| 11 | M | Docker volume permissions; file upload security |
| 12 | L | Subjective design - review a first screen before building all pages |
| 13 | M | New Identity migration; ownership bugs |
| 14 | M | Nominatim usage policy/rate limits; geolocation needs HTTPS outside localhost |
| 15 | L | Domain + data migration of existing orders; event consumers |
| 16 | M | Backend query changes in Marten |
| 17 | M | - |

Suggested order to see visible results fast: 10 then 11 then 12, then the data features 13, 14, 15, 16.
