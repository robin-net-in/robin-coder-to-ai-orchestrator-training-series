export interface DietaryTagResponse {
  slug: string;
  label: string;
}

export interface RecipeListItem {
  id: number;
  slug: string;
  title: string;
  caloriesKcal: number | null;
  costInr: number | null;
  tagSlugs: string[];
}

export interface RecipeListResponse {
  items: RecipeListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface RecipesQuery {
  tags?: string[];
  q?: string;
  page?: number;
  pageSize?: number;
}
