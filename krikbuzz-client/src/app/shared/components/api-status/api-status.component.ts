import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HealthService } from '../../../core/services/health.service';
import { ConnectionState } from '../../models/health-response.model';

@Component({
  selector: 'app-api-status',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="api-status" [class]="'api-status--' + state()" role="status" aria-live="polite">
      <span class="api-status__dot"></span>
      @switch (state()) {
        @case ('loading') { Checking API… }
        @case ('connected') { Connected }
        @case ('disconnected') { Disconnected }
      }
    </span>
    <button type="button" class="btn btn-sm btn-link text-secondary ms-2 p-0" (click)="check()">
      Retry
    </button>
  `,
  styles: [`
    .api-status { display: inline-flex; align-items: center; gap: .5rem; font-weight: 600; }
    .api-status__dot { width: .65rem; height: .65rem; border-radius: 50%; background: #adb5bd; }
    .api-status--connected { color: #2ecc71; }
    .api-status--connected .api-status__dot { background: #2ecc71; box-shadow: 0 0 8px #2ecc71; }
    .api-status--disconnected { color: #ff5c5c; }
    .api-status--disconnected .api-status__dot { background: #ff5c5c; box-shadow: 0 0 8px #ff5c5c; }
    .api-status--loading { color: #f5b942; }
    .api-status--loading .api-status__dot { background: #f5b942; animation: pulse 1s infinite; }
    @keyframes pulse { 50% { opacity: .25; } }
  `]
})
export class ApiStatusComponent {
  private readonly health = inject(HealthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly state = signal<ConnectionState>('loading');

  constructor() {
    this.check();
  }

  check(): void {
    this.health
      .checkConnection()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((s) => this.state.set(s));
  }
}
