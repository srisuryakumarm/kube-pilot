import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Deployment } from '../../core/models/deployment.model';
import { DeploymentService } from '../../core/services/deployment.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';

@Component({
  selector: 'app-deployment-detail-page',
  standalone: true,
  imports: [RouterLink, DatePipe, StatusBadge, StatePanel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a routerLink="/deployments" class="breadcrumb">← Back to Deployments</a>

    @if (loading() && !deployment()) {
      <div class="card"><app-state-panel kind="loading" title="Loading deployment details" /></div>
    } @else if (error() && !deployment()) {
      <div class="card"><app-state-panel kind="error" title="Could not load deployment" [message]="error()!" (retry)="load()" /></div>
    } @else if (deployment(); as dep) {
      <div class="page-header">
        <div>
          <h1 class="page-title">{{ dep.applicationName }} · {{ dep.version }}</h1>
          <p class="page-subtitle mono">{{ dep.image }} → {{ dep.clusterName }} / {{ dep.namespace }}</p>
        </div>
        <div class="header-actions">
          <app-status-badge [status]="dep.status" />
          <button type="button" class="btn btn-secondary" (click)="load()">Refresh</button>
        </div>
      </div>

      @if (dep.errorMessage) {
        <div class="alert alert-error" role="alert">
          <strong>Failure diagnostics:</strong> {{ dep.errorMessage }}
        </div>
      }

      <section class="card">
        <div class="card-header">
          <h2 class="card-title">Deployment Record</h2>
        </div>
        <div class="card-body">
          <div class="kv-grid">
            <div class="kv-item">
              <span class="kv-label">Deployment ID</span>
              <span class="kv-value mono">{{ dep.id }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Application</span>
              <span class="kv-value"><a [routerLink]="['/applications', dep.applicationId]">{{ dep.applicationName }}</a></span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Cluster</span>
              <span class="kv-value"><a [routerLink]="['/clusters', dep.clusterId]">{{ dep.clusterName }}</a></span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Namespace</span>
              <span class="kv-value"><span class="chip">{{ dep.namespace }}</span></span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Kubernetes Deployment</span>
              <span class="kv-value mono">{{ dep.kubernetesDeploymentName }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">ClusterIP Service</span>
              <span class="kv-value mono">{{ dep.serviceName || '—' }}@if (dep.servicePort) {:{{ dep.servicePort }}}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Image Reference</span>
              <span class="kv-value mono">{{ dep.image }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Replicas Ready</span>
              <span class="kv-value mono">{{ dep.readyReplicas }} / {{ dep.replicas }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Requested At</span>
              <span class="kv-value">{{ dep.requestedAt | date:'medium' }}</span>
            </div>
            <div class="kv-item">
              <span class="kv-label">Completed At</span>
              <span class="kv-value">{{ dep.completedAt ? (dep.completedAt | date:'medium') : 'In progress' }}</span>
            </div>
          </div>
        </div>
      </section>

      <section class="card section-gap">
        <div class="card-header">
          <h2 class="card-title">Verify in Kubernetes</h2>
        </div>
        <div class="card-body">
          <pre class="code-block"><code>{{ kubectlCommands() }}</code></pre>
        </div>
      </section>
    }
  `
})
export class DeploymentDetailPage implements OnInit {
  private readonly deploymentService = inject(DeploymentService);
  readonly id = input.required<string>();

  protected readonly deployment = signal<Deployment | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly kubectlCommands = computed(() => {
    const dep = this.deployment();
    if (!dep) {
      return '';
    }
    const svc = dep.serviceName || dep.kubernetesDeploymentName;
    const port = dep.servicePort || dep.containerPort;
    return [
      `kubectl get deployments -n ${dep.namespace}`,
      `kubectl get pods -n ${dep.namespace} -l app.kubernetes.io/name=${dep.kubernetesDeploymentName}`,
      `kubectl get services -n ${dep.namespace}`,
      `# Access locally via port-forward:`,
      `kubectl port-forward -n ${dep.namespace} svc/${svc} 8081:${port}`
    ].join('\n');
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.deploymentService.getById(this.id()).subscribe({
      next: data => {
        this.deployment.set(data);
        this.loading.set(false);
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });
  }
}
