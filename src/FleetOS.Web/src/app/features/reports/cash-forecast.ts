import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { Api, readError } from '../../core/api';
import { Authorization, permission } from '../../core/access';
import { load } from '../../core/load-state';
import type { Result } from '../../core/models/api.model';
import type { DataRow } from '../../shared/models/records.model';
import { column } from '../../shared/records';
import { Table } from '../../shared/table';
import { Loading, Notifications, PageHeader, State } from '../../shared/ui';
import { ReferencePicker } from '../records/reference-picker';
import type { Reference } from '../records/models/record-reference.model';
import type { CashForecast, CashForecastSources, CashSnapshot, OperatingPayment } from './cash-forecast.models';

@Component({
  selector: 'app-cash-forecast',
  imports: [CurrencyPipe, DatePipe, FormsModule, Loading, MatButtonModule, PageHeader, ReferencePicker, RouterLink, State, Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cash-forecast.html',
})
export class CashForecastReport {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly route = inject(ActivatedRoute);
  private readonly refresh = signal(0);
  private snapshotId: string | null = null;
  protected readonly canReadFleet = this.auth.has(permission.read);
  protected readonly vehicleReference: Reference = { resource: 'vehicles', labelKey: 'vehicleNumber' };
  protected readonly categories = ['Fuel', 'Trip costs', 'Maintenance', 'Crew', 'Fixed', 'Shared', 'Breakdown reserve'];
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly result = signal<CashForecast | null>(null);
  protected readonly sources = toSignal(toObservable(this.refresh).pipe(
    switchMap(() => load(this.api.get<CashForecastSources>('fleet-cash-forecast/sources'))),
  ));
  protected readonly snapshots = toSignal(toObservable(this.refresh).pipe(
    switchMap(() => load(this.api.get<readonly CashSnapshot[]>('fleet-cash-forecast/snapshots'))),
  ));
  protected readonly receipts: Record<string, string> = {};
  protected readonly arrears: Record<string, string> = {};
  protected readonly operating: OperatingPayment[] = [];
  protected openingBalance: number | null = null;
  protected scenario = 'Base';
  protected collectionDelayDays = 0;
  protected readonly days = computed<readonly DataRow[]>(() =>
    this.result()?.days.map((day) => ({ id: day.date, ...day })) ?? [],
  );
  protected readonly columns = [
    column('date', 'Date', 'date'),
    column('outflows', 'Outflows', 'money'),
    column('receipts', 'Receipts', 'money'),
    column('balanceBeforeReceipts', 'Balance before receipts', 'money'),
    column('closingBalance', 'Closing balance', 'money'),
  ];

  constructor() {
    const snapshot = this.route.snapshot.queryParamMap.get('snapshot');
    if (snapshot) this.openSnapshot(snapshot);
  }

  protected reload(): void { this.refresh.update((previous) => previous + 1); }

  protected addOperating(): void {
    this.operating.push({ sourceReference: '', category: 'Maintenance', vehicleId: null, amount: null, paymentDate: null });
  }

  protected calculate(publish: boolean): void {
    if (this.busy() || this.openingBalance === null) return;
    if (this.operating.some((row) => !row.sourceReference.trim() || row.amount === null || row.amount <= 0)) {
      this.error.set('Enter a source reference and positive amount for every operating cost.');
      return;
    }
    this.error.set('');
    this.busy.set(true);
    if (publish) this.snapshotId ??= crypto.randomUUID();
    const timings = (values: Record<string, string>) =>
      Object.entries(values).filter(([, date]) => !!date).map(([sourceId, date]) => ({ sourceId, date }));
    const body = {
      snapshotId: publish ? this.snapshotId : null,
      openingBalance: this.openingBalance,
      scenario: this.scenario,
      collectionDelayDays: this.scenario === 'Conservative' ? this.collectionDelayDays : 0,
      receipts: timings(this.receipts),
      arrears: timings(this.arrears),
      operatingPayments: this.operating.map((row) => ({ ...row, paymentDate: row.paymentDate || null })),
    };
    this.api.send<Result<CashForecast>>('POST', 'fleet-cash-forecast/' + (publish ? 'snapshots' : 'preview'), body)
      .pipe(takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false)))
      .subscribe({
        next: ({ data }) => {
          this.result.set(data);
          if (publish) {
            this.snapshotId = null;
            this.notifications.show('Cash forecast snapshot published.');
            this.reload();
          }
        },
        error: (failure: unknown) => this.error.set(readError(failure).message),
      });
  }

  protected openSnapshot(id: string): void {
    if (this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    this.api.get<CashForecast>('fleet-cash-forecast/snapshots/' + id)
      .pipe(takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false)))
      .subscribe({
        next: (snapshot) => this.result.set(snapshot),
        error: (failure: unknown) => this.error.set(readError(failure).message),
      });
  }
}
