import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from './api.config';
import { RecipeListResponse, RecipesQuery } from '../models/recipe.models';

@Injectable({ providedIn: 'root' })
export class RecipesApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  list(query: RecipesQuery = {}): Observable<RecipeListResponse> {
    let params = new HttpParams();
    if (query.q) params = params.set('q', query.q);
    if (query.page) params = params.set('page', query.page);
    if (query.pageSize) params = params.set('pageSize', query.pageSize);
    for (const tag of query.tags ?? []) {
      params = params.append('tag', tag);
    }
    return this.http.get<RecipeListResponse>(`${this.baseUrl}/api/recipes`, { params });
  }
}
