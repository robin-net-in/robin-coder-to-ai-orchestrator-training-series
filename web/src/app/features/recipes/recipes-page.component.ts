import { Component, OnInit, inject } from '@angular/core';
import { NgFor, NgIf } from '@angular/common';
import { MatChipsModule } from '@angular/material/chips';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RecipesStore } from './recipes.store';
import { RecipeCardComponent } from './recipe-card.component';
import { LoadingSkeletonComponent } from '../../shared/components/loading-skeleton/loading-skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';

const SEED_TAGS = ['vegan', 'vegetarian', 'gluten-free', 'lactose-free', 'low-carb', 'high-protein'];

@Component({
  selector: 'app-recipes-page',
  standalone: true,
  providers: [RecipesStore],
  imports: [
    NgFor, NgIf,
    MatChipsModule, MatButtonModule, MatIconModule, MatProgressBarModule,
    RecipeCardComponent, LoadingSkeletonComponent, EmptyStateComponent
  ],
  templateUrl: './recipes-page.component.html',
  styleUrl: './recipes-page.component.scss'
})
export class RecipesPageComponent implements OnInit {
  protected readonly store = inject(RecipesStore);
  protected readonly seedTags = SEED_TAGS;
  protected readonly skeletonSlots = Array.from({ length: 6 });

  ngOnInit(): void {
    this.store.load();
  }

  protected isSelected(tag: string): boolean {
    return this.store.filterTags().includes(tag);
  }

  protected onTagToggle(tag: string): void {
    this.store.toggleTag(tag);
  }
}
