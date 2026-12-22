import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateDeploymentRequest, Deployment } from '../models/deployment.model';

@Injectable({ providedIn: 'root' })
export class DeploymentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/deployments`;

  getAll(filters?: { applicationId?: string; clusterId?: string; limit?: number }): Observable<Deployment[]> {
    let params = new HttpParams();
    if (filters?.applicationId) {
      params = params.set('applicationId', filters.applicationId);
    }
    if (filters?.clusterId) {
      params = params.set('clusterId', filters.clusterId);
    }
    if (filters?.limit) {
      params = params.set('limit', filters.limit.toString());
    }
    return this.http.get<Deployment[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<Deployment> {
    return this.http.get<Deployment>(`${this.baseUrl}/${id}`);
  }

  deploy(request: CreateDeploymentRequest): Observable<Deployment> {
    return this.http.post<Deployment>(this.baseUrl, request);
  }
}
