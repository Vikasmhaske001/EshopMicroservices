import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'products',
    loadComponent: () => import('./pages/product-admin/product-admin').then((m) => m.ProductAdmin),
  },
  {
    path: 'orders',
    loadComponent: () => import('./pages/order-admin/order-admin').then((m) => m.OrderAdmin),
  },
];
