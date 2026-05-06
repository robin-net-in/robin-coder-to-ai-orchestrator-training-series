import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { API_BASE_URL } from '../core/api/api.config';

export interface Plan {
  id: number;
  name: string;
  startDate?: string;
  endDate?: string;
}

export interface ShoppingListSummary {
  id: number;
  planId: number;
  name: string;
  generatedAt: string;
  itemCount: number;
}

export interface ShoppingListItem {
  id: number;
  ingredientId: number;
  ingredientName: string;
  quantity: number | null;
  unit: string | null;
  isPurchased: boolean;
}

export interface ShoppingList {
  id: number;
  planId: number;
  name: string;
  generatedAt: string;
  items: ShoppingListItem[];
}

@Injectable({ providedIn: 'root' })
export class ShoppingListService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  // TODO: Replace fallback once GET /api/plans is available from the backend
  listPlans(): Observable<Plan[]> {
    return this.http.get<Plan[]>(`${this.baseUrl}/api/plans`).pipe(
      catchError(() => of([{ id: 1, name: 'Demo week' }] as Plan[]))
    );
  }

  list(): Observable<ShoppingListSummary[]> {
    return this.http.get<ShoppingListSummary[]>(`${this.baseUrl}/api/shopping-lists`);
  }

  get(id: number): Observable<ShoppingList> {
    return this.http.get<ShoppingList>(`${this.baseUrl}/api/shopping-lists/${id}`);
  }

  create(planId: number, name?: string): Observable<ShoppingList> {
    return this.http.post<ShoppingList>(`${this.baseUrl}/api/shopping-lists`, { planId, name });
  }

  setPurchased(listId: number, itemId: number, isPurchased: boolean): Observable<void> {
    return this.http.patch<void>(
      `${this.baseUrl}/api/shopping-lists/${listId}/items/${itemId}`,
      { isPurchased }
    );
  }

  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/api/shopping-lists/${id}`);
  }

  exportCsv(id: number): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/api/shopping-lists/${id}/export.csv`, {
      responseType: 'blob'
    });
  }
}
