import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DashboardData } from '../../core/models/dashboard.model';
import { DashboardService } from '../../core/services/dashboard.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';
import { TimeAgoPipe } from '../../shared/pipes/time-ago.pipe';

@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [RouterLink, StatusBadge, StatePanel, TimeAgoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1 class="page-title">Dashboard</h1>
        <p class="page-subtitle">Live overview of registered Kubernetes clusters, applications, and deployment activity.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          {{ loading() ? 'Refreshing...' : 'Refresh' }}
        </button>
        <a routerLink="/deployments" class="btn btn-primary">New Deployment</a>
      </div>
    </div>

    @if (loading() && !data()) {
      <div class="card">
        <app-state-panel kind="loading" title="Loading dashboard metrics" message="Querying live KubePilot state from PostgreSQL..." />
      </div>
    } @else if (error() && !data()) {
      <div class="card">
        <app-state-panel kind="error" title="Could not load dashboard" [message]="error()!" (retry)="load()" />
      </div>
    } @else if (data(); as d) {
      @if (error()) {
        <div class="alert alert-error" role="alert">{{ error() }}</div>
      }

      <section class="metrics-grid" aria-label="Platform metrics">
        <a routerLink="/clusters" class="metric-card">
          <span class="metric-label">Total Clusters</span>
          <span class="metric-value">{{ d.summary.totalClusters }}</span>
          <span class="metric-sub">{{ d.summary.connectedClusters }} connected</span>
        </a>
        <a routerLink="/clusters" class="metric-card">
          <span class="metric-label">Connected Clusters</span>
          <span class="metric-value tone-success">{{ d.summary.connectedClusters }}</span>
          <span class="metric-sub">Reachable API servers</span>
        </a>
        <a routerLink="/applications" class="metric-card">
          <span class="metric-label">Total Applications</span>
          <span class="metric-value">{{ d.summary.totalApplications }}</span>
          <span class="metric-sub">Managed workloads</span>
        </a>
        <a routerLink="/deployments" class="metric-card">
          <span class="metric-label">Active Deployments</span>
          <span class="metric-value tone-info">{{ d.summary.activeDeployments }}</span>
          <span class="metric-sub">Pending, running, or succeeded</span>
        </a>
        <a routerLink="/deployments" class="metric-card">
          <span class="metric-label">Failed Deployments</span>
          <span class="metric-value" [class.tone-danger]="d.summary.failedDeployments > 0">{{ d.summary.failedDeployments }}</span>
          <span class="metric-sub">Failed or timed out</span>
        </a>
      </section>

      <div class="dashboard-grid section-gap">
        <section class="card">
          <div class="card-header">
            <h2 class="card-title">Cluster Health Summary</h2>
            <a routerLink="/clusters" class="card-link">Manage clusters</a>
          </div>
          @if (d.clusters.length === 0) {
            <app-state-panel
              kind="empty"
              title="No clusters registered"
              message="Register your local Kubernetes context to begin deploying workloads."
            >
              <a routerLink="/clusters" class="btn btn-primary btn-sm">Register cluster</a>
            </app-state-panel>
          } @else {
            <div class="table-wrap">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Cluster</th>
                    <th>Version</th>
                    <th>Status</th>
                    <th>Apps</th>
                    <th>Last Check</th>
                  </tr>
                </thead>
                <tbody>
                  @for (c of d.clusters; track c.id) {
                    <tr>
                      <td>
                        <a [routerLink]="['/clusters', c.id]" class="row-link">{{ c.name }}</a>
                        <div class="row-meta mono">{{ c.contextName }} · {{ c.defaultNamespace }}</div>
                      </td>
                      <td class="mono">{{ c.kubernetesVersion || '—' }}</td>
                      <td><app-status-badge [status]="c.status" /></td>
                      <td>{{ c.applicationCount }}</td>
                      <td class="text-muted">{{ c.lastHealthCheckAt | timeAgo }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>

        <section class="card">
          <div class="card-header">
            <h2 class="card-title">Application Status</h2>
            <a routerLink="/applications" class="card-link">Manage apps</a>
          </div>
          @if (d.applications.length === 0) {
            <app-state-panel
              kind="empty"
              title="No applications configured"
              message="Create an application definition to map a container image to a target cluster namespace."
            >
              <a routerLink="/applications" class="btn btn-primary btn-sm">Create application</a>
            </app-state-panel>
          } @else {
            <div class="table-wrap">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Application</th>
                    <th>Image</th>
                    <th>Status</th>
                    <th>Last Deploy</th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of d.applications; track a.id) {
                    <tr>
                      <td>
                        <a [routerLink]="['/applications', a.id]" class="row-link">{{ a.name }}</a>
                        <div class="row-meta">{{ a.clusterName }} · <span class="mono">{{ a.namespace }}</span></div>
                      </td>
                      <td class="mono">{{ a.containerImage }}:{{ a.defaultImageTag }}</td>
                      <td><app-status-badge [status]="a.status" /></td>
                      <td class="text-muted">{{ a.lastDeployedAt | timeAgo }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      </div>

      <section class="card section-gap">
        <div class="card-header">
          <h2 class="card-title">Recent Deployment Activity</h2>
          <a routerLink="/deployments" class="card-link">View all deployments</a>
        </div>
        @if (d.recentDeployments.length === 0) {
          <app-state-panel
            kind="empty"
            title="No deployments yet"
            message="Initiate a deployment from the Deployments view to roll out a real Kubernetes workload."
          >
            <a routerLink="/deployments" class="btn btn-primary btn-sm">Initiate deployment</a>
          </app-state-panel>
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Application</th>
                  <th>Cluster</th>
                  <th>Image</th>
                  <th>Namespace</th>
                  <th>Replicas</th>
                  <th>Status</th>
                  <th>Requested</th>
                </tr>
              </thead>
              <tbody>
                @for (dep of d.recentDeployments; track dep.id) {
                  <tr>
                    <td><a [routerLink]="['/deployments', dep.id]" class="row-link">{{ dep.applicationName }}</a></td>
                    <td>{{ dep.clusterName }}</td>
                    <td class="mono">{{ dep.image }}</td>
                    <td><span class="chip">{{ dep.namespace }}</span></td>
                    <td class="mono">{{ dep.readyReplicas }}/{{ dep.replicas }}</td>
                    <td><app-status-badge [status]="dep.status" /></td>
                    <td class="text-muted">{{ dep.requestedAt | timeAgo }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>
    }
  `,
  styles: [`
    .metrics-grid {
      display: grid;
      grid-template-columns: repeat(5, minmax(0, 1fr));
      gap: 14px;
    }
    .metric-card {
      background: var(--kp-surface);
      border: 1px solid var(--kp-border);
      border-radius: var(--kp-radius);
      padding: 18px 20px;
      display: flex;
      flex-direction: column;
      gap: 4px;
      box-shadow: var(--kp-shadow-sm);
      color: inherit;
      text-decoration: none;
      transition: border-color 0.15s ease, transform 0.15s ease;
    }
    .metric-card:hover {
      border-color: var(--kp-primary);
      transform: translateY(-1px);
      text-decoration: none;
    }
    .metric-label {
      font-size: 12px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: var(--kp-text-muted);
    }
    .metric-value {
      font-size: 30px;
      font-weight: 700;
      letter-spacing: -0.03em;
      line-height: 1.15;
      color: var(--kp-text);
    }
    .metric-value.tone-success { color: var(--kp-success); }
    .metric-value.tone-info { color: var(--kp-info); }
    .metric-value.tone-danger { color: var(--kp-danger); }
    .metric-sub {
      font-size: 12px;
      color: var(--kp-text-secondary);
    }
    .dashboard-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 18px;
    }
    .card-link {
      font-size: 13px;
      font-weight: 500;
    }
    .row-link {
      font-weight: 600;
      color: var(--kp-text);
    }
    .row-link:hover {
      color: var(--kp-primary);
    }
    .row-meta {
      font-size: 12px;
      color: var(--kp-text-muted);
      margin-top: 2px;
    }
    .text-muted {
      color: var(--kp-text-muted);
      white-space: nowrap;
    }
    @media (max-width: 1180px) {
      .metrics-grid { grid-template-columns: repeat(3, minmax(0, 1fr)); }
      .dashboard-grid { grid-template-columns: 1fr; }
    }
    @media (max-width: 640px) {
      .metrics-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
  `]
})
export class DashboardPage implements OnInit {
  private readonly dashboardService = inject(DashboardService);

  protected readonly data = signal<DashboardData | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.dashboardService.getDashboard().subscribe({
      next: result => {
        this.data.set(result);
        this.loading.set(false);
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });
  }
}
