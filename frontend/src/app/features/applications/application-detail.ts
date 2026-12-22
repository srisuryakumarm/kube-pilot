import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApplicationDetail } from '../../core/models/application.model';
import { ApplicationService } from '../../core/services/application.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';
import { TimeAgoPipe } from '../../shared/pipes/time-ago.pipe';

@Component({
  selector: 'app-application-detail-page',
  standalone: true,
  imports: [RouterLink, DatePipe, StatusBadge, StatePanel, TimeAgoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a routerLink="/applications" class="breadcrumb">← Back to Applications</a>

    @if (loading() && !app()) {
      <div class="card"><app-state-panel kind="loading" title="Loading application" /></div>
    } @else if (error() && !app()) {
      <div class="card"><app-state-panel kind="error" title="Could not load application" [message]="error()!" (retry)="load()" /></div>
    } @else if (app(); as a) {
      <div class="page-header">
        <div>
          <h1 class="page-title">{{ a.name }}</h1>
          <p class="page-subtitle">{{ a.description || 'Managed Kubernetes application' }}</p>
        </div>
        <div class="header-actions">
          <app-status-badge [status]="a.status" />
          <a
            routerLink="/deployments"
            [queryParams]="{ applicationId: a.id, clusterId: a.clusterId }"
            class="btn btn-primary"
          >
            Deploy New Version
          </a>
        </div>
      </div>

      <section class="card">
        <div class="card-header">
          <h2 class="card-title">Application Configuration</h2>
        </div>
        <div class="card-body">
          <div class="kv-grid">
            <div class="kv-item">
              <span class="kv-label">Container Image</span>
              <span class="kv-value mono">{{ a.containerImage }}:{{ a.defaultImageTag }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Container Port</span>
              <span class="kv-value mono">{{ a.containerPort }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Target Cluster</span>
              <span class="kv-value"><a [routerLink]="['/clusters', a.clusterId]">{{ a.clusterName }}</a></span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Namespace</span>
              <span class="kv-value"><span class="chip">{{ a.namespace }}</span></span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Repository</span>
              <span class="kv-value">
                @if (a.repositoryUrl) {
                  <a [href]="a.repositoryUrl" target="_blank" rel="noopener noreferrer">{{ a.repositoryUrl }}</a>
                } @else {
                  Not specified
                }
              </span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Last Updated</span>
              <span class="kv-value">{{ a.updatedAt | date:'medium' }}</span>
            </div>
          </div>
        </div>
      </section>

      <section class="card section-gap">
        <div class="card-header">
          <h2 class="card-title">Deployment History</h2>
        </div>
        @if (a.deployments.length === 0) {
          <app-state-panel
            kind="empty"
            title="No deployments recorded"
            message="Trigger a deployment to roll this application out to the cluster."
          />
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Image</th>
                  <th>Version</th>
                  <th>Replicas</th>
                  <th>Status</th>
                  <th>Requested</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                @for (dep of a.deployments; track dep.id) {
                  <tr>
                    <td class="mono">{{ dep.image }}</td>
                    <td class="mono">{{ dep.version }}</td>
                    <td class="mono">{{ dep.readyReplicas }}/{{ dep.replicas }}</td>
                    <td><app-status-badge [status]="dep.status" /></td>
                    <td class="text-muted">{{ dep.requestedAt | timeAgo }}</td>
                    <td><a [routerLink]="['/deployments', dep.id]" class="btn btn-secondary btn-sm">Details</a></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>
    }
  `,
  styles: [`.text-muted { color: var(--kp-text-muted); }`]
})
export class ApplicationDetailPage implements OnInit {
  private readonly appService = inject(ApplicationService);
  readonly id = input.required<string>();

  protected readonly app = signal<ApplicationDetail | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.appService.getById(this.id()).subscribe({
      next: data => {
        this.app.set(data);
        this.loading.set(false);
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });
  }
}
