import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApplicationItem } from '../../core/models/application.model';
import { Cluster } from '../../core/models/cluster.model';
import { ApplicationService } from '../../core/services/application.service';
import { ClusterService } from '../../core/services/cluster.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';
import { TimeAgoPipe } from '../../shared/pipes/time-ago.pipe';

@Component({
  selector: 'app-applications-list-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, StatusBadge, StatePanel, TimeAgoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1 class="page-title">Applications</h1>
        <p class="page-subtitle">Define container images, target ports, and namespace assignments for Kubernetes workloads.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">Refresh</button>
        <button type="button" class="btn btn-primary" (click)="toggleForm()" [disabled]="clusters().length === 0 && !showForm()">
          {{ showForm() ? 'Cancel' : 'Create Application' }}
        </button>
      </div>
    </div>

    @if (feedback()) {
      <div class="alert" [class.alert-success]="feedback()!.kind === 'success'" [class.alert-error]="feedback()!.kind === 'error'" role="status">
        {{ feedback()!.message }}
      </div>
    }

    @if (clusters().length === 0 && !loading()) {
      <div class="alert alert-info">
        Register a Kubernetes cluster in <a routerLink="/clusters">Clusters</a> before creating an application.
      </div>
    }

    @if (showForm()) {
      <section class="card form-card">
        <div class="card-header">
          <h2 class="card-title">Create Application</h2>
        </div>
        <div class="card-body">
          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            <div class="form-grid">
              <div class="form-field">
                <label for="app-name">Application Name *</label>
                <input id="app-name" type="text" formControlName="name" placeholder="e.g. nginx-demo" />
                @if (form.controls.name.touched && form.controls.name.invalid) {
                  <span class="field-error">Application name is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="app-cluster">Target Cluster *</label>
                <select id="app-cluster" formControlName="clusterId">
                  <option value="">Select a cluster...</option>
                  @for (c of clusters(); track c.id) {
                    <option [value]="c.id">{{ c.name }} ({{ c.contextName }})</option>
                  }
                </select>
                @if (form.controls.clusterId.touched && form.controls.clusterId.invalid) {
                  <span class="field-error">Please select a target cluster.</span>
                }
              </div>

              <div class="form-field">
                <label for="app-image">Container Image *</label>
                <input id="app-image" type="text" formControlName="containerImage" placeholder="nginx" />
                <span class="field-hint">Public image repository (e.g. nginx, ghcr.io/org/service).</span>
                @if (form.controls.containerImage.touched && form.controls.containerImage.invalid) {
                  <span class="field-error">Container image repository is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="app-tag">Default Image Tag *</label>
                <input id="app-tag" type="text" formControlName="defaultImageTag" placeholder="alpine" />
                @if (form.controls.defaultImageTag.touched && form.controls.defaultImageTag.invalid) {
                  <span class="field-error">Default image tag is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="app-port">Container Port *</label>
                <input id="app-port" type="number" formControlName="containerPort" min="1" max="65535" />
                @if (form.controls.containerPort.touched && form.controls.containerPort.invalid) {
                  <span class="field-error">Port must be between 1 and 65535.</span>
                }
              </div>

              <div class="form-field">
                <label for="app-namespace">Namespace *</label>
                <input id="app-namespace" type="text" formControlName="namespace" placeholder="kube-pilot-dev" />
                @if (form.controls.namespace.touched && form.controls.namespace.invalid) {
                  <span class="field-error">Must be a valid DNS-1123 label.</span>
                }
              </div>

              <div class="form-field full-span">
                <label for="app-repo">Repository URL (optional)</label>
                <input id="app-repo" type="url" formControlName="repositoryUrl" placeholder="https://github.com/org/repo" />
              </div>

              <div class="form-field full-span">
                <label for="app-desc">Description (optional)</label>
                <textarea id="app-desc" rows="2" formControlName="description" placeholder="Short description of the workload"></textarea>
              </div>
            </div>

            <div class="form-actions">
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">
                {{ submitting() ? 'Creating...' : 'Create Application' }}
              </button>
              <button type="button" class="btn btn-secondary" (click)="toggleForm()">Cancel</button>
            </div>
          </form>
        </div>
      </section>
    }

    <section class="card">
      <div class="card-header">
        <h2 class="card-title">Applications</h2>
      </div>
      @if (loading() && applications().length === 0) {
        <app-state-panel kind="loading" title="Loading applications" />
      } @else if (error() && applications().length === 0) {
        <app-state-panel kind="error" title="Failed to load applications" [message]="error()!" (retry)="load()" />
      } @else if (applications().length === 0) {
        <app-state-panel
          kind="empty"
          title="No applications yet"
          message="Create an application such as nginx-demo (image nginx:alpine, port 80) to initiate your first deployment."
        />
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Application</th>
                <th>Image</th>
                <th>Port</th>
                <th>Cluster</th>
                <th>Namespace</th>
                <th>Status</th>
                <th>Updated</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (app of applications(); track app.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/applications', app.id]" class="row-link">{{ app.name }}</a>
                    <div class="row-meta">{{ app.deploymentCount }} deployment(s)</div>
                  </td>
                  <td class="mono">{{ app.containerImage }}:{{ app.defaultImageTag }}</td>
                  <td class="mono">{{ app.containerPort }}</td>
                  <td>{{ app.clusterName }}</td>
                  <td><span class="chip">{{ app.namespace }}</span></td>
                  <td><app-status-badge [status]="app.status" /></td>
                  <td class="text-muted">{{ app.updatedAt | timeAgo }}</td>
                  <td>
                    <div class="action-group">
                      <a
                        routerLink="/deployments"
                        [queryParams]="{ applicationId: app.id, clusterId: app.clusterId }"
                        class="btn btn-primary btn-sm"
                      >
                        Deploy
                      </a>
                      <a [routerLink]="['/applications', app.id]" class="btn btn-secondary btn-sm">Details</a>
                    </div>
                  </td>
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
    .text-muted { color: var(--kp-text-muted); }
    .action-group { display: flex; gap: 6px; }
  `]
})
export class ApplicationsListPage implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly appService = inject(ApplicationService);
  private readonly clusterService = inject(ClusterService);

  protected readonly applications = signal<ApplicationItem[]>([]);
  protected readonly clusters = signal<Cluster[]>([]);
  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly showForm = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly feedback = signal<{ kind: 'success' | 'error'; message: string } | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    clusterId: ['', [Validators.required]],
    containerImage: ['nginx', [Validators.required, Validators.maxLength(500)]],
    defaultImageTag: ['alpine', [Validators.required, Validators.maxLength(128)]],
    containerPort: [80, [Validators.required, Validators.min(1), Validators.max(65535)]],
    namespace: ['kube-pilot-dev', [Validators.required, Validators.pattern(/^[a-z0-9]([-a-z0-9]*[a-z0-9])?$/), Validators.maxLength(63)]],
    repositoryUrl: [''],
    description: ['']
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.clusterService.getAll().subscribe({
      next: items => {
        this.clusters.set(items);
        if (!this.form.controls.clusterId.value && items.length === 1) {
          this.form.controls.clusterId.setValue(items[0].id);
        }
      },
      error: () => this.clusters.set([])
    });

    this.appService.getAll().subscribe({
      next: items => {
        this.applications.set(items);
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

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.submitting.set(true);
    this.feedback.set(null);
    this.appService.create({
      name: raw.name,
      clusterId: raw.clusterId,
      containerImage: raw.containerImage,
      defaultImageTag: raw.defaultImageTag,
      containerPort: Number(raw.containerPort),
      namespace: raw.namespace,
      repositoryUrl: raw.repositoryUrl || null,
      description: raw.description || null
    }).subscribe({
      next: created => {
        this.submitting.set(false);
        this.showForm.set(false);
        this.form.reset({
          name: '',
          clusterId: this.clusters()[0]?.id ?? '',
          containerImage: 'nginx',
          defaultImageTag: 'alpine',
          containerPort: 80,
          namespace: 'kube-pilot-dev',
          repositoryUrl: '',
          description: ''
        });
        this.feedback.set({
          kind: 'success',
          message: `Application '${created.name}' created.`
        });
        this.load();
      },
      error: (err: Error) => {
        this.submitting.set(false);
        this.feedback.set({ kind: 'error', message: err.message });
      }
    });
  }
}
