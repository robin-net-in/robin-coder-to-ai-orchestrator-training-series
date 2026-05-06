import { Routes } from '@angular/router';

export const SHOPPING_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./shopping-list-page.component').then(m => m.ShoppingListPageComponent),
    title: 'Shopping Lists'
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./shopping-list-detail.component').then(m => m.ShoppingListDetailComponent),
    title: 'Shopping List'
  }
];
