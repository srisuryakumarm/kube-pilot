import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

@Component({
  selector: 'app-state-panel',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="state-panel" [class.state-error]="kind() === 'error'" role="status" aria-live="polite">
      @if (kind() === 'loading') {
        <div class="spinner" aria-hidden="true"></div>
      }
      <h3 class="state-title">{{ title() }}</h3>
      @if (message()) {
        <p class="state-message">{{ message() }}</p>
      }
      @if (kind() === 'error' && showRetry()) {
        <button type="button" class="btn btn-secondary btn-sm" (click)="retry.emit()">
          Retry
        </button>
      }
      <ng-content />
    </div>
  `,
  styles: [`
    .state-panel {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      text-align: center;
      padding: 40px 24px;
      gap: 10px;
      color: var(--kp-text-secondary);
    }
    .state-error {
      color: #991b1b;
    }
    .state-title {
      margin: 0;
      font-size: 15px;
      font-weight: 600;
      color: inherit;
    }
    .state-message {
      margin: 0;
      max-width: 480px;
      font-size: 13.5px;
      color: var(--kp-text-muted);
    }
    .state-error .state-message {
      color: #b91c1c;
    }
    .spinner {
      width: 24px;
      height: 24px;
      border-radius: 50%;
      border: 2.5px solid #cbd5e1;
      border-top-color: var(--kp-primary);
      animation: kp-spin 0.8s linear infinite;
    }
    @keyframes kp-spin {
      to { transform: rotate(360deg); }
    }
  `]
})
export class StatePanel {
  readonly kind = input<'loading' | 'error' | 'empty'>('empty');
  readonly title = input.required<string>();
  readonly message = input<string>('');
  readonly showRetry = input<boolean>(true);
  readonly retry = output<void>();
}
