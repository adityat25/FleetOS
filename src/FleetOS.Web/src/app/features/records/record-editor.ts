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
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, map, of, switchMap, type Observable } from 'rxjs';
import { Api, missingRecord, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { ApiError } from '../../core/models/api.model';
import { SessionService } from '../../core/session';
import type { DataRow } from '../../shared/models/records.model';
import { guid, recordPath } from '../../shared/records';
import { Loading, Notifications, PageHeader, State } from '../../shared/ui';
import { catalog } from './catalog';
import type { RecordResource } from './models/record-catalog.model';
import type { RecordPayload, RecordSaveResponse } from './models/record-form.model';
import { RecordForm } from './record-form';

@Component({
  selector: 'app-record-editor',
  imports: [Loading, MatButtonModule, PageHeader, RecordForm, RouterLink, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-editor.html',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class RecordEditor {
  private readonly api = inject(Api);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly session = inject(SessionService);
  private readonly editor = viewChild(RecordForm);
  protected readonly resource = this.route.snapshot.data['resource'] as RecordResource;
  protected readonly config = catalog[this.resource.key];
  protected readonly base = '/' + this.resource.group + '/' + this.resource.key;
  private readonly endpoint = this.resource.endpoint ?? this.resource.key;
  protected readonly id = toSignal(this.route.paramMap.pipe(map((params) => params.get('id'))), {
    initialValue: null,
  });
  protected readonly heading = computed(
    () => (this.id() ? 'Edit ' : 'Add ') + this.resource.singular.toLowerCase(),
  );
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  private readonly refresh = signal(0);
  private readonly query = computed(() => ({ id: this.id(), refresh: this.refresh() }));
  protected readonly state = toSignal(
    toObservable(this.query).pipe(
      switchMap(({ id }) =>
        id
          ? load(this.api.result<DataRow>(recordPath(this.endpoint, id)))
          : of({ state: 'ready' as const, data: null }),
      ),
    ),
  );
  protected readonly missingRecord = missingRecord;

  canLeave(): boolean | Observable<boolean> {
    if (!this.session.user()) return true;
    if (this.busy()) return false;
    if (!this.editor()?.form.dirty) return true;
    return this.notifications.confirmDiscard().pipe(map((discard) => discard && !this.busy()));
  }

  protected beforeUnload(event: BeforeUnloadEvent): void {
    if (this.editor()?.form.dirty || this.busy()) event.preventDefault();
  }

  protected cancel(): void {
    const id = this.id();
    void this.router.navigate(id ? [this.base, id] : [this.base]);
  }

  protected retry(): void {
    this.refresh.update((value) => value + 1);
  }

  protected save(payload: RecordPayload): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    const id = this.id();
    this.api
      .send<RecordSaveResponse>(
        id ? 'PUT' : 'POST',
        recordPath(this.endpoint, id ?? undefined),
        payload,
      )
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: (response) => {
          this.editor()?.form.markAsPristine();
          this.busy.set(false);
          this.notifications.show(this.resource.singular + (id ? ' updated.' : ' created.'));
          const created = response?.data;
          const target = id ?? guid((typeof created === 'string' ? created : created?.id) ?? null);
          void this.router.navigate(target ? [this.base, target] : [this.base]);
        },
        error: (error) => this.error.set(readError(error, 'Could not save this record.')),
      });
  }
}
