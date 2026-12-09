import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { finalize, of, switchMap } from 'rxjs';
import { Api, readError } from '../../core/api';
import { Authorization, permission } from '../../core/access';
import { load } from '../../core/load-state';
import { Loading, Notifications, State } from '../../shared/ui';
import { serviceTypes } from '../records/catalog-fleet';
import type { MaintenanceConfiguration, MaintenanceStatus } from './maintenance.models';
import { MaintenanceThresholds } from './maintenance-thresholds';

@Component({
  selector: 'app-vehicle-maintenance',
  imports: [
    DecimalPipe,
    FormsModule,
    Loading,
    MaintenanceThresholds,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    State,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vehicle-maintenance.html',
  styles: `
    .maintenance-card {
      container-type: inline-size;
    }

    .template-summary {
      display: grid;
      gap: var(--space-1);
    }

    .maintenance-section {
      padding-block-start: var(--space-4);
      border-block-start: 1px solid var(--color-border);
    }

    .template-assignment,
    .override-fields {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      align-items: start;
      gap: var(--space-4);
    }

    .template-assignment button {
      justify-self: end;
    }

    mat-form-field {
      min-inline-size: 0;
    }

    @container (min-width: 28rem) {
      .template-assignment {
        grid-template-columns: minmax(0, 1fr) auto;
        align-items: center;
      }

      .override-fields {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .override-service,
      .override-reason {
        grid-column: 1 / -1;
      }
    }

    @container (min-width: 55rem) {
      .override-fields {
        grid-template-columns: minmax(0, 1.2fr) repeat(2, minmax(0, 0.75fr)) minmax(0, 1.6fr);
      }

      .override-service,
      .override-reason {
        grid-column: auto;
      }
    }
  `,
})
export class VehicleMaintenance {
  readonly vehicleId = input.required<string>();
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly refresh = signal(0);
  protected readonly canWrite = computed(() => this.auth.has(permission.write));
  protected readonly canReadStatus = computed(() => this.auth.has(permission.maintenancePredictions));
  protected readonly chosenTemplate = signal<string | null>(null);
  protected readonly service = signal<number | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly serviceTypes = serviceTypes;
  protected km: number | null = null;
  protected months: number | null = null;
  protected reason = '';
  private readonly query = computed(() => [this.vehicleId(), this.refresh()] as const);
  private readonly statusQuery = computed(() => this.canReadStatus() ? this.query() : null);
  protected readonly config = toSignal(toObservable(this.query).pipe(
    switchMap(([id]) => load(this.api.get<MaintenanceConfiguration>('vehicle-maintenance/' + id + '/configuration'))),
  ));
  protected readonly status = toSignal(toObservable(this.statusQuery).pipe(
    switchMap((query) => query ? load(this.api.get<MaintenanceStatus>('vehicle-maintenance/' + query[0] + '/status')) : of(null)),
  ));
  protected readonly intervals = computed(() => {
    const state = this.config();
    if (state?.state !== 'ready') return [];
    const inherited = state.data.template?.items ?? [];
    const overrides = state.data.overrides;
    return serviceTypes.flatMap(({ value }) => {
      const base = inherited.find((item) => item.serviceType === value);
      const custom = overrides.find((item) => item.serviceType === value);
      return base || custom ? [{
        serviceType: Number(value),
        km: custom?.intervalKm ?? base?.intervalKm ?? null,
        months: custom?.intervalMonths ?? base?.intervalMonths ?? null,
        kmSource: custom?.intervalKm != null ? 'Override' : 'Template',
        monthsSource: custom?.intervalMonths != null ? 'Override' : 'Template',
        reason: custom?.reason,
      }] : [];
    });
  });

  protected label(type: number): string {
    return serviceTypes.find((item) => item.value === type)?.label ?? 'Service';
  }

  protected selectService(type: number | null, config: MaintenanceConfiguration): void {
    this.service.set(type);
    const existing = config.overrides.find((item) => item.serviceType === type);
    this.km = existing?.intervalKm ?? null;
    this.months = existing?.intervalMonths ?? null;
    this.reason = existing?.reason ?? '';
  }

  protected hasOverride(config: MaintenanceConfiguration): boolean {
    return config.overrides.some((item) => item.serviceType === this.service());
  }

  protected assign(config: MaintenanceConfiguration): void {
    const id = this.chosenTemplate();
    if (id === null) return;
    this.save('assignment', { revision: config.revision, templateId: id || null }, 'Assignment saved.');
  }

  protected saveOverride(config: MaintenanceConfiguration): void {
    const service = this.service();
    const reason = this.reason.trim();
    if (service === null || (this.km === null && this.months === null) || !reason) return;
    this.save('overrides/' + service, {
      revision: config.revision, intervalKm: this.km, intervalMonths: this.months, reason,
    }, 'Override saved.');
  }

  protected removeOverride(config: MaintenanceConfiguration): void {
    this.save('overrides/' + this.service(), { revision: config.revision }, 'Override removed.');
  }

  protected reload(): void {
    this.chosenTemplate.set(null);
    this.service.set(null);
    this.refresh.update((value) => value + 1);
  }

  private save(path: string, body: object, success: string): void {
    if (this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    this.api.send('PUT', 'vehicle-maintenance/' + this.vehicleId() + '/' + path, body)
      .pipe(takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => { this.notifications.show(success); this.reload(); },
        error: (failure: unknown) => this.error.set(readError(failure).message),
      });
  }
}
