import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { Page } from '../../core/models/api.model';
import { SessionService } from '../../core/session';
import { Pagination } from '../../shared/table';
import { Badge, Loading, Notifications, PageHeader, State } from '../../shared/ui';
import type { Reference } from '../records/models/record-reference.model';
import { ReferencePicker } from '../records/reference-picker';

interface Adjustment {
  id: string;
  invoiceId: string;
  invoiceNumber: string;
  kind: 'Charge' | 'Deduction';
  amount: number;
  state: 'Pending' | 'Approved' | 'Posted' | 'Rejected' | 'Stale';
  revision: string;
  reason: string;
  evidenceReference: string;
  requestedBy: string;
  requestedAt: string;
  reviewedAt: string | null;
  reviewNote: string | null;
  effectiveDate: string | null;
  beforeTotal: number;
  afterTotal: number | null;
}

@Component({
  selector: 'app-invoice-adjustments',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Badge, CurrencyPipe, DatePipe, FormsModule, Loading, MatButtonModule, PageHeader, Pagination, ReferencePicker, RouterLink, State],
  templateUrl: './invoice-adjustments.html',
})
export class InvoiceAdjustments {
  private readonly api = inject(Api);
  private readonly destroy = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly notifications = inject(Notifications);
  protected readonly staff = inject(SessionService).user;
  protected readonly invoiceReference: Reference = { resource: 'invoices', labelKey: 'invoiceNumber' };
  protected readonly invoiceFilter = signal(this.route.snapshot.queryParamMap.get('invoiceId'));
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly selectedState = signal(this.route.snapshot.queryParamMap.get('state') ?? '');
  protected readonly query = signal(this.params(1, 10, this.selectedState()));
  protected readonly resources = toSignal(toObservable(this.query).pipe(
    switchMap((query) => load(this.api.get<Page<Adjustment>>('invoice-adjustments', query))),
  ));
  private requestId: string | null = null;
  protected invoiceId = this.invoiceFilter();
  protected kind = 'Deduction';
  protected amount: number | null = null;
  protected reason = '';
  protected evidenceReference = '';
  protected reviewNotes: Record<string, string | undefined> = {};
  protected effectiveDates: Record<string, string | undefined> = {};

  protected request(): void {
    if (!this.invoiceId || this.amount === null || this.busy()) return;
    this.requestId ??= crypto.randomUUID();
    this.send('invoice-adjustments', {
      id: this.requestId, invoiceId: this.invoiceId, kind: this.kind, amount: this.amount,
      reason: this.reason, evidenceReference: this.evidenceReference,
    }, 'Adjustment submitted.', () => {
      this.requestId = null;
      this.amount = null;
      this.reason = '';
      this.evidenceReference = '';
    });
  }

  protected review(row: Adjustment, approve: boolean): void {
    this.send('invoice-adjustments/' + row.id + '/review', {
      revision: row.revision, approve, note: this.reviewNotes[row.id] || null,
    }, approve ? 'Adjustment approved.' : 'Adjustment rejected.');
  }

  protected post(row: Adjustment): void {
    this.send('invoice-adjustments/' + row.id + '/post', {
      revision: row.revision, effectiveDate: this.effectiveDates[row.id],
    }, 'Adjustment posted.');
  }

  protected page(pageNumber: number): void {
    this.query.update((previous) => ({ ...previous, pageNumber }));
  }

  protected size(pageSize: number): void {
    this.query.set(this.params(1, pageSize, this.selectedState()));
  }

  protected filter(state: string): void {
    this.selectedState.set(state);
    this.query.set(this.params(1, Number(this.query()['pageSize']), state));
  }

  protected clearInvoice(): void {
    this.invoiceFilter.set(null);
    this.filter(this.selectedState());
  }

  private params(pageNumber: number, pageSize: number, state = ''): Record<string, string | number> {
    const params: Record<string, string | number> = { pageNumber, pageSize };
    const invoiceId = this.invoiceFilter();
    if (invoiceId) params['invoiceId'] = invoiceId;
    if (state) params['state'] = state;
    return params;
  }

  private send(endpoint: string, body: object, message: string, onSaved?: () => void): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.api.send('POST', endpoint, body)
      .pipe(takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => { onSaved?.(); this.notifications.show(message); this.page(Number(this.query()['pageNumber'])); },
        error: (failure: unknown) => this.error.set(readError(failure).message),
      });
  }
}
