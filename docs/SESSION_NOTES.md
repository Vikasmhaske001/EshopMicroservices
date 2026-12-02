# EShop - Session Notes (as of 2026-12-02)

A short record of where the project stands, so work can resume without re-reading the whole history.

## Project
- **Backend:** .NET 8 microservices in `src/`: Catalog (Marten/Postgres), Basket (Marten + Redis + gRPC discount), Discount.Grpc, Ordering (EF Core/SQL Server, MassTransit/RabbitMQ), Identity (JWT + rotating refresh tokens), YARP gateway on `localhost:6004`.
- **Frontend:** Angular 21 in `frontend/eshop-angular/`, "Mango & Grape" design (see `src/design_handoff_eshop_redesign/`).
- **Run it:** `docker compose up -d --build` from `src/`, then `npm start` in `frontend/eshop-angular`. Demo logins are in `Identity.Api/Data/IdentitySeeder.cs`.
- **Tests:** 111 Angular unit tests, 1 Playwright E2E (`npm run e2e`, needs the Docker stack). There are no backend tests and no CI.

## Git
| Item | Value |
|---|---|
| Default branch | `master` (renamed from `Vikas_Microservices_27_06`) |
| Also exists | `main` (PR #4 was merged here; files identical to `master`, history differs) |
| Working branch | `Vikas_Microservices_30_11` |
| Merged PRs | #1, #2, #3 (older branches), #4 into `main`, #5 into `master` |
| Rule | PRs go into `master`. No commit or push unless asked. |

Usual flow, from the repository root:
`git status` > `git add <files>` > `git commit -m "..."` > `git push` > `gh pr create --base master --head <branch>` > `gh pr merge --merge` > `git pull origin master`

## What is done
- Angular phases 0-10, the full redesign, product photos (served by Catalog.Api, credits in `Catalog.Api/wwwroot/images/products/ATTRIBUTION.md`), rupee pricing, shared validation, pop-up messages.
- Backend fixes: PIN code column and validators, ownership checks on order endpoints, coupon amounts rescaled (migration `RescaleCouponsToRupees`).
- `//` comments removed from the code (they are still in Git history).

## Current focus: simplify first, understand fully, no new phases
Walking the Basket API from the inside out:

| Step | Area | Status |
|---|---|---|
| 1 | `Models/` (ShoppingCart, ShoppingCartItem) | Done and pushed. A PR into `master` is still to be raised. Not yet tested in Docker |
| 2 | `Data/`, `Exceptions/` | Next |
| 3 | `GetBasket/` | |
| 4 | `DeleteBasket/` | |
| 5 | `StoreBasket/` | |
| 6 | `Dtos/`, `CheckoutBasket/` | |
| 7 | `GlobalUsing.cs`, `Program.cs` | |
| 8 | `appsettings*.json` | |
| 9 | `launchSettings.json`, `Dockerfile`, compose | |

Rules: one step at a time; behaviour must not change (routes and JSON shapes are used by Angular and Ordering); build and test after each step.

Candidates already noticed:
- `CheckoutBasketHandler`: `if (basket == null)` can never be true, because `GetBasket` throws when the basket is missing.
- `CheckoutBasketEndpoints` documents a 201 response but returns 200.
- `StoreBasketHandler.DeductDiscount` only assigns the discount, so the name misleads.
- Leftover `Dockerfile.original` and `Dockerfile1.original` in Basket.API.
- The Basket Dockerfile doesn't copy the Messaging project file before restore.
- `Program.cs` has an unused `using`, and its gRPC client accepts any certificate.

## Known problems (not fixed)
1. Basket trusts the price sent by the browser (price tampering).
2. Card number and CVV are stored with orders.
3. The basket is deleted when the checkout message is published; if Ordering then fails, the customer has neither a basket nor an order.
4. `POST /basket` accepts `CheckoutEventId` from the client.
5. Tokens are kept in localStorage; no CSP headers.
6. Phone-width layouts and hover/focus states were never visually verified.

## Later (after the simplification)
See `PENDING_WORK_PLAN.md` for Phases 11-20 and 10 decisions needed. Recommended first: Phase 12 (checkout integrity), then 11 (quality gate: CI, lint, accessibility, mobile).
