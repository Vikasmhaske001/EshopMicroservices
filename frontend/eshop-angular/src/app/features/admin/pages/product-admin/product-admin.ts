import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { map } from 'rxjs';

import { AppError } from '@core/models/app-error.model';
import { Product } from '@core/models/product.model';
import { NotificationService } from '@core/notifications/notification.service';
import { CatalogService } from '@core/services/catalog.service';
import { AdminNav } from '@shared/components/admin-nav/admin-nav';
import { ConfirmDialog } from '@shared/components/confirm-dialog/confirm-dialog';
import { ErrorBanner } from '@shared/components/error-banner/error-banner';
import { EsInput } from '@shared/components/form-field/es-input';
import { FormField } from '@shared/components/form-field/form-field';
import { ProductImage } from '@shared/components/product-image/product-image';
import { InrPipe } from '@shared/pipes/inr.pipe';

import { createProductForm, EMPTY_PRODUCT_FORM, toFormValue, toProduct } from './product-admin.form';

@Component({
  selector: 'app-product-admin',
  imports: [
    ReactiveFormsModule,
    MatProgressBarModule,
    InrPipe,
    AdminNav,
    ErrorBanner,
    EsInput,
    FormField,
    ProductImage,
  ],
  templateUrl: './product-admin.html',
  styleUrl: './product-admin.scss',
})
export class ProductAdmin {
  private readonly catalogService = inject(CatalogService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);

  protected readonly products = signal<Product[]>([]);
  protected readonly loading = signal(true);
  protected readonly editingId = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly form = createProductForm(inject(FormBuilder));

  constructor() {
    this.loadProducts();
  }

  startEdit(product: Product): void {
    this.editingId.set(product.id);
    this.errorMessage.set(null);
    this.form.setValue(toFormValue(product));
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.errorMessage.set(null);
    this.form.reset(EMPTY_PRODUCT_FORM);
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);

    const payload = toProduct(this.form.getRawValue());

    const editingId = this.editingId();
    // Both branches are normalized to Observable<void> - this component only cares that the
    // write succeeded, and a mixed Observable<string> | Observable<void> union isn't something
    // a single .subscribe() call can be typed against.
    const request = editingId
      ? this.catalogService.updateProduct({ id: editingId, ...payload })
      : this.catalogService.createProduct(payload).pipe(map(() => void 0));

    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.notifications.success(
          editingId ? `Updated "${payload.name}".` : `Created "${payload.name}".`
        );
        this.cancelEdit();
        this.loadProducts();
      },
      error: (error: AppError) => {
        this.saving.set(false);
        this.errorMessage.set(error.detail ?? error.title);
      },
    });
  }

  deleteProduct(product: Product): void {
    this.dialog
      .open(ConfirmDialog, {
        data: {
          title: 'Delete product',
          message: `Delete "${product.name}"? This cannot be undone.`,
          confirmLabel: 'Delete',
          destructive: true,
        },
      })
      .afterClosed()
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }

        this.catalogService.deleteProduct(product.id).subscribe({
          next: () => {
            this.notifications.success(`Deleted "${product.name}".`);
            this.loadProducts();
          },
          error: () => {},
        });
      });
  }

  private loadProducts(): void {
    this.loading.set(true);
    // MaxPageSize on the backend is 50 - comfortably covers this catalog's product count.
    this.catalogService.getProducts({ pageSize: 50 }).subscribe({
      next: (result) => {
        this.products.set(result.data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }
}
