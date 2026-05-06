import { HttpClient, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';
import {
  CreateShoppingListRequest,
  ShoppingListDetail,
  ShoppingListSummary
} from './shopping-list.models';

@Injectable({ providedIn: 'root' })
export class ShoppingListService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  list(): Observable<ShoppingListSummary[]> {
    return this.http.get<ShoppingListSummary[]>(`${this.baseUrl}/api/shopping-lists`);
  }

  get(id: number): Observable<ShoppingListDetail> {
    return this.http.get<ShoppingListDetail>(`${this.baseUrl}/api/shopping-lists/${id}`);
  }

  create(req: CreateShoppingListRequest): Observable<ShoppingListDetail> {
    return this.http.post<ShoppingListDetail>(`${this.baseUrl}/api/shopping-lists`, req);
  }

  togglePurchased(listId: number, itemId: number, purchased: boolean): Observable<void> {
    return this.http.patch<void>(
      `${this.baseUrl}/api/shopping-lists/${listId}/items/${itemId}`,
      { purchased }
    );
  }

  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/api/shopping-lists/${id}`);
  }

  exportCsv(id: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/api/shopping-lists/${id}/export.csv`, {
      responseType: 'blob',
      observe: 'response'
    });
  }
}
