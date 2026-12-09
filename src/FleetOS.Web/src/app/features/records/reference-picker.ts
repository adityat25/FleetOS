import { CdkConnectedOverlay, CdkOverlayOrigin, type ConnectedPosition } from '@angular/cdk/overlay';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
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
import { catalog } from './catalog';
import type { DataRow } from '../../shared/models/records.model';
import { valueLabel } from '../../shared/records';
import { Loading, State } from '../../shared/ui';
import type { LookupPage, Reference, ReferenceItem } from './models/record-reference.model';

@Component({
  selector: 'app-reference-picker',
  imports: [
    CdkConnectedOverlay,
    CdkOverlayOrigin,
    Loading,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatListModule,
    State,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reference-picker.html',
  styles: `
    .reference-options {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      inline-size: min(22rem, calc(100vw - 1rem));
      min-inline-size: 0;
      max-inline-size: 100%;
      max-block-size: min(18rem, calc(100dvh - 1rem));
      padding: var(--space-3);
      overflow-y: auto;
      overscroll-behavior: contain;
      background: var(--color-surface-raised);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
      box-shadow: var(--shadow-popover);
    }
    .reference-options mat-form-field,
    .reference-pagination {
      flex: none;
    }
    .reference-results {
      min-block-size: var(--control-height);
      overflow-y: auto;
      overscroll-behavior: contain;
    }
    .reference-pagination {
      justify-content: space-between;
      gap: var(--space-1);
    }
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
  readonly filterValue = input<string | null>(null);
  readonly id = input.required<string>();
  readonly label = input.required<string>();
  readonly value = input<string | null>(null);
  readonly selectedLabel = input('');
  readonly invalid = input(false);
  readonly disabled = input(false);
  readonly excludedIds = input<readonly string[]>([]);
  readonly describedBy = input<string | null>(null);
  readonly optionChange = output<ReferenceItem | null>();
  protected readonly positions: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
    { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -4 },
    { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 4 },
    { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -4 },
  ];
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
      ? (this.selection()?.id === this.value() ? this.selection()?.label : this.selectedLabel()) || this.value()
      : 'Choose ' + this.label().toLowerCase(),
  );
  protected readonly unavailable = computed(
    () => this.disabled() || (!!this.reference().filterBy && !this.filterValue()),
  );
  protected readonly serverSearch = computed(
    () => !!this.billingLookup() ||
      this.reference().resource === 'vehicles' || this.reference().resource === 'crew-members',
  );
  private readonly query = computed(() =>
    this.open() && !this.unavailable()
      ? {
          page: this.page(),
          search: this.serverSearch() ? this.search().trim() : '',
          reload: this.reload(),
          filterValue: this.filterValue(),
        }
      : null,
  );
  protected readonly state = toSignal(
    toObservable(this.query).pipe(
      switchMap((query) =>
        query
          ? timer(query.search ? 220 : 0).pipe(
              switchMap(() => load(this.options(query.page, query.search, query.filterValue))),
            )
          : of(null),
      ),
    ),
  );

  constructor() {
    effect(() => {
      this.filterValue();
      this.open.set(false);
      this.page.set(1);
      this.search.set('');
    });
  }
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

  protected closeOnEscape(event: KeyboardEvent): void {
    if (event.key !== 'Escape') return;
    event.preventDefault();
    event.stopPropagation();
    this.close();
  }

  protected dismissOnBlur(event: FocusEvent, trigger: HTMLButtonElement): void {
    const next = event.relatedTarget;
    if (
      next instanceof Node &&
      next !== trigger &&
      !(event.currentTarget as HTMLElement).contains(next)
    ) {
      this.open.set(false);
    }
  }

  private close(): void {
    this.open.set(false);
    this.focus(this.id());
  }

  private focus(id: string): void {
    this.host.nativeElement.ownerDocument.getElementById(id)?.focus({ preventScroll: true });
  }

  protected setSearch(value: string): void {
    this.search.set(value);
    if (this.serverSearch()) this.page.set(1);
  }

  protected retry(): void {
    this.reload.update((value) => value + 1);
  }

  private options(page: number, search: string, filterValue: string | null) {
    const billing = this.billingLookup();
    const reference = this.reference();
    const resource = resourceLinks.find((item) => item.key === reference.resource);
    const endpoint = resource?.endpoint ?? reference.resource;
    const params = {
      ...reference.params,
      ...(reference.filterBy && filterValue ? { [reference.filterBy]: filterValue } : {}),
      ...(this.serverSearch() ? { search } : {}),
    };
    if (billing)
      return this.api.get<LookupPage>('billing-lookups/' + billing, {
        pageNumber: page, search, includeArchived: String(reference.includeArchived ?? false),
      });

    return this.api.page<DataRow>(endpoint, page, 10, params).pipe(
      map((response) => ({
        items: response.items
          .filter((row) => !catalog[reference.resource].archivable || reference.includeArchived || row['isActive'] !== false)
          .map((row) => ({ id: row.id, label: valueLabel(row[reference.labelKey]) })),
        hasNext: response.pageNumber < response.totalPages,
      })),
    );
  }
}
