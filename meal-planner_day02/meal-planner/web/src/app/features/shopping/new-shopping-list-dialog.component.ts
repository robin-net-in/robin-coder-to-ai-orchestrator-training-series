import { Component, OnInit, inject, signal } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatSelectModule } from '@angular/material/select';
import { MatChipsModule } from '@angular/material/chips';
import { MatIconModule } from '@angular/material/icon';
import { NgFor, NgIf } from '@angular/common';
import { RecipesApiService } from '../../core/api/recipes-api.service';
import { RecipeListItem } from '../../core/models/recipe.models';

@Component({
  selector: 'app-new-shopping-list-dialog',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    NgFor, NgIf,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatSelectModule,
    MatChipsModule,
    MatIconModule
  ],
  template: `
    <h2 mat-dialog-title>New Shopping List</h2>
    <mat-dialog-content>
      <form [formGroup]="form" class="dialog-form">
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>List name</mat-label>
          <input matInput formControlName="name" placeholder="e.g. Weekly shop" />
          @if (form.controls.name.invalid && form.controls.name.touched) {
            <mat-error>Name is required</mat-error>
          }
        </mat-form-field>

        <mat-form-field appearance="outline" class="full-width">
          <mat-label>Notes (optional)</mat-label>
          <textarea matInput formControlName="notes" rows="2" placeholder="Any notes..."></textarea>
        </mat-form-field>

        @if (recipes().length > 0) {
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Recipes to include</mat-label>
            <mat-select formControlName="recipeIds" multiple>
              @for (recipe of recipes(); track recipe.id) {
                <mat-option [value]="recipe.id">{{ recipe.title }}</mat-option>
              }
            </mat-select>
            @if (form.controls.recipeIds.invalid && form.controls.recipeIds.touched) {
              <mat-error>Select at least one recipe</mat-error>
            }
            <mat-hint>Select recipes whose ingredients to pull in</mat-hint>
          </mat-form-field>
        } @else {
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Recipe IDs (comma-separated)</mat-label>
            <input matInput formControlName="recipeIdsText" placeholder="e.g. 1,2,3" />
            <mat-hint>Comma-separated recipe IDs</mat-hint>
          </mat-form-field>
        }
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>Cancel</button>
      <button mat-flat-button
              [disabled]="form.invalid"
              (click)="submit()">
        Create list
      </button>
    </mat-dialog-actions>
  `,
  styles: [`
    .dialog-form {
      display: flex;
      flex-direction: column;
      gap: 8px;
      min-width: 400px;
      padding-top: 8px;
    }
    .full-width { width: 100%; }
  `]
})
export class NewShoppingListDialogComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly recipesApi = inject(RecipesApiService);
  private readonly dialogRef = inject(MatDialogRef<NewShoppingListDialogComponent>);

  readonly recipes = signal<RecipeListItem[]>([]);

  readonly form = this.fb.group({
    name: ['', Validators.required],
    notes: [''],
    recipeIds: [[] as number[], (c: AbstractControl): ValidationErrors | null =>
      Array.isArray(c.value) && c.value.length > 0 ? null : { required: true }],
    recipeIdsText: ['']
  });

  ngOnInit(): void {
    this.recipesApi.list({ page: 1, pageSize: 100 }).subscribe({
      next: res => this.recipes.set(res.items),
      error: () => { /* fallback to text input — recipes signal stays empty */ }
    });
  }

  submit(): void {
    if (this.form.invalid) return;
    const { name, notes, recipeIds, recipeIdsText } = this.form.getRawValue();

    let resolvedIds: number[] = [];
    if (this.recipes().length > 0) {
      // recipeIds are numeric IDs bound directly from recipe.id — pass through as-is.
      resolvedIds = recipeIds ?? [];
    } else {
      resolvedIds = (recipeIdsText ?? '')
        .split(',')
        .map(s => parseInt(s.trim(), 10))
        .filter(n => !isNaN(n));
    }

    this.dialogRef.close({
      name: name!,
      notes: notes || undefined,
      recipeIds: resolvedIds
    });
  }
}
