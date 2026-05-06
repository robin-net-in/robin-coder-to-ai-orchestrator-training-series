import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { Router } from '@angular/router';
import { DatePipe, NgFor, NgIf } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ShoppingListService } from './shopping-list.service';
import { ShoppingListSummary } from './shopping-list.models';
import { NewShoppingListDialogComponent } from './new-shopping-list-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CreateShoppingListRequest } from './shopping-list.models';

@Component({
  selector: 'app-shopping-list-page',
  standalone: true,
  imports: [
    NgFor, NgIf, DatePipe,
    MatButtonModule, MatIconModule,
    MatTableModule, MatCardModule, MatProgressBarModule,
    EmptyStateComponent
  ],
  template: `
    @if (loading()) {
      <mat-progress-bar mode="indeterminate" />
    }

    <header class="page-header">
      <div>
        <h1 class="title">Shopping lists</h1>
        <p class="subtitle">Manage and export your ingredient lists.</p>
      </div>
      <button mat-flat-button (click)="openNewListDialog()">
        <mat-icon>add</mat-icon>
        New list
      </button>
    </header>

    @if (!loading() && lists().length === 0) {
      <app-empty-state
        icon="shopping_cart"
        title="No shopping lists yet"
        body="Create your first list to start tracking ingredients.">
        <button mat-flat-button (click)="openNewListDialog()">New list</button>
      </app-empty-state>
    } @else if (lists().length > 0) {
      <mat-card class="table-card">
        <table mat-table [dataSource]="lists()" class="full-width" aria-label="Shopping lists">

          <ng-container matColumnDef="name">
            <th mat-header-cell *matHeaderCellDef>Name</th>
            <td mat-cell *matCellDef="let row" class="name-cell">{{ row.name }}</td>
          </ng-container>

          <ng-container matColumnDef="itemCount">
            <th mat-header-cell *matHeaderCellDef>Items</th>
            <td mat-cell *matCellDef="let row">{{ row.itemCount }}</td>
          </ng-container>

          <ng-container matColumnDef="createdAt">
            <th mat-header-cell *matHeaderCellDef>Created</th>
            <td mat-cell *matCellDef="let row">{{ row.createdAt | date:'mediumDate' }}</td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
          <tr mat-row
              *matRowDef="let row; columns: displayedColumns;"
              class="clickable-row"
              (click)="navigate(row)"
              [attr.aria-label]="'Open shopping list ' + row.name">
          </tr>
        </table>
      </mat-card>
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
    .name-cell { font-weight: 500; }
    .clickable-row {
      cursor: pointer;
      transition: background 120ms ease;
    }
    .clickable-row:hover {
      background: var(--mat-sys-surface-container-low);
    }
  `]
})
export class ShoppingListPageComponent implements OnInit {
  private readonly service = inject(ShoppingListService);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);

  readonly lists = signal<ShoppingListSummary[]>([]);
  readonly loading = signal(false);
  readonly displayedColumns = ['name', 'itemCount', 'createdAt'];

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.list().subscribe({
      next: data => {
        this.lists.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  navigate(row: ShoppingListSummary): void {
    this.router.navigate(['/shopping', row.id]);
  }

  openNewListDialog(): void {
    const ref = this.dialog.open(NewShoppingListDialogComponent, {
      width: '480px',
      autoFocus: 'first-tabbable'
    });
    ref.afterClosed().subscribe((result: CreateShoppingListRequest | undefined) => {
      if (!result) return;
      this.service.create(result).subscribe({
        next: detail => this.router.navigate(['/shopping', detail.id]),
        error: () => { /* surface error in a future pass */ }
      });
    });
  }
}
