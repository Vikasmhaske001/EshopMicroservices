import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  catchError,
  concat,
  defer,
  first,
  map,
  Observable,
  of,
  switchMap,
  throwError,
  timeout,
  TimeoutError,
  timer,
} from 'rxjs';

import { API_BASE_URL } from '@core/http/api-config';
import { AppError } from '@core/models/app-error.model';
import { Order } from '@core/models/order.model';
import { BasketService } from '@core/services/basket.service';
import { OrdersService } from '@core/services/orders.service';

/** The address and payment fields the shopper types in. Nothing here talks to a real payment
 *  processor - see docs/ANGULAR_IMPLEMENTATION_PLAN.md Phase 5. */
export interface CheckoutDetails {
  firstName: string;
  lastName: string;
  emailAddress: string;
  addressLine: string;
  country: string;
  state: string;
  zipCode: string;
  cardName: string;
  cardNumber: string;
  expiration: string;
  cvv: string;
}

/** What placeOrder() reports while it runs: the order is created asynchronously, so there is a
 *  "confirming" stage between the checkout call succeeding and the order existing. */
export type CheckoutProgress = { stage: 'confirming' } | { stage: 'placed'; order: Order };

interface BasketCheckoutRequest extends CheckoutDetails {
  userName: string;
  customerId: string;
  totalPrice: number;
  paymentMethod: number;
}

// The server fills user name and customer id from the access token.
const EMPTY_GUID = '00000000-0000-0000-0000-000000000000';
const PAYMENT_METHOD_CREDIT_CARD = 1;
const POLL_INTERVAL_MS = 1500;
const POLL_TIMEOUT_MS = 20000;
const ALREADY_CHECKED_OUT = 'ALREADY_CHECKED_OUT';

@Injectable({ providedIn: 'root' })
export class CheckoutService {
  private readonly http = inject(HttpClient);
  private readonly basketService = inject(BasketService);
  private readonly ordersService = inject(OrdersService);
  private readonly checkoutUrl = `${inject(API_BASE_URL)}/basket-service/basket/checkout`;

  /** Checks the basket out and waits for Ordering to create the order.
   *
   *  Checkout is fire-and-forget over RabbitMQ: the response says only that the basket was
   *  accepted. So: remember the customer's existing order ids, check out, then poll until an
   *  order id appears that wasn't there before. */
  placeOrder(customerId: string, details: CheckoutDetails, totalPrice: number): Observable<CheckoutProgress> {
    const request: BasketCheckoutRequest = {
      ...details,
      userName: '',
      customerId: EMPTY_GUID,
      totalPrice,
      paymentMethod: PAYMENT_METHOD_CREDIT_CARD,
    };

    return this.ordersService.getOrdersByCustomer(customerId).pipe(
      map((orders) => new Set(orders.map((order) => order.id))),
      switchMap((existingIds) =>
        this.http.post<{ isSuccess: boolean }>(this.checkoutUrl, { basketCheckoutDto: request }).pipe(
          switchMap((result) => {
            if (!result.isSuccess) {
              return throwError(() => new Error(ALREADY_CHECKED_OUT));
            }

            // The server deleted the basket on checkout: reload so the header badge drops to zero.
            this.basketService.loadBasket().subscribe({ error: () => {} });

            return concat(
              of<CheckoutProgress>({ stage: 'confirming' }),
              defer(() => this.waitForNewOrder(customerId, existingIds)).pipe(
                map((order): CheckoutProgress => ({ stage: 'placed', order }))
              )
            );
          })
        )
      )
    );
  }

  /** Turns any placeOrder() failure into a message for the shopper. */
  describeError(error: unknown): string {
    if (error instanceof Error && error.message === ALREADY_CHECKED_OUT) {
      return 'This basket was already checked out. Refresh your basket and try again.';
    }
    if (error instanceof TimeoutError) {
      return "Your order is taking longer than expected. It's likely still processing - check My Orders shortly.";
    }
    const appError = error as AppError;
    return appError.detail ?? appError.title ?? 'Something went wrong placing your order.';
  }

  private waitForNewOrder(customerId: string, existingIds: Set<string>): Observable<Order> {
    return timer(0, POLL_INTERVAL_MS).pipe(
      // One failed attempt (a brief network blip) just counts as "not there yet"; the timeout
      // below is the real limit.
      switchMap(() => this.ordersService.getOrdersByCustomer(customerId).pipe(catchError(() => of([] as Order[])))),
      map((orders) => orders.find((order) => !existingIds.has(order.id))),
      first((order): order is Order => order !== undefined),
      timeout(POLL_TIMEOUT_MS)
    );
  }
}
