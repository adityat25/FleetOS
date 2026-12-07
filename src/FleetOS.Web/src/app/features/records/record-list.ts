import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';
import { combineLatest, map, of, switchMap, timer } from 'rxjs';
import { Authorization, HasPermission, permission } from '../../core/access';
import { Api } from '../../core/api';
import { load, retainWhileLoading } from '../../core/load-state';
import type { Page } from '../../core/models/api.model';
import { resourceLinks } from '../../core/navigation';
import type { DataRow } from '../../shared/models/records.model';
import { guid } from '../../shared/records';
import { Pagination } from '../../shared/table';
import { Loading, PageHeader, State } from '../../shared/ui';
import { catalog } from './catalog';
import { vehicleTypes } from './catalog-fleet';
import type { RecordResource } from './models/record-catalog.model';
import { RecordTable } from './record-table';

@Component({
  selector: 'app-record-list',
  imports: [
    HasPermission,
    Loading,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    MatTabsModule,
    PageHeader,
    Pagination,
    RecordTable,
    RouterLink,
    RouterLinkActive,
    State,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-list.html',
  styles: `
    .record-filters {
      padding: var(--space-4) var(--space-5);
      border-block-end: 1px solid var(--color-border);
    }

    .record-filters mat-form-field {
      flex: 1 1 13rem;
      min-inline-size: 0;
    }
  `,
})
export class RecordList {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly route = inject(ActivatedRoute);
  protected readonly resource = this.route.snapshot.data['resource'] as RecordResource;
  protected readonly config = catalog[this.resource.key];
  protected readonly base = '/' + this.resource.group + '/' + this.resource.key;
  protected readonly write = this.config.write ?? permission.write;
  protected readonly canReadTrip = this.auth.has(permission.read);
  protected readonly siblings = computed(() =>
    resourceLinks.filter(
      (item) => item.group === this.resource.group && this.auth.has(item.permission),
    ),
  );
  private readonly query = signal({ pageNumber: 1, pageSize: 10, search: '', vehicleType: '' });
  protected readonly vehicleRegister = this.resource.key === 'vehicles';
  protected readonly vehicleTypes = vehicleTypes;
  protected readonly vehicleType = computed(() => this.query().vehicleType);
  private readonly tripRefresh = signal(0);
  protected readonly endpoint = this.resource.endpoint ?? this.resource.key;
  protected readonly tripId = toSignal(
    this.route.queryParamMap.pipe(
      map((params) =>
        this.resource.key === 'fuel' || this.resource.key === 'expenses'
          ? guid(params.get('trip'))
          : null,
      ),
    ),
    { initialValue: null },
  );
  protected readonly search = signal('');
  protected readonly status = signal('');
  protected readonly filterColumn =
    this.config.columns.find((column) => column.type === 'badge' && column.options) ??
    this.config.columns.find((column) => column.options);
  protected readonly filter = computed(() => {
    const value = this.status();
    return value && this.filterColumn ? { key: this.filterColumn.key, value } : null;
  });
  private readonly tripRecords = toSignal(
    combineLatest([toObservable(this.tripId), toObservable(this.tripRefresh)]).pipe(
      switchMap(([trip]) =>
        trip
          ? load(this.api.result<readonly DataRow[]>(this.endpoint + '/trip/' + trip))
          : of(null),
      ),
    ),
  );
  private readonly serverPage = toSignal(
    combineLatest([toObservable(this.query), toObservable(this.tripId)]).pipe(
      switchMap(([{ pageNumber, pageSize, search, vehicleType }, trip]) => {
        if (trip) return of(null);
        const params = { ...(search && { search }), ...(vehicleType && { vehicleType }) };
        const request = this.api.page<DataRow>(this.endpoint, pageNumber, pageSize, params);
        return load(search ? timer(200).pipe(switchMap(() => request)) : request);
      }),
    ),
  );
  protected readonly state = computed(() => {
    if (!this.tripId()) return this.serverPage();
    const result = this.tripRecords();
    if (result?.state !== 'ready') return result;
    const { pageNumber, pageSize } = this.query();
    const totalPages = Math.ceil(result.data.length / pageSize);
    const page = Math.min(pageNumber, Math.max(totalPages, 1));
    const data: Page<DataRow> = {
      pageNumber: page,
      pageSize,
      totalPages,
      totalRecords: result.data.length,
      items: result.data.slice((page - 1) * pageSize, page * pageSize),
    };
    return { state: 'ready' as const, data };
  });
  protected readonly page = retainWhileLoading(this.state);
  protected readonly columns = computed(() => {
    const rows = this.page()?.items;
    return this.config.columns.filter(
      (column) => !rows?.length || rows.some((row) => column.key in row),
    );
  });

  constructor() {
    effect(() => {
      const state = this.state();
      if (state?.state !== 'ready') return;
      const lastPage = Math.max(state.data.totalPages, 1);
      if (this.query().pageNumber > lastPage) this.go(lastPage);
    });
  }

  protected go(pageNumber: number): void {
    this.query.update((query) => ({ ...query, pageNumber }));
  }

  protected resize(pageSize: number): void {
    this.query.update((query) => ({ ...query, pageSize, pageNumber: 1 }));
  }

  protected setSearch(value: string): void {
    this.search.set(value);
    if (this.vehicleRegister)
      this.query.update((query) => ({ ...query, search: value.trim(), pageNumber: 1 }));
  }

  protected setVehicleType(value: string): void {
    this.query.update((query) => ({ ...query, vehicleType: value, pageNumber: 1 }));
  }

  protected retry(): void {
    if (this.tripId()) this.tripRefresh.update((value) => value + 1);
    else this.query.update((query) => ({ ...query }));
  }
}
