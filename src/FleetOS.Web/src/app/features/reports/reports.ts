import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTabsModule } from '@angular/material/tabs';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { financeSeries, FinanceTrend, revenueSeries } from '../../shared/finance-trend';
import type { Column, DataRow } from '../../shared/models/records.model';
import { column as c, valueLabel } from '../../shared/records';
import { Table } from '../../shared/table';
import { Loading, MetricCard, PageHeader, State } from '../../shared/ui';
import type { Report, ReportResponse } from './models/report.model';
import { reportLinks } from './report-links';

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

function reportRows(report: Report, response: ReportResponse): readonly DataRow[] {
  const entries = Array.isArray(response)
    ? (response as readonly Record<string, unknown>[])
    : [response as Record<string, unknown>];
  if (report.key === 'monthly-profit')
    return entries.map((row) => ({
      ...row,
      id: row['year'] + '-' + String(row['month']).padStart(2, '0'),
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
  selector: 'app-reports',
  imports: [
    FinanceTrend,
    Loading,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatTabsModule,
    MetricCard,
    PageHeader,
    RouterLink,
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
  protected readonly canCompareVehicles = this.auth.has(permission.billing);
  protected readonly series = this.report.key === 'revenue' ? revenueSeries : financeSeries;
  protected readonly search = signal('');
  private readonly refresh = signal(0);
  protected readonly state = toSignal(
    toObservable(this.refresh).pipe(
      switchMap(() =>
        load(
          this.api
            .result<ReportResponse>(this.report.endpoint)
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
