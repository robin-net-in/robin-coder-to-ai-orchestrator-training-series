import { Component, Input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [MatButtonModule, MatIconModule],
  template: `
    <div class="empty">
      <mat-icon class="icon">{{ icon }}</mat-icon>
      <h3 class="title">{{ title }}</h3>
      @if (body) { <p class="body">{{ body }}</p> }
      <ng-content></ng-content>
    </div>
  `,
  styles: [`
    .empty {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 12px;
      padding: 48px 24px;
      text-align: center;
      color: var(--mat-sys-on-surface-variant);
    }
    .icon { font-size: 56px; width: 56px; height: 56px; opacity: 0.7; }
    .title { margin: 0; font: var(--mat-sys-title-large); color: var(--mat-sys-on-surface); }
    .body { margin: 0; max-width: 380px; font: var(--mat-sys-body-medium); }
  `]
})
export class EmptyStateComponent {
  @Input() icon = 'info';
  @Input() title = '';
  @Input() body?: string;
}
