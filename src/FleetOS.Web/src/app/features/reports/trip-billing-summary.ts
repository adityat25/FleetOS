import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { combineLatest, switchMap } from 'rxjs';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { Loading, State } from '../../shared/ui';

export interface Reconciliation {
  tripId: string;
  invoiceId: string | null;
  invoiceNumber: string | null;
  bookedFreight: number | null;
  invoiceFreight: number | null;
  taxAmount: number | null;
  billedAmount: number | null;
  billedMinusBooked: number | null;
  postedCharges: number;
  postedDeductions: number;
  pendingDeductions: number;
  approvedUnpostedDeductions: number;
  creditBalance: number;
  currency: string;
}

@Component({
  selector: 'app-trip-billing-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, Loading, MatButtonModule, RouterLink, State],
  template: `
    <section class="card card-padding stack">
      <h2>Booked and billed freight</h2>
      @let data = summary();
      @if (data && data.state === 'ready') {
        @let amounts = data.data;
        <dl class="detail-grid">
          <div><dt>Original booked freight</dt><dd>{{ (amounts.bookedFreight | currency: amounts.currency) ?? 'Unavailable' }}</dd></div>
          @if (amounts.invoiceId) {
            <div><dt>Invoice freight</dt><dd>{{ amounts.invoiceFreight | currency: amounts.currency }}</dd></div>
            <div><dt>Tax</dt><dd>{{ amounts.taxAmount | currency: amounts.currency }}</dd></div>
            <div><dt>Posted additional charges</dt><dd>{{ amounts.postedCharges | currency: amounts.currency }}</dd></div>
            <div><dt>Posted deductions</dt><dd>{{ amounts.postedDeductions | currency: amounts.currency }}</dd></div>
            <div><dt>Total billed</dt><dd>{{ amounts.billedAmount | currency: amounts.currency }}</dd></div>
            <div><dt>Billed minus booked</dt><dd>{{ (amounts.billedMinusBooked | currency: amounts.currency) ?? 'Unavailable' }}</dd></div>
            <div><dt>Pending disputed deductions</dt><dd>{{ amounts.pendingDeductions | currency: amounts.currency }}</dd></div>
            <div><dt>Approved deductions awaiting posting</dt><dd>{{ amounts.approvedUnpostedDeductions | currency: amounts.currency }}</dd></div>
            @if (amounts.creditBalance > 0) {
              <div><dt>Invoice credit balance</dt><dd>{{ amounts.creditBalance | currency: amounts.currency }}</dd></div>
            }
          }
        </dl>
        @if (amounts.invoiceId) {
          <div class="cluster">
            <a mat-stroked-button [routerLink]="['/billing/invoices', amounts.invoiceId]">{{ amounts.invoiceNumber }}</a>
            <a mat-stroked-button routerLink="/reports/invoice-adjustments" [queryParams]="{ invoiceId: amounts.invoiceId }">Adjustments</a>
          </div>
        } @else {
          <p>No issued invoice is linked to this trip.</p>
        }
      } @else if (data && data.state === 'error') {
        <app-state kind="error" title="Billing reconciliation unavailable" [message]="data.error" [retryable]="true" (retry)="reload()" />
      } @else {
        <app-loading label="Loading booked and billed freight" />
      }
    </section>
  `,
})
export class TripBillingSummary {
  readonly tripId = input.required<string>();
  private readonly api = inject(Api);
  private readonly refresh = signal(0);
  protected readonly summary = toSignal(combineLatest([toObservable(this.tripId), toObservable(this.refresh)]).pipe(
    switchMap(([id]) => load(this.api.get<Reconciliation>('invoice-adjustments/trips/' + id))),
  ));

  protected reload(): void { this.refresh.update((count) => count + 1); }
}
