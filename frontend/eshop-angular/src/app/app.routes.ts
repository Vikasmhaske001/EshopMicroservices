import { Routes } from '@angular/router';

import { adminGuard } from '@core/auth/admin.guard';
import { authGuard } from '@core/auth/auth.guard';

export const routes: Routes = [
  { path: '', redirectTo: 'products', pathMatch: 'full' },
  {
    path: 'products',
    loadChildren: () => import('@features/catalog/catalog.routes').then((m) => m.CATALOG_ROUTES),
  },
  {
    path: 'account',
    canActivate: [authGuard],
    loadComponent: () => import('@features/auth/pages/account/account').then((m) => m.Account),
  },
  {
    // Public: anonymous visitors get a browser-stored guest basket (see BasketService).
    path: 'basket',
    loadComponent: () => import('@features/basket/pages/basket-page/basket-page').then((m) => m.BasketPage),
  },
  {
    // Checkout is the one shopping step that needs an account; logging in merges the guest basket.
    path: 'checkout',
    canActivate: [authGuard],
    loadComponent: () =>
      import('@features/checkout/pages/checkout-form/checkout-form').then((m) => m.CheckoutForm),
  },
  {
    path: 'orders',
    canActivate: [authGuard],
    loadComponent: () => import('@features/orders/pages/order-list/order-list').then((m) => m.OrderList),
  },
  {
    path: 'orders/:id',
    canActivate: [authGuard],
    loadComponent: () => import('@features/orders/pages/order-detail/order-detail').then((m) => m.OrderDetail),
  },
  {
    path: 'admin',
    canActivate: [authGuard, adminGuard],
    loadChildren: () => import('@features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('@features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
  },
  {
    path: '**',
    loadComponent: () => import('@shared/components/not-found/not-found').then((m) => m.NotFound),
  },
];
