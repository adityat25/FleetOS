import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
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
  imports: [DecimalPipe, FormsModule, Loading, MaintenanceThresholds, MatButtonModule, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card card-padding stack" aria-labelledby="vehicle-maintenance-title">
      <h2 id="vehicle-maintenance-title">Maintenance schedule</h2>
      @let configuration = config();
      @if (configuration && configuration.state === 'ready') {
        @let saved = configuration.data;
        @if (saved.template; as template) {
          <p>{{ template.manufacturer }} {{ template.model }} · Version {{ template.version }}@if (!template.isActive) { · Inactive }</p>
          <p>Source {{ template.sourceReference }}</p>
        } @else {
          <p>No template assigned.</p>
        }
        @if (canWrite()) {
          @if (saved.matches.length || saved.template) {
            <form class="cluster" (ngSubmit)="assign(saved)">
              <label>
                Maintenance template
                <select name="template" [ngModel]="chosenTemplate() ?? saved.template?.id ?? ''"
                  (ngModelChange)="chosenTemplate.set($event)" [disabled]="busy()">
                  <option value="">No template</option>
                  @if (saved.template && !saved.template.isActive) {
                    <option [value]="saved.template.id">Current inactive template · v{{ saved.template.version }}</option>
                  }
                  @for (template of saved.matches; track template.id) {
                    <option [value]="template.id">
                      {{ template.manufacturer }} {{ template.model }} · v{{ template.version }} ·
                      {{ template.engineVariant || 'Any engine' }} · {{ template.operatingProfile || 'Any duty profile' }} ·
                      {{ template.modelYearFrom ?? 'Any year' }}–{{ template.modelYearTo ?? 'Any year' }} · {{ template.sourceReference }}
                    </option>
                  }
                </select>
              </label>
              <button mat-stroked-button type="submit" [disabled]="busy() || chosenTemplate() === null">Confirm assignment</button>
            </form>
          } @else {
            <p>No published templates match this vehicle’s make, model, and applicability.</p>
          }
        }
        @if (intervals().length) {
          <div class="stack">
            <h3>Effective intervals</h3>
            <dl class="detail-grid">
              @for (row of intervals(); track row.serviceType) {
                <div>
                  <dt>{{ label(row.serviceType) }}</dt>
                  @if (row.km !== null) {
                    <dd>{{ row.km | number }} km · {{ row.kmSource }}</dd>
                  }
                  @if (row.months !== null) {
                    <dd>{{ row.months }} months · {{ row.monthsSource }}</dd>
                  }
                  @if (row.reason) {
                    <dd>{{ row.reason }}</dd>
                  }
                </div>
              }
            </dl>
          </div>
        }
        @if (canWrite()) {
          <form class="stack" (ngSubmit)="saveOverride(saved)">
            <h3>Vehicle interval override</h3>
            <div class="cluster">
              <label>Service
                <select name="service" [ngModel]="service()" (ngModelChange)="selectService($event, saved)" required>
                  <option [ngValue]="null">Choose a service</option>
                  @for (type of serviceTypes; track type.value) { <option [ngValue]="type.value">{{ type.label }}</option> }
                </select>
              </label>
              <label>Kilometres
                <input type="number" name="km" min="1" step="1" [(ngModel)]="km" placeholder="Inherit" />
              </label>
              <label>Months
                <input type="number" name="months" min="1" step="1" [(ngModel)]="months" placeholder="Inherit" />
              </label>
              <label>Reason
                <input name="reason" maxlength="500" [(ngModel)]="reason" [required]="km !== null || months !== null" />
              </label>
            </div>
            <div class="form-actions">
              <button mat-stroked-button type="submit" [disabled]="busy() || service() === null || (km === null && months === null)">
                Save override
              </button>
              @if (hasOverride(saved)) {
                <button mat-stroked-button type="button" [disabled]="busy()" (click)="removeOverride(saved)">Remove override</button>
              }
            </div>
          </form>
        }
      } @else if (configuration && configuration.state === 'error') {
        <app-state kind="error" title="Maintenance configuration unavailable" [message]="configuration.error" [retryable]="true" (retry)="reload()" />
      } @else {
        <app-loading label="Loading maintenance configuration" />
      }
      @if (error()) {
        <p class="alert alert-error" role="alert">{{ error() }}</p>
      }

      @if (canReadStatus()) {
        <h3>Service due thresholds</h3>
        @let due = status();
        @if (due && due.state === 'ready') {
          @if (due.data.status === 'Stale') {
            <p role="status">Maintenance inputs changed. A recalculation is pending.</p>
          } @else if (due.data.status === 'No schedule') {
            <p>No recurring maintenance intervals or workshop targets are recorded.</p>
          }
          <app-maintenance-thresholds [services]="due.data.services" />
        } @else if (due && due.state === 'error') {
          <app-state kind="error" title="Maintenance status unavailable" [message]="due.error" [retryable]="true" (retry)="reload()" />
        } @else {
          <app-loading label="Loading service due thresholds" />
        }
      }
    </section>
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
    this.save('overrides/' + this.service(), {
      revision: config.revision, intervalKm: this.km, intervalMonths: this.months, reason: this.reason,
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
