import { FormBuilder, Validators } from '@angular/forms';

import { Product } from '@core/models/product.model';
import { AppValidators } from '@shared/validators/app-validators';

export const EMPTY_PRODUCT_FORM = { name: '', categories: '', description: '', imageFile: '', price: 0 };

/** The add/edit product form. Categories are typed as one comma-separated string. */
export function createProductForm(fb: FormBuilder) {
  return fb.nonNullable.group({
    name: [EMPTY_PRODUCT_FORM.name, [Validators.required, AppValidators.notBlank, Validators.maxLength(100)]],
    categories: [
      EMPTY_PRODUCT_FORM.categories,
      [Validators.required, AppValidators.notBlank, AppValidators.categoryList],
    ],
    description: [
      EMPTY_PRODUCT_FORM.description,
      [Validators.required, AppValidators.notBlank, Validators.maxLength(1000)],
    ],
    imageFile: [EMPTY_PRODUCT_FORM.imageFile, [Validators.required, AppValidators.imageFileName]],
    // Catalog.Api requires Price > 0; the upper bound catches typos such as an extra zero.
    price: [
      EMPTY_PRODUCT_FORM.price,
      [Validators.required, Validators.min(0.01), Validators.max(10000000), AppValidators.maxDecimals(2)],
    ],
  });
}

export type ProductFormValue = ReturnType<ReturnType<typeof createProductForm>['getRawValue']>;

/** Form values for editing an existing product. */
export function toFormValue(product: Product): ProductFormValue {
  return {
    name: product.name,
    categories: product.categories.join(', '),
    description: product.description,
    imageFile: product.imageFile,
    price: product.price,
  };
}

/** The product to save, from the form values ("Phone, Camera" -> ["Phone", "Camera"]). */
export function toProduct(value: ProductFormValue): Omit<Product, 'id'> {
  return {
    name: value.name,
    categories: value.categories
      .split(',')
      .map((c) => c.trim())
      .filter((c) => c.length > 0),
    description: value.description,
    imageFile: value.imageFile,
    price: value.price,
  };
}
