import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RecipesApiService } from '../../core/api/recipes-api.service';
import { RecipeListItem } from '../../core/models/recipe.models';

@Injectable()
export class RecipesStore {
  private readonly api = inject(RecipesApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly recipes = signal<RecipeListItem[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly filterTags = signal<string[]>([]);
  readonly query = signal<string>('');

  readonly isEmpty = computed(() =>
    !this.loading() && !this.error() && this.recipes().length === 0);

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.list({
      tags: this.filterTags(),
      q: this.query() || undefined,
      page: 1,
      pageSize: 50
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: res => {
          this.recipes.set(res.items);
          this.loading.set(false);
        },
        error: err => {
          this.error.set(err?.message ?? 'Failed to load recipes.');
          this.loading.set(false);
        }
      });
  }

  toggleTag(slug: string): void {
    const current = this.filterTags();
    this.filterTags.set(
      current.includes(slug) ? current.filter(s => s !== slug) : [...current, slug]
    );
    this.load();
  }

  clearFilters(): void {
    this.filterTags.set([]);
    this.query.set('');
    this.load();
  }
}
