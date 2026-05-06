import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-loading-skeleton',
  standalone: true,
  template: `
    <div class="skel">
      <div class="bar bar-title"></div>
      <div class="bar bar-sub"></div>
      <div class="chips">
        <span class="chip"></span><span class="chip"></span><span class="chip"></span>
      </div>
    </div>
  `,
  styles: [`
    .skel {
      background: var(--mat-sys-surface-container);
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: var(--mat-sys-corner-large);
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 12px;
      min-height: 160px;
    }
    .bar {
      height: 14px;
      border-radius: 6px;
      background: linear-gradient(90deg,
        var(--mat-sys-surface-container-high) 0%,
        var(--mat-sys-surface-container-highest) 50%,
        var(--mat-sys-surface-container-high) 100%);
      background-size: 200% 100%;
      animation: shimmer 1.4s infinite;
    }
    .bar-title { width: 70%; height: 18px; }
    .bar-sub   { width: 40%; }
    .chips { display: flex; gap: 8px; margin-top: auto; }
    .chip {
      width: 64px; height: 22px; border-radius: 999px;
      background: linear-gradient(90deg,
        var(--mat-sys-surface-container-high) 0%,
        var(--mat-sys-surface-container-highest) 50%,
        var(--mat-sys-surface-container-high) 100%);
      background-size: 200% 100%;
      animation: shimmer 1.4s infinite;
    }
    @keyframes shimmer {
      0% { background-position: 200% 0; }
      100% { background-position: -200% 0; }
    }
  `]
})
export class LoadingSkeletonComponent {
  @Input() count = 1;
}
