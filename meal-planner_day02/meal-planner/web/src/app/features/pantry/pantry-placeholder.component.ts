import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';

@Component({
  selector: 'app-pantry-placeholder',
  standalone: true,
  imports: [EmptyStateComponent],
  template: `
    <app-empty-state
      icon="kitchen"
      title="Pantry"
      body="Coming in milestone M3 — track what you have and let the planner subtract it from your shopping list." />
  `
})
export class PantryPlaceholderComponent {}
