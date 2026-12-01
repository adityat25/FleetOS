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
import { Reference } from './catalog-types';

interface LookupItem {
  id: string;
  label: string;
}
interface LookupPage {
  items: readonly LookupItem[];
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
  readonly describedBy = input<string | null>(null);
  readonly valueChange = output<string | null>();
  protected readonly selection = signal<LookupItem | null>(null);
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
  private readonly query = computed(() =>
    this.open()
      ? {
          page: this.page(),
          search: this.billingLookup() ? this.search().trim() : '',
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
    return this.billingLookup()
      ? state.data.items
      : state.data.items.filter((item) => item.label.toLowerCase().includes(term));
  });

  protected select(item: LookupItem | null): void {
    this.selection.set(item);
    this.valueChange.emit(item?.id ?? null);
    this.open.set(false);
  }

  protected setSearch(value: string): void {
    this.search.set(value);
    if (this.billingLookup()) this.page.set(1);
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
    return this.api.page<DataRow>(resource?.endpoint ?? reference.resource, page, 10).pipe(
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
