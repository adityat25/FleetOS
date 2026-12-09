import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { of, switchMap } from 'rxjs';
import { Authorization, HasPermission, permission } from '../../core/access';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import type { Permission } from '../../core/models/access.model';
import { financeSeries, FinanceTrend } from '../../shared/finance-trend';
import type { DataRow } from '../../shared/models/records.model';
import { column, valueLabel } from '../../shared/records';
import { Table } from '../../shared/table';
import { Loading, MetricCard, PageHeader, readableLabel, State } from '../../shared/ui';
import { MaintenancePredictions } from './maintenance-predictions';
import { ReceivablesSummary } from '../reports/receivables';
import type {
  FleetKpis,
  FleetSummary,
  Metric,
  MonthlyProfit,
  RecentTrip,
  StatusCount,
} from './models/dashboard.model';

const statusColors: Record<string, number> = {
  available: 1,
  ontrip: 4,
  undermaintenance: 3,
  onleave: 3,
  breakdown: 5,
  inactive: 6,
  sold: 2,
  terminated: 2,
};

@Component({
  selector: 'app-distribution',
  imports: [State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (total()) {
      <figure class="distribution">
        <svg viewBox="0 0 120 120" class="donut" aria-hidden="true">
          <circle class="donut-track" cx="60" cy="60" r="47" />
          @for (segment of segments(); track segment.status) {
            <circle
              cx="60"
              cy="60"
              r="47"
              pathLength="100"
              transform="rotate(-90 60 60)"
              [class]="segment.colorClass"
              [attr.stroke-dasharray]="segment.percent + ' 100'"
              [attr.stroke-dashoffset]="-segment.start"
            />
          }
          <text x="60" y="61" dominant-baseline="middle" text-anchor="middle">{{ total() }}</text>
        </svg>
        <figcaption>
          <ul class="chart-legend">
            @for (item of segments(); track item.status) {
              <li>
                <span
                  [class]="'chart-key ' + item.colorClass"
                  aria-hidden="true"
                ></span>
                <span>{{ label(item.status) }}</span
                ><strong>{{ item.count }}</strong>
              </li>
            }
          </ul>
        </figcaption>
      </figure>
    } @else {
      <app-state title="No status data yet" [message]="emptyMessage()" />
    }
  `,
})
export class Distribution {
  readonly entries = input.required<readonly StatusCount[]>();
  readonly emptyMessage = input('Add records to see their status here.');
  protected readonly label = readableLabel;
  protected readonly total = computed(() =>
    this.entries().reduce((sum, item) => sum + item.count, 0),
  );
  protected readonly segments = computed(() => {
    let start = 0;
    return this.entries()
      .filter((item) => item.count > 0)
      .map((item) => {
        const percent = (item.count * 100) / this.total();
        const status = item.status.toLowerCase().replace(/[^a-z]/g, '');
        const segment = { ...item, start, percent, colorClass: 'chart-segment-' + (statusColors[status] ?? 6) };
        start += percent;
        return segment;
      });
  });
}

@Component({
  selector: 'app-dashboard',
  imports: [
    DatePipe,
    Distribution,
    FinanceTrend,
    HasPermission,
    Loading,
    MatButtonModule,
    MatIconModule,
    MaintenancePredictions,
    ReceivablesSummary,
    MetricCard,
    PageHeader,
    RouterLink,
    State,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard.html',
})
export class Dashboard {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  protected readonly ops = computed(() => this.auth.has(permission.read));
  protected readonly billing = computed(() => this.auth.has(permission.billing));
  protected readonly maintenanceAccess = permission.maintenancePredictions;
  protected readonly jobsAccess = permission.jobs;
  protected readonly write = permission.write;
  protected readonly today = new Date();
  private readonly refresh = signal(0);
  protected readonly summary = this.fetch<FleetSummary>('dashboard/summary', permission.read);
  protected readonly vehicles = this.fetch<readonly StatusCount[]>('dashboard/vehicle-status', permission.read);
  protected readonly drivers = this.fetch<readonly StatusCount[]>('dashboard/driver-status', permission.read);
  protected readonly finance = this.fetch<readonly MonthlyProfit[]>('dashboard/monthly-profit', permission.billing);
  protected readonly recent = this.fetch<readonly RecentTrip[]>('dashboard/recent-trips', permission.read);
  protected readonly fleetKpis = this.fetch<FleetKpis>('analytics/fleet-kpis', permission.billing);
  protected readonly performance = computed(() => {
    const result = this.fleetKpis();
    return result?.state === 'ready' ? result.data : null;
  });
  protected readonly financeSeries = financeSeries;
  protected readonly format = valueLabel;
  protected readonly utilization = column('fleetUtilizationPercentage', 'Fleet utilization', 'percentage');
  protected readonly recentRows = computed<readonly DataRow[]>(() => {
    const state = this.recent();
    return state?.state === 'ready' ? state.data.map((row) => ({ ...row, id: row.tripId })) : [];
  });
  protected readonly tripColumns = [
    column('tripNumber', 'Trip'),
    column('customerName', 'Customer'),
    column('vehicleNumber', 'Vehicle'),
    column('driverName', 'Driver'),
    column('status', 'Status', 'badge'),
  ];
  protected readonly financeRows = computed<readonly DataRow[]>(() => {
    const state = this.finance();
    if (state?.state !== 'ready') return [];
    return state.data.slice(-6).map((row) => ({
      ...row,
      id: row.year + '-' + String(row.month).padStart(2, '0'),
      monthLabel: new Intl.DateTimeFormat('en-IN', { month: 'short', year: 'numeric' }).format(
        new Date(row.year, row.month - 1, 1),
      ),
    }));
  });
  protected readonly financeColumns = [
    { ...column('monthLabel', 'Month'), sortKey: 'id' },
    column('revenue', 'Revenue', 'money'),
    column('expense', 'Expenses', 'money'),
    column('profit', 'Profit', 'money'),
  ];
  protected readonly metrics = computed<readonly Metric[]>(() => {
    const summary = this.summary();
    if (this.ops() && summary?.state === 'ready') {
      const { fleet, drivers, trips } = summary.data;
      return [
        this.metric(
          'local_shipping',
          'Total vehicles',
          fleet.totalVehicles,
          fleet.availableVehicles + ' available',
        ),
        this.metric('route', 'Vehicles on trip', fleet.vehiclesOnTrip, 'Current fleet status'),
        this.metric(
          'group',
          'Total drivers',
          drivers.totalDrivers,
          drivers.availableDrivers + ' available',
        ),
        this.metric('calendar_month', 'Trips this month', trips.tripsThisMonth, 'By booking date'),
      ];
    }
    const finance = this.finance();
    const month = finance?.state === 'ready' ? finance.data.at(-1) : undefined;
    if (!this.ops() && this.billing() && month) {
      const note = new Intl.DateTimeFormat('en-IN', { month: 'long', year: 'numeric' }).format(
        new Date(month.year, month.month - 1, 1),
      );
      return [
        this.metric('account_balance_wallet', 'Revenue', month.revenue, note, true),
        this.metric('receipt_long', 'Expenses', month.expense, note, true),
        this.metric('monitoring', 'Profit', month.profit, note, true),
      ];
    }
    return [];
  });

  protected reload(): void {
    this.refresh.update((value) => value + 1);
  }

  private fetch<T>(endpoint: string, access: Permission) {
    const request = computed(() => (this.auth.has(access) ? this.refresh() : null));
    return toSignal(
      toObservable(request).pipe(
        switchMap((refresh) => refresh === null ? of(undefined) : load(this.api.result<T>(endpoint))),
      ),
    );
  }

  private metric(icon: string, label: string, value: number, note: string, money = false): Metric {
    return {
      icon,
      label,
      value: valueLabel(value, money ? column('value', label, 'money') : undefined),
      note,
    };
  }
}
