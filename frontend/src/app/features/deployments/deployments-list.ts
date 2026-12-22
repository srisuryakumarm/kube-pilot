import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApplicationItem } from '../../core/models/application.model';
import { Cluster } from '../../core/models/cluster.model';
import { Deployment } from '../../core/models/deployment.model';
import { ApplicationService } from '../../core/services/application.service';
import { ClusterService } from '../../core/services/cluster.service';
import { DeploymentService } from '../../core/services/deployment.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';
import { TimeAgoPipe } from '../../shared/pipes/time-ago.pipe';

@Component({
  selector: 'app-deployments-list-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, StatusBadge, StatePanel, TimeAgoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1 class="page-title">Deployments</h1>
        <p class="page-subtitle">Roll out container images to registered Kubernetes clusters and track real pod readiness.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">Refresh</button>
        <button type="button" class="btn btn-primary" (click)="toggleForm()" [disabled]="applications().length === 0 && !showForm()">
          {{ showForm() ? 'Cancel' : 'New Deployment' }}
        </button>
      </div>
    </div>

    @if (feedback()) {
      <div class="alert" [class.alert-success]="feedback()!.kind === 'success'" [class.alert-error]="feedback()!.kind === 'error'" role="status">
        {{ feedback()!.message }}
        @if (feedback()!.deploymentId) {
          — <a [routerLink]="['/deployments', feedback()!.deploymentId]">View deployment details</a>
        }
      </div>
    }

    @if (applications().length === 0 && !loading()) {
      <div class="alert alert-info">
        Create an application in <a routerLink="/applications">Applications</a> before initiating a deployment.
      </div>
    }

    @if (showForm()) {
      <section class="card form-card">
        <div class="card-header">
          <h2 class="card-title">Initiate Kubernetes Deployment</h2>
        </div>
        <div class="card-body">
          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            <div class="form-grid">
              <div class="form-field">
                <label for="dep-app">Application *</label>
                <select id="dep-app" formControlName="applicationId" (change)="onApplicationChange()">
                  <option value="">Select an application...</option>
                  @for (app of applications(); track app.id) {
                    <option [value]="app.id">{{ app.name }} ({{ app.namespace }})</option>
                  }
                </select>
                @if (form.controls.applicationId.touched && form.controls.applicationId.invalid) {
                  <span class="field-error">Application is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="dep-cluster">Target Cluster *</label>
                <select id="dep-cluster" formControlName="clusterId">
                  <option value="">Select a cluster...</option>
                  @for (c of clusters(); track c.id) {
                    <option [value]="c.id">{{ c.name }} ({{ c.status }})</option>
                  }
                </select>
                @if (form.controls.clusterId.touched && form.controls.clusterId.invalid) {
                  <span class="field-error">Cluster is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="dep-image">Image Repository *</label>
                <input id="dep-image" type="text" formControlName="imageRepository" placeholder="nginx" />
                @if (form.controls.imageRepository.touched && form.controls.imageRepository.invalid) {
                  <span class="field-error">Image repository is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="dep-version">Image Tag / Version *</label>
                <input id="dep-version" type="text" formControlName="version" placeholder="alpine" />
                @if (form.controls.version.touched && form.controls.version.invalid) {
                  <span class="field-error">Version tag is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="dep-replicas">Replicas *</label>
                <input id="dep-replicas" type="number" formControlName="replicas" min="1" max="10" />
                @if (form.controls.replicas.touched && form.controls.replicas.invalid) {
                  <span class="field-error">Replicas must be between 1 and 10.</span>
                }
              </div>

              <div class="form-field">
                <label for="dep-timeout">Readiness Timeout (seconds) *</label>
                <input id="dep-timeout" type="number" formControlName="timeoutSeconds" min="10" max="600" />
                @if (form.controls.timeoutSeconds.touched && form.controls.timeoutSeconds.invalid) {
                  <span class="field-error">Timeout must be between 10 and 600 seconds.</span>
                }
              </div>
            </div>

            <div class="form-actions">
              <button type="submit" class="btn btn-primary" [disabled]="deploying()">
                {{ deploying() ? 'Deploying & waiting for readiness...' : 'Deploy to Kubernetes' }}
              </button>
              <button type="button" class="btn btn-secondary" (click)="toggleForm()" [disabled]="deploying()">Cancel</button>
            </div>
          </form>
        </div>
      </section>
    }

    <section class="card">
      <div class="card-header">
        <h2 class="card-title">Deployment History</h2>
      </div>
      @if (loading() && deployments().length === 0) {
        <app-state-panel kind="loading" title="Loading deployments" />
      } @else if (error() && deployments().length === 0) {
        <app-state-panel kind="error" title="Failed to load deployments" [message]="error()!" (retry)="load()" />
      } @else if (deployments().length === 0) {
        <app-state-panel
          kind="empty"
          title="No deployments executed yet"
          message="Select an application and click New Deployment to create a live Kubernetes Deployment and ClusterIP Service."
        />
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
                <th>Error</th>
                <th>Requested</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              @for (dep of deployments(); track dep.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/deployments', dep.id]" class="row-link">{{ dep.applicationName }}</a>
                    <div class="row-meta mono">{{ dep.kubernetesDeploymentName }}</div>
                  </td>
                  <td>{{ dep.clusterName }}</td>
                  <td class="mono">{{ dep.image }}</td>
                  <td><span class="chip">{{ dep.namespace }}</span></td>
                  <td class="mono">{{ dep.readyReplicas }}/{{ dep.replicas }}</td>
                  <td><app-status-badge [status]="dep.status" /></td>
                  <td [class]="dep.errorMessage ? 'error-cell' : 'text-muted'">{{ dep.errorMessage || '—' }}</td>
                  <td class="text-muted">{{ dep.requestedAt | timeAgo }}</td>
                  <td><a [routerLink]="['/deployments', dep.id]" class="btn btn-secondary btn-sm">Details</a></td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `,
  styles: [`
    .form-card { margin-bottom: 20px; }
    .row-link { font-weight: 600; color: var(--kp-text); }
    .row-link:hover { color: var(--kp-primary); }
    .row-meta { font-size: 12px; color: var(--kp-text-muted); margin-top: 2px; }
    .text-muted { color: var(--kp-text-muted); white-space: nowrap; }
    .error-cell { max-width: 240px; font-size: 12.5px; color: var(--kp-danger); word-break: break-word; }
  `]
})
export class DeploymentsListPage implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly deploymentService = inject(DeploymentService);
  private readonly appService = inject(ApplicationService);
  private readonly clusterService = inject(ClusterService);

  protected readonly deployments = signal<Deployment[]>([]);
  protected readonly applications = signal<ApplicationItem[]>([]);
  protected readonly clusters = signal<Cluster[]>([]);
  protected readonly loading = signal(false);
  protected readonly deploying = signal(false);
  protected readonly showForm = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly feedback = signal<{ kind: 'success' | 'error'; message: string; deploymentId?: string } | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    applicationId: ['', [Validators.required]],
    clusterId: ['', [Validators.required]],
    imageRepository: ['', [Validators.required, Validators.maxLength(500)]],
    version: ['', [Validators.required, Validators.maxLength(128)]],
    replicas: [1, [Validators.required, Validators.min(1), Validators.max(10)]],
    timeoutSeconds: [120, [Validators.required, Validators.min(10), Validators.max(600)]]
  });

  ngOnInit(): void {
    const qpAppId = this.route.snapshot.queryParamMap.get('applicationId');
    const qpClusterId = this.route.snapshot.queryParamMap.get('clusterId');
    if (qpAppId) {
      this.form.controls.applicationId.setValue(qpAppId);
      this.showForm.set(true);
    }
    if (qpClusterId) {
      this.form.controls.clusterId.setValue(qpClusterId);
    }
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.clusterService.getAll().subscribe({
      next: items => this.clusters.set(items),
      error: () => this.clusters.set([])
    });

    this.appService.getAll().subscribe({
      next: items => {
        this.applications.set(items);
        if (this.form.controls.applicationId.value) {
          this.onApplicationChange();
        }
      },
      error: () => this.applications.set([])
    });

    this.deploymentService.getAll({ limit: 50 }).subscribe({
      next: items => {
        this.deployments.set(items);
        this.loading.set(false);
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });
  }

  protected toggleForm(): void {
    this.showForm.update(v => !v);
    this.feedback.set(null);
  }

  protected onApplicationChange(): void {
    const appId = this.form.controls.applicationId.value;
    const selected = this.applications().find(a => a.id === appId);
    if (selected) {
      this.form.patchValue({
        clusterId: selected.clusterId,
        imageRepository: selected.containerImage,
        version: selected.defaultImageTag
      });
    }
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.deploying.set(true);
    this.feedback.set(null);

    this.deploymentService.deploy({
      applicationId: raw.applicationId,
      clusterId: raw.clusterId,
      imageRepository: raw.imageRepository,
      version: raw.version,
      replicas: Number(raw.replicas),
      timeoutSeconds: Number(raw.timeoutSeconds)
    }).subscribe({
      next: dep => {
        this.deploying.set(false);
        this.showForm.set(false);
        this.feedback.set({
          kind: dep.status === 'Succeeded' ? 'success' : 'error',
          message: dep.status === 'Succeeded'
            ? `Deployment '${dep.kubernetesDeploymentName}' (${dep.image}) succeeded (${dep.readyReplicas}/${dep.replicas} ready).`
            : `Deployment '${dep.kubernetesDeploymentName}' ended with status ${dep.status}: ${dep.errorMessage ?? 'Check deployment details.'}`,
          deploymentId: dep.id
        });
        this.load();
      },
      error: (err: Error) => {
        this.deploying.set(false);
        this.feedback.set({ kind: 'error', message: err.message });
      }
    });
  }
}
