import { Component, Input } from '@angular/core';
import { CurrencyPipe, DecimalPipe, NgIf, NgFor } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RecipeListItem } from '../../core/models/recipe.models';
import { TagLabelPipe } from '../../shared/pipes/tag-label.pipe';

@Component({
  selector: 'app-recipe-card',
  standalone: true,
  imports: [
    NgIf, NgFor, DecimalPipe, CurrencyPipe,
    MatCardModule, MatChipsModule, MatButtonModule, MatIconModule, MatTooltipModule,
    TagLabelPipe
  ],
  template: `
    <mat-card appearance="outlined" class="card">
      <mat-card-header>
        <mat-card-title>{{ recipe.title }}</mat-card-title>
        <mat-card-subtitle>
          <span *ngIf="recipe.caloriesKcal as kcal">{{ kcal | number }} kcal</span>
          <span *ngIf="recipe.caloriesKcal && recipe.costInr"> &middot; </span>
          <span *ngIf="recipe.costInr as cost">{{ cost | currency:'INR':'symbol-narrow':'1.0-0' }}</span>
        </mat-card-subtitle>
      </mat-card-header>

      <mat-card-content>
        <mat-chip-set>
          <mat-chip *ngFor="let tag of recipe.tagSlugs" class="diet-chip">
            {{ tag | tagLabel }}
          </mat-chip>
        </mat-chip-set>
      </mat-card-content>

      <mat-card-actions align="end">
        <button mat-icon-button
                disabled
                matTooltip="Coming soon"
                aria-label="Favourite">
          <mat-icon>favorite_border</mat-icon>
        </button>
        <a mat-button class="view-btn" [attr.href]="'/recipes/' + recipe.slug">View</a>
      </mat-card-actions>
    </mat-card>
  `,
  styles: [`
    .card {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 18px;
      transition: box-shadow 200ms ease, transform 200ms ease, border-color 200ms ease;
      height: 100%;
      display: flex;
      flex-direction: column;
      padding: 4px;
    }
    .card:hover {
      box-shadow: 0 12px 32px -12px rgba(16, 185, 129, 0.25);
      transform: translateY(-2px);
      border-color: #a7f3d0;
    }
    mat-card-title {
      font-size: 18px !important;
      font-weight: 700 !important;
      color: #0f172a;
    }
    mat-card-subtitle {
      color: #64748b !important;
      font-size: 13px !important;
      margin-top: 4px !important;
    }
    mat-card-content { flex: 1; padding-top: 12px !important; }
    .diet-chip {
      --mdc-chip-elevated-container-color: #ecfdf5;
      --mdc-chip-label-text-color: #047857;
      font-weight: 500 !important;
    }
    .view-btn {
      color: #059669 !important;
      font-weight: 600 !important;
    }
  `]
})
export class RecipeCardComponent {
  @Input({ required: true }) recipe!: RecipeListItem;
}
