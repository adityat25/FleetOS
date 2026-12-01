import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { LucideDynamicIcon } from '@lucide/angular';
import { map, of, switchMap, timer } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { resourceLinks } from '../../core/navigation';
import { DataRow, valueLabel } from '../../shared/records';
import { Loading, State } from '../../shared/ui';
import { Reference, ReferenceItem } from './catalog-types';

interface LookupPage {
  items: readonly ReferenceItem[];
  hasNext: boolean;
}

@Component({
  selector: 'app-reference-picker',
  imports: [Loading, LucideDynamicIcon, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reference-picker.html',
})
export class ReferencePicker {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  readonly reference = input.required<Reference>();
  readonly id = input.required<string>();
  readonly label = input.required<string>();
  readonly value = input<string | null>(null);
  readonly selectedLabel = input('');
  readonly invalid = input(false);
  readonly disabled = input(false);
  readonly excludedIds = input<readonly string[]>([]);
  readonly describedBy = input<string | null>(null);
  readonly optionChange = output<ReferenceItem | null>();
  protected readonly selection = signal<ReferenceItem | null>(null);
  protected readonly open = signal(false);
  protected readonly page = signal(1);
  protected readonly search = signal('');
  private readonly reload = signal(0);
  protected readonly billingLookup = computed(() => {
    const source = this.reference().billingLookup;
    const needsBillingLookup = source === 'completed-trips' || !this.auth.has(permission.read);
    return this.auth.has(permission.billing) && needsBillingLookup ? source : undefined;
  });
  protected readonly display = computed(() =>
    this.value()
      ? this.selection()?.label || this.selectedLabel() || this.value()
      : 'Choose ' + this.label().toLowerCase(),
  );
  protected readonly serverSearch = computed(
    () => !!this.billingLookup() || this.reference().resource === 'vehicles',
  );
  private readonly query = computed(() =>
    this.open()
      ? {
          page: this.page(),
          search: this.serverSearch() ? this.search().trim() : '',
          reload: this.reload(),
        }
      : null,
  );
  protected readonly state = toSignal(
    toObservable(this.query).pipe(
      switchMap((query) =>
        query
          ? timer(query.search ? 220 : 0).pipe(
              switchMap(() => load(this.options(query.page, query.search))),
            )
          : of(null),
      ),
    ),
  );
  protected readonly visible = computed(() => {
    const state = this.state();
    if (state?.state !== 'ready') return [];
    const term = this.search().trim().toLowerCase();
    return state.data.items.filter(
      (item) =>
        !this.excludedIds().includes(item.id) &&
        (this.serverSearch() || item.label.toLowerCase().includes(term)),
    );
  });

  protected select(item: ReferenceItem | null): void {
    this.selection.set(item);
    this.optionChange.emit(item);
    this.open.set(false);
  }

  protected setSearch(value: string): void {
    this.search.set(value);
    if (this.serverSearch()) this.page.set(1);
  }

  protected retry(): void {
    this.reload.update((value) => value + 1);
  }

  private options(page: number, search: string) {
    const billing = this.billingLookup();
    if (billing)
      return this.api.get<LookupPage>('billing-lookups/' + billing, { pageNumber: page, search });
    const reference = this.reference();
    const resource = resourceLinks.find((item) => item.key === reference.resource);
    const params = { ...reference.params, ...(this.serverSearch() ? { search } : {}) };
    return this.api.page<DataRow>(resource?.endpoint ?? reference.resource, page, 10, params).pipe(
      map((response) => ({
        items: response.items.map((row) => ({
          id: row.id,
          label: valueLabel(row[reference.labelKey]),
        })),
        hasNext: response.pageNumber < response.totalPages,
      })),
    );
  }
}
