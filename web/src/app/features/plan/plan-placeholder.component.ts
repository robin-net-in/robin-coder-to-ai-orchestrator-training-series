import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';

@Component({
  selector: 'app-plan-placeholder',
  standalone: true,
  imports: [EmptyStateComponent],
  template: `
    <app-empty-state
      icon="calendar_month"
      title="7-Day Plan"
      body="Coming in milestone M2 — auto-generate a weekly plan that respects your dietary tags and budget." />
  `
})
export class PlanPlaceholderComponent {}
