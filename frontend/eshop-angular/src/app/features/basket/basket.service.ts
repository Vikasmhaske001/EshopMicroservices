import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Observable, finalize, map, of, shareReplay, switchMap, tap } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api-config';
import { AuthService } from '../../core/auth/auth.service';
import { Product } from '../../shared/models/product.model';
import { ShoppingCart, ShoppingCartItem } from '../../shared/models/shopping-cart.model';

const EMPTY_CART: ShoppingCart = { userName: '', items: [], totalPrice: 0, checkoutEventId: null };
const GUEST_CART_KEY = 'eshop.guestCart';

/** The basket works for everyone: a signed-in shopper's basket lives in Basket.API, an anonymous
 *  visitor's lives in localStorage. Signing in (which checkout requires) merges the guest basket
 *  into the server one, so a visitor can browse and fill a basket without an account. */
@Injectable({ providedIn: 'root' })
export class BasketService {
  private readonly http = inject(HttpClient);
  private readonly authService = inject(AuthService);
  private readonly basketUrl = `${inject(API_BASE_URL)}/basket-service/basket`;

  private readonly cartSignal = signal<ShoppingCart | null>(null);
  readonly cart = this.cartSignal.asReadonly();
  readonly itemCount = computed(
    () => this.cartSignal()?.items.reduce((sum, item) => sum + item.quantity, 0) ?? 0
  );

  /** Shared so concurrent loadBasket() calls right after login merge the guest basket only once. */
  private mergeInFlight: Observable<ShoppingCart> | null = null;

  constructor() {
    // Keep the header badge correct across login/logout without every component having to
    // remember to load or clear the basket itself.
    effect(() => {
      this.authService.isAuthenticated();
      this.loadBasket().subscribe({ error: () => {} });
    });
  }

  loadBasket(): Observable<ShoppingCart> {
    if (!this.authService.isAuthenticated()) {
      const cart = this.readGuestCart();
      this.cartSignal.set(cart);
      return of(cart);
    }

    if (this.readGuestCart().items.length > 0) {
      return this.mergeGuestCart();
    }

    return this.fetchServerCart();
  }

  addItem(product: Product, quantity = 1): Observable<ShoppingCart> {
    return this.mutateCart((cart) => {
      const existing = cart.items.find((item) => item.productId === product.id);
      if (existing) {
        existing.quantity += quantity;
      } else {
        cart.items.push(newItem(product.id, product.name, product.price, quantity));
      }
    });
  }

  updateQuantity(productId: string, quantity: number): Observable<ShoppingCart> {
    if (quantity < 1) {
      return this.removeItem(productId);
    }

    return this.mutateCart((cart) => {
      const item = cart.items.find((i) => i.productId === productId);
      if (item) {
        item.quantity = quantity;
      }
    });
  }

  removeItem(productId: string): Observable<ShoppingCart> {
    return this.mutateCart((cart) => {
      cart.items = cart.items.filter((item) => item.productId !== productId);
    });
  }

  clearBasket(): Observable<void> {
    if (!this.authService.isAuthenticated()) {
      localStorage.removeItem(GUEST_CART_KEY);
      this.cartSignal.set(EMPTY_CART);
      return of(void 0);
    }

    return this.http.delete<{ isSuccess: boolean }>(this.basketUrl).pipe(
      map(() => void 0),
      tap(() => this.cartSignal.set(EMPTY_CART))
    );
  }

  /** Always re-reads the current cart before mutating it, rather than trusting whatever is already
   *  in cartSignal - POST /basket replaces the whole cart, so mutating from stale or absent local
   *  state would silently wipe out items the server still has. */
  private mutateCart(mutate: (cart: ShoppingCart) => void): Observable<ShoppingCart> {
    if (!this.authService.isAuthenticated()) {
      const draft = this.readGuestCart();
      mutate(draft);
      const saved = this.writeGuestCart(draft);
      return of(saved);
    }

    return this.loadBasket().pipe(
      switchMap((cart) => {
        const draft: ShoppingCart = { ...cart, items: cart.items.map((item) => ({ ...item })) };
        mutate(draft);
        return this.http.post<{ userName: string }>(this.basketUrl, { cart: draft });
      }),
      switchMap(() => this.fetchServerCart())
    );
  }

  private fetchServerCart(): Observable<ShoppingCart> {
    return this.http.get<{ cart: ShoppingCart }>(this.basketUrl).pipe(
      map((res) => res.cart),
      tap((cart) => this.cartSignal.set(cart))
    );
  }

  /** Adds the guest basket's lines to the signed-in user's server basket, then forgets it. */
  private mergeGuestCart(): Observable<ShoppingCart> {
    if (this.mergeInFlight) {
      return this.mergeInFlight;
    }

    const guest = this.readGuestCart();
    this.mergeInFlight = this.http.get<{ cart: ShoppingCart }>(this.basketUrl).pipe(
      switchMap(({ cart }) => {
        const draft: ShoppingCart = { ...cart, items: cart.items.map((item) => ({ ...item })) };
        for (const guestItem of guest.items) {
          const existing = draft.items.find((item) => item.productId === guestItem.productId);
          if (existing) {
            existing.quantity += guestItem.quantity;
          } else {
            draft.items.push({ ...guestItem });
          }
        }
        return this.http.post<{ userName: string }>(this.basketUrl, { cart: draft });
      }),
      tap(() => localStorage.removeItem(GUEST_CART_KEY)),
      switchMap(() => this.fetchServerCart()),
      finalize(() => (this.mergeInFlight = null)),
      shareReplay(1)
    );
    return this.mergeInFlight;
  }

  private readGuestCart(): ShoppingCart {
    try {
      const raw = localStorage.getItem(GUEST_CART_KEY);
      const items = raw ? (JSON.parse(raw) as ShoppingCartItem[]) : [];
      return withTotal(Array.isArray(items) ? items : []);
    } catch {
      return withTotal([]);
    }
  }

  private writeGuestCart(cart: ShoppingCart): ShoppingCart {
    const saved = withTotal(cart.items);
    if (saved.items.length === 0) {
      localStorage.removeItem(GUEST_CART_KEY);
    } else {
      localStorage.setItem(GUEST_CART_KEY, JSON.stringify(saved.items));
    }
    this.cartSignal.set(saved);
    return saved;
  }
}

function newItem(productId: string, productName: string, price: number, quantity: number): ShoppingCartItem {
  return {
    quantity,
    price,
    discountAmount: 0, // recalculated server-side from Discount.Grpc once the basket is stored
    effectivePrice: price,
    productId,
    productName,
  };
}

/** A guest basket has no server to price it, so its total is list price; discounts appear once
 *  the shopper signs in and the basket is stored server-side. */
function withTotal(items: ShoppingCartItem[]): ShoppingCart {
  const totalPrice = items.reduce((sum, item) => sum + item.effectivePrice * item.quantity, 0);
  return { ...EMPTY_CART, items, totalPrice };
}
