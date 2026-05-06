export interface ShoppingListSummary {
  id: number;
  name: string;
  itemCount: number;
  createdAt: string;
}

export interface ShoppingListItem {
  id: number;
  ingredientId: number;
  ingredientName: string;
  quantity: number | null;
  unit: string | null;
  purchased: boolean;
  sortOrder: number;
}

export interface ShoppingListDetail {
  id: number;
  name: string;
  notes: string | null;
  createdAt: string;
  updatedAt: string;
  items: ShoppingListItem[];
}

export interface CreateShoppingListRequest {
  name: string;
  recipeIds: number[];
  notes?: string;
}
