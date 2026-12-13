import { FormBuilder, Validators } from '@angular/forms';

import { AppValidators } from '@shared/validators/app-validators';

/** The checkout form. Limits mirror Ordering.Application's AddressDtoValidator and
 *  PaymentDtoValidator, so the shopper is told here instead of getting a rejected order after
 *  the asynchronous checkout. */
export function createCheckoutForm(fb: FormBuilder, email: string) {
  const name = [Validators.required, AppValidators.notBlank, AppValidators.personName, Validators.maxLength(50)];
  const text = (max: number) => [Validators.required, AppValidators.notBlank, Validators.maxLength(max)];

  return fb.nonNullable.group({
    // Address
    firstName: ['', name],
    lastName: ['', name],
    emailAddress: [email, [Validators.required, Validators.email, Validators.maxLength(50)]],
    addressLine: ['', text(180)],
    country: ['', text(50)],
    state: ['', text(50)],
    zipCode: ['', [Validators.required, AppValidators.pincode]],

    // Payment
    cardName: ['', text(50)],
    cardNumber: ['', [Validators.required, Validators.pattern(/^\d{13,19}$/)]],
    expiration: ['', [Validators.required, Validators.pattern(/^(0[1-9]|1[0-2])\/\d{2}$/), AppValidators.cardNotExpired()]],
    // Ordering stores CVV in a 3-character column, so 4-digit (Amex) codes are not accepted yet.
    cvv: ['', [Validators.required, Validators.pattern(/^\d{3}$/)]],
  });
}

export type CheckoutFormGroup = ReturnType<typeof createCheckoutForm>;
