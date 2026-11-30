# EShop Angular Frontend — Implementation Plan

Industry-standard Angular SPA for the EShop Microservices backend. Built phase-by-phase;
each phase is built, run, and manually verified before moving to the next.

**Frontend talks only to the YARP Gateway** (`http://localhost:6004`), never directly to
Catalog/Basket/Ordering/Identity. CORS on the gateway is already configured for
`http://localhost:4200` / `https://localhost:4200` — verified working, no backend changes needed
to start.

---

## 1. Tech Stack & Decisions

| Decision | Choice | Why |
|---|---|---|
| Angular version | Latest stable (v18+) | Standalone components are the default; no NgModules |
| Components | Standalone only | Current Angular best practice; simpler DI, lazy-loading per route |
| State management | **Signals** for local/UI state + a small signal-backed service for shared state (current user, basket count) | The only genuinely shared state is "who's logged in" and "what's in the basket." NgRx's actions/reducers/effects ceremony has no payoff at this scale — would be pure resume-padding. Signals are the modern Angular-native answer. |
| Async data (HTTP) | RxJS via `HttpClient`, converted to signals at the component boundary (`toSignal()`) where convenient | RxJS is still the right tool for HTTP streams, `debounceTime` on search, retry logic. Signals are for state, not for every async operation. |
| Styling | Angular Material (M3, `azure-blue` preset) | Battle-tested, accessible, fast to build with. Angular Material 21's schematic uses Material 3 presets (`azure-blue`/`rose-red`/`magenta-violet`/`cyan-orange`) — the old M2 names like `indigo-pink` no longer exist. Theming is CSS-variable-based (`mat.theme()` mixin in `styles.scss`); no separate animations module needed for basic use. |
| Forms | Reactive Forms | Login/register/checkout all need validation; Reactive Forms is the standard for anything beyond a single field. |
| HTTP | `provideHttpClient(withInterceptors([...]))` (functional interceptors, not class-based) | Current Angular idiom. |
| Routing | Lazy-loaded standalone routes (`loadComponent`/`loadChildren`) per feature | Faster initial load, clean feature boundaries. |
| Testing | Vitest (Angular CLI 21's default unit test runner, replaces Jasmine/Karma) for unit tests, **one** Playwright/Cypress E2E happy-path test | Matches the backend's own testing philosophy in this project: meaningful coverage, not a coverage-percentage exercise. |

---

## 2. Backend Contract Reference (verified against actual code, not assumed)

All routes below go through the gateway with these prefixes:
`/catalog-service/*`, `/basket-service/*`, `/ordering-service/*`, `/auth-service/*`.

### Auth (`/auth-service/auth/*`) — public
```
POST /auth/register   { userName, email, password }        -> 201 AuthResponse
POST /auth/login      { userName, password }                -> 200 AuthResponse | 401
POST /auth/refresh    { refreshToken }                       -> 200 AuthResponse | 401
POST /auth/logout     { refreshToken }                       -> 204
```
`AuthResponse = { token, expiresAt, userName, roles: string[], refreshToken }`
Access token expiry: **15 minutes**. Refresh token expiry: **7 days**, single-use (rotated on
every refresh — the response always contains a *new* refresh token; discard the old one).

### Catalog (`/catalog-service/products*`) — GETs public, writes Admin-only
```
GET    /products?pageNumber=1&pageSize=10&category=&search=&sortBy=name|price&sortDirection=asc|desc
GET    /products/{id}
GET    /products/category/{category}
POST   /products     (Admin)
PUT    /products     (Admin)
DELETE /products/{id} (Admin)
```
Paged response: `{ products: { pageIndex, pageSize, count, data: Product[], totalPages } }`
`Product = { id, name, categories: string[], description, imageFile, price }`

### Basket (`/basket-service/basket*`) — all require auth, claims-derived identity
```
GET    /basket              -> 200 { cart: ShoppingCart }  (empty cart if none exists, never 404)
POST   /basket               { cart: { userName, items: [...] } }  -> 201
DELETE /basket               -> 200
POST   /basket/checkout       { basketCheckoutDto: {...} } -> 200 { isSuccess }
```
`userName`/`customerId` in the body are **ignored and overwritten server-side** from the JWT —
don't bother trying to set them from the client.
`ShoppingCartItem = { quantity, color, price, discountAmount, effectivePrice, productId, productName }`

### Ordering (`/ordering-service/orders*`) — auth required, ownership enforced
```
GET  /orders?pageIndex=0&pageSize=10      (Admin only — all orders)
GET  /orders/customer/{customerId}         (must be your own id, or Admin)
GET  /orders/{orderName}                   (filtered to your own orders)
POST /orders                                (manual path; normally checkout creates orders async via RabbitMQ)
PUT  /orders  / DELETE /orders/{id}         (Admin only)
```
`OrderDto` includes shipping/billing address, payment, `status` (enum int), and
`orderItems: [{ orderId, productId, quantity, price, productName }]`.

**Important:** checkout is asynchronous. `POST /basket/checkout` returns immediately; the order
appears a moment later via `GET /orders/{orderName}`. The UI needs a short poll or a "processing"
state after checkout — there is no synchronous order-created response.

---

## 3. Project Structure

```
frontend/eshop-angular/
├── src/app/
│   ├── core/
│   │   ├── auth/
│   │   │   ├── auth.service.ts          # signals: currentUser(), isAuthenticated(), roles()
│   │   │   ├── auth.models.ts
│   │   │   └── token-storage.service.ts # wraps localStorage access/refresh token read/write
│   │   ├── interceptors/
│   │   │   ├── auth.interceptor.ts      # attach Bearer token
│   │   │   ├── refresh.interceptor.ts   # on 401, try /auth/refresh once, replay request
│   │   │   └── error.interceptor.ts     # map ProblemDetails -> toast/snackbar
│   │   ├── guards/
│   │   │   ├── auth.guard.ts
│   │   │   └── admin.guard.ts
│   │   └── api/
│   │       └── api-config.ts            # gateway base URL from environment
│   ├── shared/
│   │   ├── models/                      # Product, ShoppingCart, OrderDto, PaginatedResult<T>, ProblemDetails
│   │   ├── components/                  # loading-spinner, error-banner, pagination-control, confirm-dialog
│   │   └── pipes/                       # currency already built into Angular; add only if needed
│   └── features/
│       ├── auth/                        # login, register pages
│       ├── catalog/                     # product-list, product-card, product-detail, category-filter
│       ├── basket/                      # basket-page, basket-item, basket.service (signal: itemCount)
│       ├── checkout/                    # checkout-form
│       ├── orders/                      # order-list, order-detail
│       └── admin/                       # product-admin, order-admin (Phase 9, optional)
├── environments/
│   ├── environment.ts                   # apiBaseUrl: http://localhost:6004
│   └── environment.production.ts
└── angular.json / package.json / tsconfig.json
```

---

## 4. Pages & User Flow

```
                    ┌─────────────┐
                    │  Home / PLP │  (Product List Page — public)
                    │  /products  │
                    └──────┬──────┘
                            │ click product
                            ▼
                    ┌─────────────┐
                    │Product Detail│ (public)
                    │/products/:id│
                    └──────┬──────┘
                            │ "Add to Basket" (prompts login if anonymous)
                            ▼
              ┌───────────────────────┐
              │  Login / Register     │ (if not authenticated)
              │  /login  /register    │
              └───────────┬───────────┘
                            ▼
                    ┌─────────────┐
                    │   Basket    │ /basket
                    │ (view/edit) │
                    └──────┬──────┘
                            │ "Checkout"
                            ▼
                    ┌─────────────┐
                    │  Checkout   │ /checkout
                    │ (address +  │
                    │  payment)   │
                    └──────┬──────┘
                            │ submit
                            ▼
                    ┌─────────────┐
                    │ Order Placed│ (processing state, then redirect)
                    └──────┬──────┘
                            ▼
                    ┌─────────────┐
                    │ Order List  │ /orders
                    │ Order Detail│ /orders/:orderName
                    └─────────────┘

   Admin (role=Admin only): /admin/products (CRUD), /admin/orders (view all, update status)
```

---

## 5. Phased Implementation

Each phase ends with a **Build & Verify** checklist you run yourself before moving on.

### Phase 0 — Project Setup
**Goal:** Angular CLI project scaffolded, connected to the gateway, nothing else.
- `ng new eshop-angular --standalone --routing --style=scss`
- Install Angular Material: `ng add @angular/material`
- Set up `environment.ts` with `apiBaseUrl: 'http://localhost:6004'`
- Create empty `core/`, `shared/`, `features/` folders
- One placeholder route, app shell renders

**Build & Verify:**
```powershell
cd frontend\eshop-angular
npm install
ng serve
```
Open `http://localhost:4200` — blank app shell loads, no console errors.

---

### Phase 1 — Core HTTP Architecture
**Goal:** Every future feature can call the gateway correctly, with errors handled consistently.
- `core/api/api-config.ts` — base URL injection token
- `core/interceptors/error.interceptor.ts` — catches `HttpErrorResponse`, maps ProblemDetails
  (`title`, `detail`, `status`) into a normalized `AppError`, shows a Material snackbar
- Register via `provideHttpClient(withInterceptors([errorInterceptor]))` in `app.config.ts`
- `shared/models/` — `ProblemDetails`, `PaginatedResult<T>`

**Build & Verify:**
- Temporarily call `GET /catalog-service/products` from a throwaway component
- Confirm data renders; kill the gateway and confirm the error interceptor shows a snackbar instead of a blank crash

---

### Phase 2 — Catalog (Public, No Auth)
**Goal:** Product list + detail page, fully working with **no login required** — the fastest path to a visibly working app.
- `features/catalog/product-list/` — grid of `ProductCardComponent`, pagination control, category filter dropdown, search box (debounced via RxJS `debounceTime(300)`)
- `features/catalog/product-detail/`
- `CatalogService`: `getProducts(params)`, `getProductById(id)`, `getProductsByCategory(category)`
- Route: `/products` (default/home redirect here), `/products/:id`

**Build & Verify:**
```powershell
ng serve
```
- Visit `/products` — real seeded products render (IPhone X, Samsung 10, etc.)
- Change page, category filter, search — confirm each updates the grid and the URL query params
- Click a product — detail page loads by id
- `curl http://localhost:6004/catalog-service/products` from cmd should match what the UI shows

---

### Phase 3 — Authentication
**Goal:** Login, register, and token storage — including the refresh-token flow.
- `core/auth/token-storage.service.ts` — stores `{ accessToken, accessTokenExpiresAt, refreshToken }` in `localStorage` (see §6 for the security tradeoff and upgrade path)
- `core/auth/auth.service.ts` — signals: `currentUser = signal<User|null>(null)`, `isAuthenticated = computed(...)`, methods `login()`, `register()`, `logout()`, `refresh()`
- `core/interceptors/auth.interceptor.ts` — attaches `Authorization: Bearer <token>` to every request targeting the gateway
- `core/interceptors/refresh.interceptor.ts` — on a `401`, calls `/auth/refresh` **once**, retries the original request with the new token; on a second failure, forces logout + redirect to `/login`
- `features/auth/login/`, `features/auth/register/` — Reactive Forms with validation matching the backend's rules (username ≥3 chars, password ≥6 chars, valid email)
- `core/guards/auth.guard.ts` — redirects to `/login` if `isAuthenticated()` is false, preserving the attempted URL for post-login redirect

**Build & Verify:**
- Log in as `vikas` / `Customer@123` — confirm the token is stored and a protected call (e.g. basket) succeeds
- Manually corrupt/expire the stored access token in devtools, make a request, confirm the refresh interceptor silently gets a new one (check Network tab: 401 → `/auth/refresh` → retried request succeeds)
- Log out — confirm `/auth/logout` is called and the stored tokens are cleared
- Try visiting `/basket` while logged out — redirected to `/login`

---

### Phase 4 — Basket
**Goal:** View, add to, and clear the basket; basket item count visible in the header.
- `features/basket/basket.service.ts` — signal `itemCount = signal(0)`, methods `getBasket()`, `addItem()`, `removeItem()`, `clearBasket()`. **Note:** the backend only supports whole-cart replace (`POST /basket` sends the entire cart) — "add one item" in the UI means: fetch current cart, append/update the item client-side, `POST` the whole thing back.
- `features/basket/basket-page/` — list of `BasketItemComponent`, quantity adjust, remove, running total (`effectivePrice * quantity` per line, already computed server-side)
- Header component shows `basketService.itemCount()` as a badge

**Build & Verify:**
- Add a product from the product detail page, confirm the header badge updates
- Reload the page — confirm `GET /basket` repopulates the cart (and returns an **empty** cart, not an error, for a brand-new user — this was fixed server-side specifically for this)
- Remove an item, clear the basket — confirm both work

---

### Phase 5 — Checkout
**Goal:** Submit the basket as an order.
- `features/checkout/checkout-form/` — Reactive Form for shipping/billing address + payment (card fields — **client-side only, this is a demo, do not build real payment processing**)
- On submit: `POST /basket/checkout`, then show a "processing your order" state, then poll `GET /orders/{orderName}` (a few retries with a short delay — checkout is async via RabbitMQ) until the order appears, then redirect to the order detail page
- Handle the empty-basket case (400) and the "already checked out" case gracefully

**Build & Verify:**
- Add 2 different products, checkout, confirm the polling resolves and lands on the new order's detail page
- Confirm the basket is empty afterward
- Try checking out an empty basket — see the 400 surfaced as a friendly message, not a crash

---

### Phase 6 — Orders
**Goal:** Order history and detail view.
- `features/orders/order-list/` — calls `GET /orders/{orderName}` using the logged-in user's own username as `orderName` isn't quite right — **use `GET /orders/customer/{customerId}`** (the customer-scoped endpoint) with the current user's id from the JWT `sub` claim, since that's the actual "my orders" endpoint
- `features/orders/order-detail/`

**Build & Verify:**
- View order history for `vikas` — confirm the seeded `ORD_1` order appears with correct items/prices
- Confirm `piyush`'s token cannot see `vikas`'s orders (should get an empty list or 403 depending on endpoint — verified server-side behavior: filtered/empty, not an error)

---

### Phase 7 — Admin (Optional, Time-Permitting)
**Goal:** Demonstrate role-based UI, not build a full back-office.
- `core/guards/admin.guard.ts` — requires `roles().includes('Admin')`
- `features/admin/product-admin/` — simple table + create/edit form calling the Admin-only Catalog write endpoints
- `features/admin/order-admin/` — `GET /orders` (all), basic status update via `PUT /orders`

**Build & Verify:**
- Log in as `micheal` / `Admin@12345`, confirm `/admin/products` is reachable and CRUD works
- Log in as `vikas`, confirm `/admin/products` redirects away (guard works)

---

### Phase 8 — Polish
- Loading skeletons/spinners on every async boundary (`shared/components/loading-spinner`)
- Empty states ("no products found", "your basket is empty")
- Toast notifications for success/error (checkout succeeded, item added, etc.)
- Responsive layout pass (mobile breakpoint for the product grid and basket)
- 404 page, generic error boundary

**Build & Verify:** manual click-through of every flow above with devtools network throttling on "Slow 3G" to confirm loading states actually show.

---

### Phase 9 — Testing
- Unit tests for `AuthService`, `BasketService`, `CatalogService` (mock `HttpClient`)
- One Playwright/Cypress E2E: anonymous browse → login → add to basket → checkout → see order

**Build & Verify:**
```powershell
ng test
npx playwright test   # or cypress run
```

---

## 6. Security Note: Refresh Token Storage

The backend now issues a rotating refresh token (7-day expiry, single-use, revoked on logout).
Two options for storing it client-side:

| Option | Where | Tradeoff |
|---|---|---|
| **A — Simple (recommended to start)** | `localStorage` | Works with zero backend changes (current setup). Vulnerable to XSS reading the token. Acceptable for a demo/portfolio project as long as you don't render unsanitized user HTML anywhere. |
| **B — Hardened (future step)** | httpOnly cookie, set by Identity.Api on login | Immune to XSS token theft. Requires the backend to set `Set-Cookie` instead of returning the token in the JSON body, `withCredentials: true` on the Angular HttpClient, and CORS configured for credentialed requests (currently `AllowAnyHeader/AllowAnyMethod` with explicit origins — compatible, just needs `AllowCredentials()` added). **Not implemented yet** — flagged as a deliberate future hardening step, not done now to avoid scope creep on the current auth work. |

Start with Option A. It's a known, documented tradeoff — not an oversight.

---

## 7. Docker Verification Commands (run these yourself)

```powershell
# From src/
cd C:\Users\miche\Downloads\EShopMicroservices\EShopMicroservices\src

# Bring up the whole backend stack
docker compose up -d --build

# Check everything is healthy
docker ps

# Watch logs for a specific service while testing from Angular
docker logs -f src-catalog.api-1
docker logs -f src-basket.api-1
docker logs -f src-ordering.api-1
docker logs -f src-identity.api-1
docker logs -f src-yarpapigateway-1

# Quick health checks
curl http://localhost:6000/health
curl http://localhost:6001/health
curl http://localhost:6003/health
curl http://localhost:6005/health

# Test the new refresh-token flow directly (before wiring Angular to it)
curl -X POST http://localhost:6004/auth-service/auth/login -H "Content-Type: application/json" -d "{\"userName\":\"vikas\",\"password\":\"Customer@123\"}"
# copy the refreshToken from the response, then:
curl -X POST http://localhost:6004/auth-service/auth/refresh -H "Content-Type: application/json" -d "{\"refreshToken\":\"<paste>\"}"
curl -X POST http://localhost:6004/auth-service/auth/logout -H "Content-Type: application/json" -d "{\"refreshToken\":\"<paste new one>\"}"

# Test the basket empty-cart fix (should be 200, not 404, for a user with no basket)
curl http://localhost:6004/basket-service/basket -H "Authorization: Bearer <access token>"

# Stop everything (keeps volumes/data)
docker compose stop

# Full teardown including volumes (only if you want a clean slate)
docker compose down -v
```

---

## 8. What This Plan Deliberately Excludes

- NgRx / any global state library — not justified at this app's complexity
- Server-side rendering (Angular Universal) — no SEO requirement stated
- Micro-frontends — one Angular app is correct for one gateway
- Real payment processing, email, inventory — out of scope for the whole project, not just the frontend
- httpOnly-cookie refresh tokens on day one — documented as a deliberate future step (§6)
