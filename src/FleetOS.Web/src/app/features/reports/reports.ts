import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';
import { map, switchMap } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { Column, column as c, DataRow, valueLabel } from '../../shared/records';
import { Table } from '../../shared/table';
import { Loading, PageHeader, State } from '../../shared/ui';
import { Report, reportLinks } from './report-links';

const columns: Record<Report['key'], readonly Column[]> = {
  'fuel-consumption': [
    c('vehicleNumber', 'Vehicle'),
    c('totalDistanceKm', 'Distance (km)'),
    c('totalFuelLiters', 'Fuel (L)'),
    c('mileageKmPerLiter', 'Mileage (km/L)'),
  ],
  'driver-scores': [
    c('driverName', 'Driver'),
    c('completedTrips'),
    c('breakdownCount', 'Breakdowns'),
    c('totalDistanceKm', 'Distance (km)'),
    c('fuelEfficiency', 'Fuel efficiency (km/L)'),
    c('score'),
  ],
  'fuel-cost': [
    c('vehicleNumber', 'Vehicle'),
    c('totalFuelCost', 'Total fuel cost', 'money'),
    c('fuelCostPerKm', 'Fuel cost per km', 'money'),
  ],
  'trip-profitability': [
    c('tripNumber', 'Trip'),
    c('customerName', 'Customer'),
    c('revenue', 'Revenue', 'money'),
    c('expense', 'Expenses', 'money'),
    c('profit', 'Profit', 'money'),
    c('profitMargin', 'Margin', 'percentage'),
  ],
  'fleet-kpis': [
    c('averageMileage', 'Average mileage (km/L)'),
    c('averageProfitMargin', 'Average profit margin', 'percentage'),
    c('fleetUtilizationPercentage', 'Fleet utilization', 'percentage'),
    c('revenuePerVehicle', 'Revenue per vehicle', 'money'),
  ],
  'monthly-profit': [
    { ...c('monthLabel', 'Month'), sortKey: 'id' },
    c('revenue', 'Revenue', 'money'),
    c('expense', 'Expenses', 'money'),
    c('profit', 'Profit', 'money'),
  ],
  revenue: [{ ...c('monthLabel', 'Month'), sortKey: 'id' }, c('amount', 'Revenue', 'money')],
};
const rowKeys: Partial<Record<Report['key'], string>> = {
  'fuel-consumption': 'vehicleId',
  'fuel-cost': 'vehicleId',
  'driver-scores': 'driverId',
  'trip-profitability': 'tripId',
};
const detailRoutes: Partial<Record<Report['key'], string>> = {
  'fuel-consumption': '/fleet/vehicles',
  'fuel-cost': '/fleet/vehicles',
  'driver-scores': '/people/drivers',
  'trip-profitability': '/dispatch/trips',
};
const month = new Intl.DateTimeFormat('en-IN', { month: 'short', year: 'numeric' });

function reportRows(report: Report, response: object | readonly object[]): readonly DataRow[] {
  const entries = Array.isArray(response)
    ? (response as readonly Record<string, unknown>[])
    : [response as Record<string, unknown>];
  if (report.key === 'monthly-profit')
    return entries.map((row) => ({
      ...row,
      id: row['year'] + '-' + String(row['month']),
      monthLabel: month.format(new Date(Number(row['year']), Number(row['month']) - 1, 1)),
    }));
  if (report.key === 'revenue')
    return entries
      .map((row) => {
        const [m, y] = String(row['month']).split('/').map(Number);
        return {
          ...row,
          id: y + '-' + String(m).padStart(2, '0'),
          monthLabel: month.format(new Date(y, m - 1, 1)),
        };
      })
      .sort((first, second) => first.id.localeCompare(second.id));
  const key = rowKeys[report.key];
  return entries.map((row, index) => ({ ...row, id: key ? String(row[key]) : String(index) }));
}

@Component({
  selector: 'app-revenue-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <figure class="card card-padding">
      <figcaption class="card-title">
        <h2>Monthly revenue</h2>
        <p>{{ chart().length }} most recent reporting months</p>
      </figcaption>
      <svg
        class="chart"
        viewBox="0 0 640 190"
        role="img"
        aria-label="Monthly revenue bar chart. Exact values are in the table below."
      >
        <path class="chart-grid" d="M16 30H624 M16 72H624 M16 114H624 M16 156H624" />
        @for (bar of chart(); track bar.id) {
          <rect
            class="chart-fill"
            [attr.x]="bar.x"
            [attr.y]="156 - bar.height"
            [attr.width]="bar.width"
            [attr.height]="bar.height"
            rx="4"
          >
            <title>{{ bar.label }} {{ amount(bar.value) }}</title>
          </rect>
          <text class="chart-label" [attr.x]="bar.x + bar.width / 2" y="176" text-anchor="middle">
            {{ bar.label }}
          </text>
        }
      </svg>
    </figure>
  `,
})
export class RevenueChart {
  readonly rows = input.required<readonly DataRow[]>();
  readonly valueKey = input.required<string>();
  protected readonly chart = computed(() => {
    const rows = this.rows().slice(-6);
    const max = Math.max(1, ...rows.map((row) => Number(row[this.valueKey()])));
    const slot = 608 / rows.length;
    const width = Math.min(54, slot * 0.65);
    return rows.map((row, index) => {
      const value = Number(row[this.valueKey()]);
      return {
        id: row.id,
        value,
        label: String(row['monthLabel']),
        width,
        x: 16 + slot * (index + 0.5) - width / 2,
        height: (Math.max(0, value) * 126) / max,
      };
    });
  });
  protected amount(value: number) {
    return valueLabel(value, c('amount', 'Revenue', 'money'));
  }
}

@Component({
  selector: 'app-reports',
  imports: [
    Loading,
    LucideDynamicIcon,
    PageHeader,
    RevenueChart,
    RouterLink,
    RouterLinkActive,
    State,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reports.html',
})
export class Reports {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  protected readonly report = this.route.snapshot.data['report'] as Report;
  protected readonly columns = columns[this.report.key];
  protected readonly reports = reportLinks.filter((item) => this.auth.has(item.permission));
  protected readonly search = signal('');
  private readonly refresh = signal(0);
  protected readonly state = toSignal(
    toObservable(this.refresh).pipe(
      switchMap(() =>
        load(
          this.api
            .result<object | readonly object[]>(this.report.endpoint)
            .pipe(map((result) => reportRows(this.report, result))),
        ),
      ),
    ),
  );
  protected readonly detailsBase = this.auth.has(permission.read)
    ? (detailRoutes[this.report.key] ?? '')
    : '';
  protected readonly format = valueLabel;
  protected reload(): void {
    this.refresh.update((value) => value + 1);
  }
}
