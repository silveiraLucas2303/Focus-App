import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { FocusTask, TaskDetails, TaskFilters, TaskInput, TodayResult } from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  list(filters: TaskFilters) {
    const params = new HttpParams()
      .set('status', filters.status)
      .set('priority', filters.priority)
      .set('archived', String(filters.archived))
      .set('dateField', filters.dateField)
      .set('from', filters.from)
      .set('to', filters.to);
    return this.http.get<FocusTask[]>(`${this.base}/tasks`, { params });
  }

  today() { return this.http.get<TodayResult>(`${this.base}/today`); }
  details(id: string) { return this.http.get<TaskDetails>(`${this.base}/tasks/${id}`); }
  create(input: TaskInput) { return this.http.post<FocusTask>(`${this.base}/tasks`, input); }
  update(id: string, input: TaskInput) { return this.http.put<FocusTask>(`${this.base}/tasks/${id}`, input); }
  complete(id: string) { return this.http.post<FocusTask>(`${this.base}/tasks/${id}/complete`, {}); }
  reopen(id: string) { return this.http.post<FocusTask>(`${this.base}/tasks/${id}/reopen`, {}); }
  archive(id: string) { return this.http.post<FocusTask>(`${this.base}/tasks/${id}/archive`, {}); }
  restore(id: string) { return this.http.post<FocusTask>(`${this.base}/tasks/${id}/restore`, {}); }
  delete(id: string) { return this.http.delete<void>(`${this.base}/tasks/${id}`); }
}
