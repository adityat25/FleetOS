import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, map, switchMap } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api, missingRecord, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { ApiError } from '../../core/models/api.model';
import type { Column, DataRow } from '../../shared/models/records.model';
import { column, recordPath, valueLabel } from '../../shared/records';
import { Table } from '../../shared/table';
import { Badge, Loading, Modal, Notifications, PageHeader, State } from '../../shared/ui';
import { catalog } from './catalog';
import { VehicleMaintenance } from '../maintenance/vehicle-maintenance';
import { TripBillingSummary } from '../reports/trip-billing-summary';
import type { RecordAction, RecordResource } from './models/record-catalog.model';
import type { RecordPayload } from './models/record-form.model';
import { RecordForm } from './record-form';
import { RecordTable } from './record-table';
import { VehicleCrew } from './vehicle-crew';

@Component({
  selector: 'app-record-detail',
  imports: [
    VehicleCrew,
    VehicleMaintenance,
    TripBillingSummary,
    Badge,
    Loading,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    Modal,
    PageHeader,
    RecordForm,
    RecordTable,
    RouterLink,
    State,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-detail.html',
})
export class RecordDetail {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly actionForm = viewChild(RecordForm);
  private confirmingClose = false;
  protected readonly resource = this.route.snapshot.data['resource'] as RecordResource;
  protected readonly config = catalog[this.resource.key];
  protected readonly allocationConfig = catalog.allocations;
  protected readonly base = '/' + this.resource.group + '/' + this.resource.key;
  private readonly endpoint = this.resource.endpoint ?? this.resource.key;
  protected readonly id = toSignal(this.route.paramMap.pipe(map((params) => params.get('id')!)), {
    requireSync: true,
  });
  private readonly refresh = signal(0);
  private readonly request = computed(() => ({ id: this.id(), refresh: this.refresh() }));
  protected readonly state = toSignal(
    toObservable(this.request).pipe(
      switchMap(({ id }) => load(this.api.result<DataRow>(recordPath(this.endpoint, id)))),
    ),
  );
  protected readonly canWrite = computed(() =>
    this.auth.has(this.config.write ?? permission.write),
  );
  protected readonly canReadExpenses = computed(() => this.auth.has(permission.billing));
  protected readonly actions = computed(() => {
    const state = this.state();
    return state?.state === 'ready'
      ? (this.config.actions ?? []).filter((action) => !action.applies || action.applies(state.data))
      : [];
  });
  protected readonly dialog = signal<RecordAction | 'delete' | null>(null);
  protected readonly actionFields = computed(() => {
    const action = this.dialog();
    const state = this.state();
    if (!action || action === 'delete' || state?.state !== 'ready') return [];
    return typeof action.fields === 'function' ? action.fields(state.data) : action.fields;
  });
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly missingRecord = missingRecord;
  protected readonly format = valueLabel;
  protected readonly columns = computed(() => {
    const state = this.state();
    if (state?.state !== 'ready') return [];
    const row = state.data;
    const fields = [...this.config.create, ...(this.config.edit ?? [])].map((field) => {
      const type =
        field.format ??
        (field.kind === 'date' || field.kind === 'datetime' ? field.kind : undefined);
      const key = field.reference
        ? (field.reference.labelFromRecord ?? field.reference.labelKey)
        : field.key;
      return column(key in row ? key : field.key, field.label, type, field.options);
    });
    const byKey = new Map<string, Column>();
    for (const item of [...this.config.columns, ...fields, ...(this.config.extras ?? [])]) {
      if (!byKey.has(item.key) && row[item.key] !== undefined) byKey.set(item.key, item);
    }
    return [...byKey.values()];
  });

  protected heading(row: DataRow): string {
    const primary = this.config.columns[0];
    return valueLabel(row[primary.key], primary);
  }

  protected rows(row: DataRow, key: string): readonly DataRow[] {
    const data = row[key];
    return Array.isArray(data) ? data : [];
  }

  protected retry(): void {
    this.refresh.update((value) => value + 1);
  }

  protected choose(action: RecordAction | 'delete'): void {
    this.error.set(null);
    this.dialog.set(action);
  }

  protected close(): void {
    if (this.busy() || this.confirmingClose) return;
    if (!this.actionForm()?.form.dirty) {
      this.dialog.set(null);
      return;
    }

    this.confirmingClose = true;
    this.notifications
      .confirmDiscard()
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => (this.confirmingClose = false)),
      )
      .subscribe((discard) => {
        if (discard && !this.busy()) this.dialog.set(null);
      });
  }

  protected apply(payload?: RecordPayload): void {
    const action = this.dialog();
    if (this.busy() || !action || !this.canWrite()) return;
    this.error.set(null);
    this.busy.set(true);
    const base = recordPath(this.endpoint, this.id());
    this.api
      .send(
        action === 'delete' ? 'DELETE' : 'POST',
        action === 'delete' ? base : base + '/' + action.path,
        payload,
      )
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: () => {
          this.dialog.set(null);
          this.notifications.show(
            this.resource.singular + (action === 'delete' ? ' deleted.' : ' updated.'),
          );
          if (action === 'delete') void this.router.navigate([this.base]);
          else this.retry();
        },
        error: (error) => this.error.set(readError(error, 'Could not complete this action.')),
      });
  }
}
