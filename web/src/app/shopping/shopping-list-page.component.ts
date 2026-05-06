import {
  Component, OnInit, inject, signal, computed, ChangeDetectionStrategy
} from '@angular/core';
import { ReactiveFormsModule, FormControl } from '@angular/forms';
import { DatePipe, DecimalPipe } from '@angular/common';

import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatTableModule } from '@angular/material/table';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

import {
  ShoppingListService,
  Plan,
  ShoppingListSummary,
  ShoppingList,
  ShoppingListItem
} from './shopping-list.service';
import { EmptyStateComponent } from '../shared/components/empty-state/empty-state.component';

@Component({
  selector: 'app-shopping-list-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule, DatePipe, DecimalPipe,
    MatFormFieldModule, MatSelectModule, MatButtonModule,
    MatChipsModule, MatTableModule, MatCheckboxModule,
    MatProgressBarModule, MatIconModule, MatProgressSpinnerModule,
    EmptyStateComponent
  ],
  templateUrl: './shopping-list-page.component.html',
  styleUrl: './shopping-list-page.component.scss'
})
export class ShoppingListPageComponent implements OnInit {
  private readonly svc = inject(ShoppingListService);

  // ---------- State ----------
  readonly plans = signal<Plan[]>([]);
  readonly recentLists = signal<ShoppingListSummary[]>([]);
  readonly activeList = signal<ShoppingList | null>(null);

  readonly loadingPlans = signal(false);
  readonly loadingLists = signal(false);
  readonly generating = signal(false);
  readonly loadingActive = signal(false);
  readonly exportingCsv = signal(false);
  readonly errorMsg = signal<string | null>(null);

  readonly planCtrl = new FormControl<number | null>(null);

  // ---------- Derived ----------
  readonly displayedColumns = ['select', 'ingredient', 'quantity', 'unit'] as const;

  readonly purchasedCount = computed(() =>
    this.activeList()?.items.filter(i => i.isPurchased).length ?? 0
  );
  readonly totalCount = computed(() => this.activeList()?.items.length ?? 0);
  readonly progressValue = computed(() =>
    this.totalCount() === 0 ? 0 : (this.purchasedCount() / this.totalCount()) * 100
  );

  // ---------- Lifecycle ----------
  ngOnInit(): void {
    this.loadPlans();
    this.loadRecentLists();
  }

  // ---------- Load helpers ----------
  private loadPlans(): void {
    this.loadingPlans.set(true);
    this.svc.listPlans().subscribe({
      next: plans => { this.plans.set(plans); this.loadingPlans.set(false); },
      error: () => { this.loadingPlans.set(false); }
    });
  }

  private loadRecentLists(): void {
    this.loadingLists.set(true);
    this.svc.list().subscribe({
      next: lists => {
        // keep the 5 most recent by id desc
        this.recentLists.set([...lists].sort((a, b) => b.id - a.id).slice(0, 5));
        this.loadingLists.set(false);
        // auto-load first list if nothing active
        if (!this.activeList() && lists.length > 0) {
          this.loadList(lists.sort((a, b) => b.id - a.id)[0].id);
        }
      },
      error: () => { this.loadingLists.set(false); }
    });
  }

  // ---------- User actions ----------
  generate(): void {
    const planId = this.planCtrl.value;
    if (planId == null) return;

    const planName = this.plans().find(p => p.id === planId)?.name;
    this.generating.set(true);
    this.errorMsg.set(null);

    this.svc.create(planId, planName ? `${planName} — shopping list` : undefined).subscribe({
      next: list => {
        this.activeList.set(list);
        this.generating.set(false);
        // refresh chip list
        this.svc.list().subscribe({
          next: lists => this.recentLists.set([...lists].sort((a, b) => b.id - a.id).slice(0, 5))
        });
      },
      error: () => {
        this.errorMsg.set('Failed to generate shopping list. Please try again.');
        this.generating.set(false);
      }
    });
  }

  loadList(id: number): void {
    this.loadingActive.set(true);
    this.errorMsg.set(null);
    this.svc.get(id).subscribe({
      next: list => { this.activeList.set(list); this.loadingActive.set(false); },
      error: () => {
        this.errorMsg.set('Failed to load list.');
        this.loadingActive.set(false);
      }
    });
  }

  toggleItem(item: ShoppingListItem): void {
    const list = this.activeList();
    if (!list) return;

    // Optimistic update
    const newVal = !item.isPurchased;
    this.activeList.set({
      ...list,
      items: list.items.map(i => i.id === item.id ? { ...i, isPurchased: newVal } : i)
    });

    this.svc.setPurchased(list.id, item.id, newVal).subscribe({
      error: () => {
        // revert on error
        const current = this.activeList();
        if (!current) return;
        this.activeList.set({
          ...current,
          items: current.items.map(i => i.id === item.id ? { ...i, isPurchased: !newVal } : i)
        });
      }
    });
  }

  exportCsv(): void {
    const list = this.activeList();
    if (!list) return;
    this.exportingCsv.set(true);
    this.svc.exportCsv(list.id).subscribe({
      next: blob => {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `shopping-${list.id}.csv`;
        anchor.click();
        URL.revokeObjectURL(url);
        this.exportingCsv.set(false);
      },
      error: () => { this.exportingCsv.set(false); }
    });
  }

  formatQuantity(q: number | null): string {
    if (q == null) return '—'; // em-dash
    return q % 1 === 0 ? String(q) : q.toFixed(2);
  }

  formatUnit(u: string | null): string {
    return u ?? '—';
  }

  isActive(id: number): boolean {
    return this.activeList()?.id === id;
  }
}
