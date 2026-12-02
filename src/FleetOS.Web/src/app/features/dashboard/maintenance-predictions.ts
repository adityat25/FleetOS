import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { column, DataRow } from '../../shared/records';
import { Pagination, Table } from '../../shared/table';
import { Loading, State } from '../../shared/ui';

interface MaintenancePrediction {
  vehicleId: string;
  vehicleNumber: string;
  predictedServiceDate: string;
  riskScore: number;
  predictionReason: string;
  estimatedRemainingKm: number;
  generatedAt: string;
}

@Component({
  selector: 'app-maintenance-predictions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Loading, Pagination, State, Table],
  styles: ':host { display: block; min-inline-size: 0; }',
  template: `
    <section class="card" aria-labelledby="maintenance-predictions-title">
      <header class="card-header">
        <div>
          <h2 id="maintenance-predictions-title">Maintenance predictions</h2>
          <p>Estimated service needs, highest risk first</p>
        </div>
      </header>
      @let data = predictions();
      @if (!data || data.state === 'loading') {
        <app-loading label="Loading maintenance predictions" />
      } @else if (data.state === 'error') {
        <app-state
          kind="error"
          title="Maintenance predictions unavailable"
          [message]="data.error"
          [retryable]="true"
          (retry)="reload()"
        />
      } @else {
        <app-table
          label="Vehicle maintenance predictions"
          [rows]="rows()"
          [columns]="columns"
          detailsBase="/fleet/vehicles"
          [sortable]="false"
          emptyMessage="Predictions appear after the maintenance job processes vehicles with odometer readings."
        />
        @if (data.data.totalRecords || data.data.pageNumber > 1) {
          <app-pagination
            [page]="data.data"
            (pageChange)="go($event)"
            (sizeChange)="resize($event)"
          />
        }
      }
    </section>
  `,
})
export class MaintenancePredictions {
  private readonly api = inject(Api);
  private readonly query = signal({ pageNumber: 1, pageSize: 10 });
  protected readonly predictions = toSignal(
    toObservable(this.query).pipe(
      switchMap(({ pageNumber, pageSize }) =>
        load(
          this.api.page<MaintenancePrediction>(
            'dashboard/maintenance-predictions',
            pageNumber,
            pageSize,
          ),
        ),
      ),
    ),
  );

  protected readonly rows = computed<readonly DataRow[]>(() => {
    const data = this.predictions();
    return data?.state === 'ready'
      ? data.data.items.map((prediction) => ({
          ...prediction,
          id: prediction.vehicleId,
          predictionReason: prediction.predictionReason.trim() || 'No concerns flagged.',
        }))
      : [];
  });

  protected readonly columns = [
    column('vehicleNumber', 'Vehicle'),
    column('predictionReason', 'Predicted concern'),
    column('riskScore', 'Risk score / 100', 'number'),
    column('predictedServiceDate', 'Estimated service date', 'date'),
    column('estimatedRemainingKm', 'Estimated km left', 'number'),
    column('generatedAt', 'Calculated', 'datetime'),
  ];

  protected go(pageNumber: number): void {
    this.query.update((query) => ({ ...query, pageNumber }));
  }

  protected resize(pageSize: number): void {
    this.query.set({ pageSize, pageNumber: 1 });
  }

  protected reload(): void {
    this.query.update((query) => ({ ...query }));
  }
}
