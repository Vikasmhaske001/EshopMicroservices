import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/notifications/notification.service';
import { BasketService } from '@core/services/basket.service';
import { CatalogLookupService } from '@core/services/catalog-lookup.service';
import { CheckoutService } from '@core/services/checkout.service';
import { ErrorBanner } from '@shared/components/error-banner/error-banner';
import { EsInput } from '@shared/components/form-field/es-input';
import { FormField } from '@shared/components/form-field/form-field';
import { ProductImage } from '@shared/components/product-image/product-image';
import { InrPipe } from '@shared/pipes/inr.pipe';

import { createCheckoutForm } from './checkout-form.form';

@Component({
  selector: 'app-checkout-form',
  imports: [ReactiveFormsModule, RouterLink, InrPipe, ErrorBanner, EsInput, FormField, ProductImage],
  templateUrl: './checkout-form.html',
  styleUrl: './checkout-form.scss',
})
export class CheckoutForm {
  // Services
  private readonly authService = inject(AuthService);
  private readonly checkoutService = inject(CheckoutService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);
  protected readonly basketService = inject(BasketService);
  protected readonly lookup = inject(CatalogLookupService);

  // Form
  protected readonly form = createCheckoutForm(inject(FormBuilder), this.authService.currentUser()?.email ?? '');

  // Screen state
  protected readonly submitting = signal(false);
  protected readonly statusMessage = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);

  constructor() {
    // Load the basket even when arriving here directly (a bookmark, or straight after logging in).
    this.basketService.loadBasket().subscribe({ error: () => {} });
  }

  onSubmit(): void {
    const cart = this.basketService.cart();
    if (!cart || cart.items.length === 0) {
      this.errorMessage.set('Your basket is empty - add something before checking out.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const customerId = this.authService.currentUser()?.id;
    if (!customerId) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);
    this.statusMessage.set('Placing your order...');

    this.checkoutService.placeOrder(customerId, this.form.getRawValue(), cart.totalPrice).subscribe({
      next: (progress) => {
        if (progress.stage === 'confirming') {
          this.statusMessage.set('Confirming your order...');
          return;
        }
        this.notifications.success('Order placed successfully. Thank you for shopping with us!');
        this.router.navigate(['/orders', progress.order.id]);
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.statusMessage.set(null);
        this.errorMessage.set(this.checkoutService.describeError(error));
      },
    });
  }
}
