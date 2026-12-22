import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

type BadgeTone = 'success' | 'warning' | 'danger' | 'info' | 'neutral';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="status-badge" [class]="'status-badge tone-' + tone()" [attr.aria-label]="'Status: ' + status()">
      <span class="status-dot" [class.pulsing]="isPulsing()" aria-hidden="true"></span>
      <span>{{ status() }}</span>
    </span>
  `,
  styles: [`
    .status-badge {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 3px 10px;
      border-radius: 999px;
      font-size: 12px;
      font-weight: 600;
      border: 1px solid transparent;
      white-space: nowrap;
    }
    .status-dot {
      width: 7px;
      height: 7px;
      border-radius: 50%;
      background: currentColor;
    }
    .pulsing {
      animation: kp-pulse 1.4s ease-in-out infinite;
    }
    .tone-success {
      background: var(--kp-success-bg);
      color: var(--kp-success);
      border-color: var(--kp-success-border);
    }
    .tone-warning {
      background: var(--kp-warning-bg);
      color: var(--kp-warning);
      border-color: var(--kp-warning-border);
    }
    .tone-danger {
      background: var(--kp-danger-bg);
      color: var(--kp-danger);
      border-color: var(--kp-danger-border);
    }
    .tone-info {
      background: var(--kp-info-bg);
      color: var(--kp-info);
      border-color: var(--kp-info-border);
    }
    .tone-neutral {
      background: #f1f5f9;
      color: #475569;
      border-color: #cbd5e1;
    }
    @keyframes kp-pulse {
      0%, 100% { opacity: 1; transform: scale(1); }
      50% { opacity: 0.45; transform: scale(0.85); }
    }
  `]
})
export class StatusBadge {
  readonly status = input.required<string>();

  protected readonly tone = computed<BadgeTone>(() => {
    switch (this.status().toLowerCase()) {
      case 'connected':
      case 'deployed':
      case 'succeeded':
      case 'healthy':
      case 'ready':
        return 'success';
      case 'degraded':
      case 'timedout':
      case 'pending':
        return 'warning';
      case 'failed':
      case 'disconnected':
      case 'unhealthy':
        return 'danger';
      case 'inprogress':
      case 'deploying':
        return 'info';
      default:
        return 'neutral';
    }
  });

  protected readonly isPulsing = computed(() => {
    const s = this.status().toLowerCase();
    return s === 'inprogress' || s === 'deploying' || s === 'pending';
  });
}
