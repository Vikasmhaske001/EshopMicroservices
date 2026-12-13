import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TimeoutError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { API_BASE_URL } from '@core/http/api-config';
import { Order } from '@core/models/order.model';

import { CheckoutDetails, CheckoutProgress, CheckoutService } from './checkout.service';

const API_BASE = 'http://test-api';
const CHECKOUT_URL = `${API_BASE}/basket-service/basket/checkout`;
const ORDERS_URL = `${API_BASE}/ordering-service/orders/customer/customer-1`;
const BASKET_URL = `${API_BASE}/basket-service/basket`;

const DETAILS: CheckoutDetails = {
  firstName: 'Asha',
  lastName: 'Rao',
  emailAddress: 'asha@example.test',
  addressLine: '1 Main Road',
  country: 'India',
  state: 'Karnataka',
  zipCode: '560001',
  cardName: 'Asha Rao',
  cardNumber: '4111111111111111',
  expiration: '12/30',
  cvv: '123',
};

const order = (id: string) => ({ id }) as Order;

describe('CheckoutService', () => {
  let service: CheckoutService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: API_BASE },
        { provide: AuthService, useValue: { isAuthenticated: signal(true) } },
      ],
    });
    service = TestBed.inject(CheckoutService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    // The BasketService the checkout reloads may have its own load pending; it isn't under test.
    http.match(BASKET_URL).forEach((req) => req.flush({ cart: { items: [] } }));
    http.verify();
  });

  it('placeOrder() checks out, then reports the order that was not there before', () => {
    vi.useFakeTimers();
    const progress: CheckoutProgress[] = [];
    service.placeOrder('customer-1', DETAILS, 500).subscribe((p) => progress.push(p));

    http.expectOne(ORDERS_URL).flush({ orders: [order('old')] });

    const checkout = http.expectOne(CHECKOUT_URL);
    expect(checkout.request.body.basketCheckoutDto).toEqual(
      expect.objectContaining({ ...DETAILS, totalPrice: 500, paymentMethod: 1 })
    );
    checkout.flush({ isSuccess: true });

    expect(progress).toEqual([{ stage: 'confirming' }]);

    http.match(BASKET_URL).forEach((req) => req.flush({ cart: { items: [] } }));
    vi.advanceTimersByTime(0); // first poll
    http.expectOne(ORDERS_URL).flush({ orders: [order('old')] });
    vi.advanceTimersByTime(1500); // second poll: the new order has landed
    http.expectOne(ORDERS_URL).flush({ orders: [order('old'), order('new')] });

    expect(progress).toEqual([{ stage: 'confirming' }, { stage: 'placed', order: order('new') }]);
    vi.useRealTimers();
  });

  it('placeOrder() fails with a clear message when the basket was already checked out', () => {
    let message = '';
    service.placeOrder('customer-1', DETAILS, 500).subscribe({
      error: (error) => (message = service.describeError(error)),
    });

    http.expectOne(ORDERS_URL).flush({ orders: [] });
    http.expectOne(CHECKOUT_URL).flush({ isSuccess: false });

    expect(message).toBe('This basket was already checked out. Refresh your basket and try again.');
  });

  it('describeError() explains a timeout and falls back to the API error text', () => {
    expect(service.describeError(new TimeoutError())).toContain('taking longer than expected');
    expect(service.describeError({ status: 400, title: 'Invalid request', detail: 'Bad zip' })).toBe('Bad zip');
    expect(service.describeError({ status: 500, title: 'Something went wrong' })).toBe('Something went wrong');
  });
});
