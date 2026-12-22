import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Cluster, ClusterHealthResult } from '../../core/models/cluster.model';
import { ClusterService } from '../../core/services/cluster.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';

@Component({
  selector: 'app-cluster-detail-page',
  standalone: true,
  imports: [RouterLink, DatePipe, StatusBadge, StatePanel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a routerLink="/clusters" class="breadcrumb">← Back to Clusters</a>

    @if (loading() && !cluster()) {
      <div class="card">
        <app-state-panel kind="loading" title="Loading cluster details" />
      </div>
    } @else if (error() && !cluster()) {
      <div class="card">
        <app-state-panel kind="error" title="Could not load cluster" [message]="error()!" (retry)="load()" />
      </div>
    } @else if (cluster(); as c) {
      <div class="page-header">
        <div>
          <h1 class="page-title">{{ c.name }}</h1>
          <p class="page-subtitle mono">{{ c.contextName }} · namespace {{ c.defaultNamespace }}</p>
        </div>
        <div class="header-actions">
          <app-status-badge [status]="c.status" />
          <button type="button" class="btn btn-primary" (click)="runHealthCheck()" [disabled]="checking()">
            {{ checking() ? 'Checking...' : 'Check Connectivity' }}
          </button>
        </div>
      </div>

      @if (healthResult(); as hr) {
        <div class="alert" [class.alert-success]="hr.isReachable && hr.namespaceExists" [class.alert-error]="!hr.isReachable" [class.alert-info]="hr.isReachable && !hr.namespaceExists" role="status">
          <strong>{{ hr.status }}:</strong> {{ hr.message }}
        </div>
      }

      @if (error()) {
        <div class="alert alert-error" role="alert">{{ error() }}</div>
      }

      <section class="card">
        <div class="card-header">
          <h2 class="card-title">Cluster Metadata</h2>
        </div>
        <div class="card-body">
          <div class="kv-grid">
            <div class="kv-item">
              <span class="kv-label">Cluster ID</span>
              <span class="kv-value mono">{{ c.id }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Kubernetes Context</span>
              <span class="kv-value mono">{{ c.contextName }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">API Server Endpoint</span>
              <span class="kv-value mono">{{ c.apiServerEndpoint || 'Not reported' }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Kubernetes Version</span>
              <span class="kv-value mono">{{ c.kubernetesVersion || 'Unknown' }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Default Namespace</span>
              <span class="kv-value"><span class="chip">{{ c.defaultNamespace }}</span></span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Registered Applications</span>
              <span class="kv-value">{{ c.applicationCount }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Last Health Check</span>
              <span class="kv-value">{{ c.lastHealthCheckAt ? (c.lastHealthCheckAt | date:'medium') : 'Never' }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Registered At</span>
              <span class="kv-value">{{ c.createdAt | date:'medium' }}</span>
            </div>
          </div>
        </div>
      </section>

      <section class="card section-gap">
        <div class="card-header">
          <h2 class="card-title">Security Posture</h2>
        </div>
        <div class="card-body">
          <p class="security-note">
            KubePilot never persists kubeconfig files, client certificates, or bearer tokens in PostgreSQL.
            Connectivity resolves through host kubeconfig or future in-cluster service-account credentials scoped to allowed namespaces.
          </p>
        </div>
      </section>
    }
  `,
  styles: [`
    .security-note {
      margin: 0;
      color: var(--kp-text-secondary);
      font-size: 13.5px;
    }
  `]
})
export class ClusterDetailPage implements OnInit {
  private readonly clusterService = inject(ClusterService);
  readonly id = input.required<string>();

  protected readonly cluster = signal<Cluster | null>(null);
  protected readonly healthResult = signal<ClusterHealthResult | null>(null);
  protected readonly loading = signal(false);
  protected readonly checking = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.clusterService.getById(this.id()).subscribe({
      next: data => {
        this.cluster.set(data);
        this.loading.set(false);
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });
  }

  protected runHealthCheck(): void {
    this.checking.set(true);
    this.error.set(null);
    this.clusterService.checkHealth(this.id()).subscribe({
      next: result => {
        this.healthResult.set(result);
        this.checking.set(false);
        this.load();
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.checking.set(false);
      }
    });
  }
}
