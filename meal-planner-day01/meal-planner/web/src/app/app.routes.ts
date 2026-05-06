import { Routes } from '@angular/router';

export const APP_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'recipes' },
  {
    path: 'recipes',
    loadChildren: () =>
      import('./features/recipes/recipes.routes').then(m => m.RECIPES_ROUTES)
  },
  {
    path: 'plan',
    loadComponent: () =>
      import('./features/plan/plan-placeholder.component').then(m => m.PlanPlaceholderComponent),
    title: '7-Day Plan'
  },
  {
    path: 'pantry',
    loadComponent: () =>
      import('./features/pantry/pantry-placeholder.component').then(m => m.PantryPlaceholderComponent),
    title: 'Pantry'
  },
  { path: '**', redirectTo: 'recipes' }
];
