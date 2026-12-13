import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Header } from './header';

describe('Header', () => {
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [Header],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  afterEach(() => localStorage.clear());

  it('renders the brand', () => {
    const fixture = TestBed.createComponent(Header);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.brand')?.textContent).toContain('EShop');
  });

  it('shows the basket to signed-out visitors too, with their guest item count', () => {
    localStorage.setItem(
      'eshop.guestCart',
      JSON.stringify([{ quantity: 2, price: 10, discountAmount: 0, effectivePrice: 10, productId: 'a', productName: 'A' }])
    );
    const fixture = TestBed.createComponent(Header);
    fixture.detectChanges();
    TestBed.tick();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.basket-btn')).toBeTruthy();
    expect(element.querySelector('.basket-btn .badge')?.textContent?.trim()).toBe('2');
    expect(element.querySelector('.login-link')).toBeTruthy();
  });
});
