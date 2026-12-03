import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatListModule } from '@angular/material/list';
import { map, of, switchMap, timer } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { resourceLinks } from '../../core/navigation';
import type { DataRow } from '../../shared/models/records.model';
import { valueLabel } from '../../shared/records';
import { Loading, State } from '../../shared/ui';
import type { LookupPage, Reference, ReferenceItem } from './models/record-reference.model';

@Component({
  selector: 'app-reference-picker',
  imports: [Loading, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatListModule, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reference-picker.html',
  styles: `
    .reference-options {
      min-inline-size: 0;
      padding: var(--space-3);
      background: var(--color-subtle);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
    }
    .reference-options mat-form-field { inline-size: 100%; }
    .reference-trigger { max-inline-size: 100%; }
    .reference-trigger span { white-space: normal; text-align: start; }
  `,
})
export class ReferencePicker {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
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
    this.close();
  }

  protected toggle(): void {
    if (this.open()) {
      this.close();
      return;
    }
    this.open.set(true);
    afterNextRender(() => this.focus(this.id() + '-search'), { injector: this.injector });
  }

  protected close(event?: Event): void {
    if (event) {
      event.preventDefault();
      event.stopPropagation();
    }
    this.open.set(false);
    this.focus(this.id());
  }

  private focus(id: string): void {
    this.host.nativeElement.ownerDocument.getElementById(id)?.focus();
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
