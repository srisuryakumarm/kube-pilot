import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AvailableClusterContext, Cluster } from '../../core/models/cluster.model';
import { ClusterService } from '../../core/services/cluster.service';
import { StatePanel } from '../../shared/components/state-panel/state-panel';
import { StatusBadge } from '../../shared/components/status-badge/status-badge';
import { TimeAgoPipe } from '../../shared/pipes/time-ago.pipe';

@Component({
  selector: 'app-clusters-list-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, StatusBadge, StatePanel, TimeAgoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1 class="page-title">Clusters</h1>
        <p class="page-subtitle">Register eligible Kubernetes contexts and monitor API server connectivity. Credentials are never stored.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">Refresh</button>
        <button type="button" class="btn btn-primary" (click)="toggleForm()">
          {{ showForm() ? 'Cancel' : 'Register Cluster' }}
        </button>
      </div>
    </div>

    @if (feedback()) {
      <div class="alert" [class.alert-success]="feedback()!.kind === 'success'" [class.alert-error]="feedback()!.kind === 'error'" role="status">
        {{ feedback()!.message }}
      </div>
    }

    @if (showForm()) {
      <section class="card form-card">
        <div class="card-header">
          <h2 class="card-title">Register Kubernetes Cluster</h2>
        </div>
        <div class="card-body">
          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            <div class="form-grid">
              <div class="form-field">
                <label for="cluster-name">Display Name *</label>
                <input id="cluster-name" type="text" formControlName="name" placeholder="e.g. Docker Desktop Local" />
                @if (form.controls.name.touched && form.controls.name.invalid) {
                  <span class="field-error">Cluster name is required (max 150 characters).</span>
                }
              </div>

              <div class="form-field">
                <label for="cluster-context">Kubernetes Context *</label>
                <input
                  id="cluster-context"
                  type="text"
                  formControlName="contextName"
                  list="discovered-contexts"
                  placeholder="e.g. docker-desktop"
                />
                <datalist id="discovered-contexts">
                  @for (ctx of contexts(); track ctx.contextName) {
                    <option [value]="ctx.contextName"></option>
                  }
                </datalist>
                <span class="field-hint">Must match a context name in the host kubeconfig.</span>
                @if (form.controls.contextName.touched && form.controls.contextName.invalid) {
                  <span class="field-error">Kubernetes context name is required.</span>
                }
              </div>

              <div class="form-field">
                <label for="cluster-namespace">Target Namespace *</label>
                <input id="cluster-namespace" type="text" formControlName="defaultNamespace" placeholder="kube-pilot-dev" />
                <span class="field-hint">Reserved namespaces (default, kube-system) are blocked.</span>
                @if (form.controls.defaultNamespace.touched && form.controls.defaultNamespace.invalid) {
                  <span class="field-error">Must be a valid DNS-1123 label (lowercase letters, digits, hyphens).</span>
                }
              </div>
            </div>

            <div class="form-actions">
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">
                {{ submitting() ? 'Registering & checking...' : 'Register & Verify Health' }}
              </button>
              <button type="button" class="btn btn-secondary" (click)="toggleForm()">Cancel</button>
            </div>
          </form>
        </div>
      </section>
    }

    <section class="card">
      <div class="card-header">
        <h2 class="card-title">Registered Clusters</h2>
      </div>
      @if (loading() && clusters().length === 0) {
        <app-state-panel kind="loading" title="Loading clusters" message="Fetching registered Kubernetes clusters..." />
      } @else if (error() && clusters().length === 0) {
        <app-state-panel kind="error" title="Failed to load clusters" [message]="error()!" (retry)="load()" />
      } @else if (clusters().length === 0) {
        <app-state-panel
          kind="empty"
          title="No clusters registered yet"
          message="Click Register Cluster to connect an eligible local Kubernetes context such as docker-desktop."
        />
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Context</th>
                <th>API Endpoint</th>
                <th>Namespace</th>
                <th>Version</th>
                <th>Status</th>
                <th>Last Health Check</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (cluster of clusters(); track cluster.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/clusters', cluster.id]" class="row-link">{{ cluster.name }}</a>
                    <div class="row-meta">{{ cluster.applicationCount }} app(s)</div>
                  </td>
                  <td class="mono">{{ cluster.contextName }}</td>
                  <td class="mono text-muted">{{ cluster.apiServerEndpoint || '—' }}</td>
                  <td><span class="chip">{{ cluster.defaultNamespace }}</span></td>
                  <td class="mono">{{ cluster.kubernetesVersion || '—' }}</td>
                  <td><app-status-badge [status]="cluster.status" /></td>
                  <td class="text-muted">{{ cluster.lastHealthCheckAt | timeAgo }}</td>
                  <td>
                    <div class="action-group">
                      <button
                        type="button"
                        class="btn btn-secondary btn-sm"
                        (click)="checkHealth(cluster)"
                        [disabled]="checkingId() === cluster.id"
                      >
                        {{ checkingId() === cluster.id ? 'Checking...' : 'Check Health' }}
                      </button>
                      <a [routerLink]="['/clusters', cluster.id]" class="btn btn-secondary btn-sm">Details</a>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>

    @if (contexts().length > 0) {
      <section class="card section-gap">
        <div class="card-header">
          <h2 class="card-title">Discovered Local Kubeconfig Contexts</h2>
        </div>
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Context</th>
                <th>API Server</th>
                <th>Active Context</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              @for (ctx of contexts(); track ctx.contextName) {
                <tr>
                  <td class="mono">{{ ctx.contextName }}</td>
                  <td class="mono text-muted">{{ ctx.apiServerEndpoint || '—' }}</td>
                  <td>{{ ctx.isCurrentContext ? 'Current' : 'Available' }}</td>
                  <td>
                    @if (ctx.alreadyRegistered) {
                      <app-status-badge status="Connected" />
                    } @else {
                      <button type="button" class="btn btn-secondary btn-sm" (click)="prefillContext(ctx)">
                        Use Context
                      </button>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    }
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
export class ClustersListPage implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly clusterService = inject(ClusterService);

  protected readonly clusters = signal<Cluster[]>([]);
  protected readonly contexts = signal<AvailableClusterContext[]>([]);
  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly checkingId = signal<string | null>(null);
  protected readonly showForm = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly feedback = signal<{ kind: 'success' | 'error'; message: string } | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    contextName: ['', [Validators.required, Validators.maxLength(200)]],
    defaultNamespace: ['kube-pilot-dev', [Validators.required, Validators.pattern(/^[a-z0-9]([-a-z0-9]*[a-z0-9])?$/), Validators.maxLength(63)]]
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
        this.loading.set(false);
      },
      error: (err: Error) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });

    this.clusterService.getAvailableContexts().subscribe({
      next: ctxs => this.contexts.set(ctxs),
      error: () => this.contexts.set([])
    });
  }

  protected toggleForm(): void {
    this.showForm.update(v => !v);
    this.feedback.set(null);
  }

  protected prefillContext(ctx: AvailableClusterContext): void {
    this.form.patchValue({
      name: ctx.contextName === 'docker-desktop' ? 'Docker Desktop Local' : ctx.contextName,
      contextName: ctx.contextName,
      defaultNamespace: 'kube-pilot-dev'
    });
    this.showForm.set(true);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.feedback.set(null);
    this.clusterService.create(this.form.getRawValue()).subscribe({
      next: created => {
        this.submitting.set(false);
        this.showForm.set(false);
        this.form.reset({ name: '', contextName: '', defaultNamespace: 'kube-pilot-dev' });
        this.feedback.set({
          kind: 'success',
          message: `Cluster '${created.name}' registered with status ${created.status}.`
        });
        this.load();
      },
      error: (err: Error) => {
        this.submitting.set(false);
        this.feedback.set({ kind: 'error', message: err.message });
      }
    });
  }

  protected checkHealth(cluster: Cluster): void {
    this.checkingId.set(cluster.id);
    this.feedback.set(null);
    this.clusterService.checkHealth(cluster.id).subscribe({
      next: res => {
        this.checkingId.set(null);
        this.feedback.set({
          kind: res.isReachable ? 'success' : 'error',
          message: res.message || `Health check returned ${res.status}.`
        });
        this.load();
      },
      error: (err: Error) => {
        this.checkingId.set(null);
        this.feedback.set({ kind: 'error', message: err.message });
      }
    });
  }
}
