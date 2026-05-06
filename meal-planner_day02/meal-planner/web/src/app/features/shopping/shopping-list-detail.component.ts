import {
  Component, OnInit, inject, signal, computed, ElementRef, ViewChild
} from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { NgFor, NgIf } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatCheckboxModule, MatCheckboxChange } from '@angular/material/checkbox';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatCardModule } from '@angular/material/card';
import { ShoppingListService } from './shopping-list.service';
import { ShoppingListDetail, ShoppingListItem } from './shopping-list.models';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';

@Component({
  selector: 'app-shopping-list-detail',
  standalone: true,
  imports: [
    NgFor, NgIf,
    MatButtonModule, MatIconModule,
    MatTableModule, MatCheckboxModule, MatProgressBarModule, MatCardModule,
    EmptyStateComponent
  ],
  template: `
    <!-- Hidden anchor for CSV download -->
    <a #downloadAnchor style="display:none"></a>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" />
    }

    @if (detail()) {
      <header class="page-header">
        <div>
          <h1 class="title">{{ detail()!.name }}</h1>
          @if (detail()!.notes) {
            <p class="subtitle">{{ detail()!.notes }}</p>
          }
        </div>
        <button mat-stroked-button (click)="exportCsv()" aria-label="Export CSV">
          <mat-icon>download</mat-icon>
          Export CSV
        </button>
      </header>

      @if (detail()!.items.length === 0) {
        <app-empty-state
          icon="shopping_basket"
          title="No items in this list"
          body="Items are added automatically from recipe ingredients.">
        </app-empty-state>
      } @else {
        <mat-card class="table-card">
          <table mat-table [dataSource]="detail()!.items" class="full-width" aria-label="Shopping list items">

            <ng-container matColumnDef="select">
              <th mat-header-cell *matHeaderCellDef></th>
              <td mat-cell *matCellDef="let item">
                <mat-checkbox
                  [checked]="item.purchased"
                  [attr.aria-label]="'Mark ' + item.ingredientName + ' purchased'"
                  (change)="onToggle(item, $event)">
                </mat-checkbox>
              </td>
            </ng-container>

            <ng-container matColumnDef="ingredient">
              <th mat-header-cell *matHeaderCellDef>Ingredient</th>
              <td mat-cell *matCellDef="let item" [class.purchased]="item.purchased">
                {{ item.ingredientName }}
              </td>
            </ng-container>

            <ng-container matColumnDef="quantity">
              <th mat-header-cell *matHeaderCellDef>Qty</th>
              <td mat-cell *matCellDef="let item">{{ item.quantity ?? '—' }}</td>
            </ng-container>

            <ng-container matColumnDef="unit">
              <th mat-header-cell *matHeaderCellDef>Unit</th>
              <td mat-cell *matCellDef="let item">{{ item.unit ?? '—' }}</td>
            </ng-container>

            <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
            <tr mat-row *matRowDef="let row; columns: displayedColumns;"></tr>
          </table>
        </mat-card>
      }
    }
  `,
  styles: [`
    .page-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      margin-bottom: 24px;
    }
    .title {
      margin: 0 0 4px;
      font: var(--mat-sys-headline-small);
      color: var(--mat-sys-on-surface);
    }
    .subtitle {
      margin: 0;
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-on-surface-variant);
    }
    .table-card {
      padding: 0;
      overflow: hidden;
      border-radius: var(--mat-sys-corner-medium);
    }
    .full-width { width: 100%; }
    .purchased {
      text-decoration: line-through;
      color: var(--mat-sys-on-surface-variant);
    }
  `]
})
export class ShoppingListDetailComponent implements OnInit {
  @ViewChild('downloadAnchor') private downloadAnchor!: ElementRef<HTMLAnchorElement>;

  private readonly service = inject(ShoppingListService);
  private readonly route = inject(ActivatedRoute);

  readonly detail = signal<ShoppingListDetail | null>(null);
  readonly loading = signal(false);
  readonly displayedColumns = ['select', 'ingredient', 'quantity', 'unit'];

  private get listId(): number {
    return Number(this.route.snapshot.paramMap.get('id'));
  }

  ngOnInit(): void {
    this.loadDetail();
  }

  loadDetail(): void {
    this.loading.set(true);
    this.service.get(this.listId).subscribe({
      next: data => {
        this.detail.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  onToggle(item: ShoppingListItem, event: MatCheckboxChange): void {
    const previous = item.purchased;
    // Optimistic update
    item.purchased = event.checked;

    this.service.togglePurchased(this.listId, item.id, event.checked).subscribe({
      error: () => {
        // Revert on failure
        item.purchased = previous;
      }
    });
  }

  exportCsv(): void {
    const id = this.listId;
    this.service.exportCsv(id).subscribe({
      next: response => {
        const blob = response.body!;
        const disposition = response.headers.get('Content-Disposition') ?? '';
        const match = disposition.match(/filename="([^"]+)"/);
        const filename = match ? match[1] : `shopping-list-${id}.csv`;

        const url = URL.createObjectURL(blob);
        const anchor = this.downloadAnchor.nativeElement;
        anchor.href = url;
        anchor.download = filename;
        anchor.click();
        URL.revokeObjectURL(url);
      }
    });
  }
}
