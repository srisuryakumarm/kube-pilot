import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApplicationDetail,
  ApplicationItem,
  CreateApplicationRequest,
  UpdateApplicationRequest
} from '../models/application.model';

@Injectable({ providedIn: 'root' })
export class ApplicationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/applications`;

  getAll(): Observable<ApplicationItem[]> {
    return this.http.get<ApplicationItem[]>(this.baseUrl);
  }

  getById(id: string): Observable<ApplicationDetail> {
    return this.http.get<ApplicationDetail>(`${this.baseUrl}/${id}`);
  }

  create(request: CreateApplicationRequest): Observable<ApplicationItem> {
    return this.http.post<ApplicationItem>(this.baseUrl, request);
  }

  update(id: string, request: UpdateApplicationRequest): Observable<ApplicationItem> {
    return this.http.put<ApplicationItem>(`${this.baseUrl}/${id}`, request);
  }
}
