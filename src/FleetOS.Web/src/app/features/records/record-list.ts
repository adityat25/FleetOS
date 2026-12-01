import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';
import { combineLatest, map, of, switchMap, timer } from 'rxjs';
import { Authorization, HasPermission, permission } from '../../core/access';
import { Api, Page } from '../../core/api';
import { load } from '../../core/load-state';
import { ResourceKey, ResourceLink, resourceLinks } from '../../core/navigation';
import { DataRow, guid } from '../../shared/records';
import { Pagination, Table } from '../../shared/table';
import { Loading, PageHeader, State } from '../../shared/ui';
import { catalog } from './catalog';
import { vehicleTypes } from './catalog-fleet';

@Component({
  selector: 'app-record-list',
  imports: [
    HasPermission,
    Loading,
    LucideDynamicIcon,
    PageHeader,
    Pagination,
    RouterLink,
    RouterLinkActive,
    State,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-list.html',
})
export class RecordList {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly route = inject(ActivatedRoute);
  protected readonly resource = this.route.snapshot.data['resource'] as ResourceLink & {
    group: string;
  };
  protected readonly config = catalog[this.resource.key as ResourceKey];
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
  private readonly endpoint = this.resource.endpoint ?? this.resource.key;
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
  protected readonly columns = computed(() => {
    const state = this.state();
    return this.config.columns.filter(
      (column) =>
        state?.state !== 'ready' ||
        !state.data.items.length ||
        state.data.items.some((row) => column.key in row),
    );
  });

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
