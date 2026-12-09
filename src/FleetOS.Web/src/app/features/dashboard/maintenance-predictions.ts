import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { HttpErrorResponse } from '@angular/common/http';
import { of, switchMap } from 'rxjs';
import { Api } from '../../core/api';
import { load, retainWhileLoading } from '../../core/load-state';
import type { DataRow } from '../../shared/models/records.model';
import { column } from '../../shared/records';
import { Pagination, Table } from '../../shared/table';
import { Loading, State } from '../../shared/ui';
import type { MaintenancePrediction } from './models/maintenance-prediction.model';
import type { ServicePrediction } from '../maintenance/maintenance.models';
import { MaintenanceThresholds } from '../maintenance/maintenance-thresholds';

@Component({
  selector: 'app-maintenance-predictions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Loading, MaintenanceThresholds, MatProgressBarModule, Pagination, State, Table],
  styles: ':host { display: block; min-inline-size: 0; }',
  template: `
    <section class="card" aria-labelledby="maintenance-predictions-title">
      @let schedule = scheduled();
      <header class="card-header">
        <div>
          <h2 id="maintenance-predictions-title">Maintenance predictions</h2>
          <p>{{ legacyEnabled() ? 'Estimated service needs, highest risk first' : 'Most urgent service per vehicle' }}</p>
        </div>
      </header>
      @if (schedule && schedule.state === 'ready') {
        @if (schedule.data.length) {
          <div class="card-padding"><app-maintenance-thresholds [services]="schedule.data" [showVehicle]="true" /></div>
        } @else {
          <app-state title="No scheduled service results yet" message="Results appear after the maintenance job processes service schedules and workshop records." />
        }
      } @else if (!legacyEnabled()) {
        @if (schedule && schedule.state === 'error') {
          <app-state kind="error" title="Maintenance schedules unavailable" [message]="schedule.error" [retryable]="true" (retry)="reloadSchedule()" />
        } @else {
          <app-loading label="Loading maintenance schedules" />
        }
      } @else {
      @let data = predictions();
      @let visiblePage = page();
      @if (data && data.state === 'error') {
        <app-state
          kind="error"
          title="Maintenance predictions unavailable"
          [message]="data.error"
          [retryable]="true"
          (retry)="reload()"
        />
      } @else if (!visiblePage) {
        <app-loading label="Loading maintenance predictions" />
      } @else {
        @if (data?.state === 'loading') {
          <mat-progress-bar mode="indeterminate" aria-label="Updating maintenance predictions" />
        }
        <app-table
          label="Vehicle maintenance predictions"
          [rows]="rows()"
          [columns]="columns"
          detailsBase="/fleet/vehicles"
          [sortable]="false"
          emptyMessage="Estimates appear after the maintenance job processes saved vehicle records."
        />
        @if (visiblePage.totalRecords || visiblePage.pageNumber > 1) {
          <app-pagination
            [page]="visiblePage"
            (pageChange)="go($event)"
            (sizeChange)="resize($event)"
          />
        }
      }
      }
    </section>
  `,
})
export class MaintenancePredictions {
  private readonly api = inject(Api);
  private readonly query = signal({ pageNumber: 1, pageSize: 10 });
  private readonly refreshSchedule = signal(0);
  protected readonly scheduled = toSignal(toObservable(this.refreshSchedule).pipe(
    switchMap(() => load(this.api.get<readonly ServicePrediction[]>('vehicle-maintenance/overview'))),
  ));
  protected readonly legacyEnabled = computed(() => {
    const state = this.scheduled();
    return state?.state === 'error' && state.cause instanceof HttpErrorResponse && state.cause.status === 404;
  });
  private readonly legacyQuery = computed(() => this.legacyEnabled() ? this.query() : null);
  protected readonly predictions = toSignal(
    toObservable(this.legacyQuery).pipe(
      switchMap((query) => query ?
        load(
          this.api.page<MaintenancePrediction>(
            'dashboard/maintenance-predictions',
            query.pageNumber,
            query.pageSize,
          ),
        ) : of(null),
      ),
    ),
  );

  protected readonly page = retainWhileLoading(this.predictions);
  protected readonly rows = computed<readonly DataRow[]>(() =>
    this.page()?.items.map((prediction) => ({
      ...prediction,
      id: prediction.vehicleId,
      predictedServiceDate: prediction.predictedServiceDate?.slice(0, 10) ?? null,
      status: prediction.isStale
        ? 'Needs recalculation'
        : prediction.riskScore === null
          ? 'Insufficient data'
          : 'Estimate available',
      predictionReason: prediction.predictionReason.trim() || 'No concerns flagged.',
    })) ?? [],
  );

  protected readonly columns = [
    column('vehicleNumber', 'Vehicle'),
    column('status', 'Status'),
    column('predictionReason', 'Predicted concern'),
    column('riskScore', 'Risk score / 100', 'number'),
    column('predictedServiceDate', 'Estimated service date', 'date'),
    column('estimatedRemainingKm', 'Estimated km left', 'number'),
    column('odometerReadingDate', 'Latest odometer reading', 'datetime'),
    column('generatedAt', 'Calculated', 'datetime'),
  ];

  protected go(pageNumber: number): void {
    this.query.update((query) => ({ ...query, pageNumber }));
  }

  protected resize(pageSize: number): void {
    this.query.set({ pageSize, pageNumber: 1 });
  }

  protected reloadSchedule(): void {
    this.refreshSchedule.update((value) => value + 1);
  }

  protected reload(): void {
    this.query.update((query) => ({ ...query }));
  }
}
