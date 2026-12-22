import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AvailableClusterContext,
  Cluster,
  ClusterHealthResult,
  CreateClusterRequest,
  UpdateClusterRequest
} from '../models/cluster.model';

@Injectable({ providedIn: 'root' })
export class ClusterService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/clusters`;

  getAll(): Observable<Cluster[]> {
    return this.http.get<Cluster[]>(this.baseUrl);
  }

  getById(id: string): Observable<Cluster> {
    return this.http.get<Cluster>(`${this.baseUrl}/${id}`);
  }

  getAvailableContexts(): Observable<AvailableClusterContext[]> {
    return this.http.get<AvailableClusterContext[]>(`${this.baseUrl}/contexts`);
  }

  create(request: CreateClusterRequest): Observable<Cluster> {
    return this.http.post<Cluster>(this.baseUrl, request);
  }

  update(id: string, request: UpdateClusterRequest): Observable<Cluster> {
    return this.http.put<Cluster>(`${this.baseUrl}/${id}`, request);
  }

  checkHealth(id: string): Observable<ClusterHealthResult> {
    return this.http.get<ClusterHealthResult>(`${this.baseUrl}/${id}/health`);
  }
}
