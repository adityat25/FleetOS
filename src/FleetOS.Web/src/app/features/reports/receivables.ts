import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { of, switchMap } from 'rxjs';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import type { Page } from '../../core/models/api.model';
import { Pagination } from '../../shared/table';
import { Loading, PageHeader, State } from '../../shared/ui';

interface Totals {
  outstanding: number;
  overdue: number;
  customerCount: number;
  currency: string;
}

interface CustomerBalance {
  customerId: string;
  customerName: string;
  outstanding: number;
  overdue: number;
  invoiceCount: number;
  oldestOverdueDate: string | null;
}

interface InvoiceBalance {
  invoiceId: string;
  invoiceNumber: string;
  dueDate: string;
  originalAmount: number;
  allocatedPayments: number;
  outstanding: number;
  isOverdue: boolean;
}

@Component({
  selector: 'app-receivables-summary',
  imports: [CurrencyPipe, Loading, MatButtonModule, RouterLink, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card card-padding stack" aria-label="Customer dues">
      <header class="cluster">
        <h2>Customer dues</h2>
        <a mat-stroked-button routerLink="/reports/receivables">View receivables</a>
      </header>
      @let result = totals();
      @if (result && result.state === 'ready') {
        <dl class="detail-grid">
          <div><dt>Total outstanding</dt><dd>{{ result.data.outstanding | currency: result.data.currency }}</dd></div>
          <div><dt>Overdue</dt><dd>{{ result.data.overdue | currency: result.data.currency }}</dd></div>
          <div><dt>Customers with a balance</dt><dd>{{ result.data.customerCount }}</dd></div>
        </dl>
      } @else if (result && result.state === 'error') {
        <app-state kind="error" title="Customer dues unavailable" [message]="result.error" [retryable]="true" (retry)="reload()" />
      } @else {
        <app-loading label="Loading customer dues" />
      }
    </section>
  `,
})
export class ReceivablesSummary {
  private readonly api = inject(Api);
  private readonly refresh = signal(0);
  protected readonly totals = toSignal(toObservable(this.refresh).pipe(
    switchMap(() => load(this.api.get<Totals>('receivables/summary'))),
  ));

  protected reload(): void { this.refresh.update((count) => count + 1); }
}

@Component({
  selector: 'app-receivables',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, FormsModule, Loading, MatButtonModule, PageHeader, Pagination, ReceivablesSummary, RouterLink, State],
  template: `
    <app-page-header title="Customer receivables" description="Outstanding balances on issued invoices.">
      <a mat-stroked-button routerLink="/reports">All reports</a>
    </app-page-header>
    <div class="stack">
      <app-receivables-summary />
      <section class="card card-padding stack" aria-label="Customers with dues">
        <form class="cluster" (ngSubmit)="filter()">
          <label>Customer search <input name="search" type="search" maxlength="100" [(ngModel)]="search" /></label>
          <label><input name="overdue" type="checkbox" [(ngModel)]="overdueOnly" /> Overdue only</label>
          <button mat-flat-button type="submit">Apply filters</button>
        </form>
        @let result = page();
        @if (result && result.state === 'ready') {
          @for (customer of result.data.items; track customer.customerId) {
            <article class="card card-padding stack">
              <header class="cluster">
                <h2>{{ customer.customerName }}</h2>
                <button mat-stroked-button type="button" [attr.aria-expanded]="selected() === customer.customerId"
                  (click)="toggle(customer.customerId)">
                  {{ selected() === customer.customerId ? 'Hide invoices' : 'Show invoices' }}
                </button>
              </header>
              <dl class="detail-grid">
                <div><dt>Outstanding</dt><dd>{{ customer.outstanding | currency: 'INR' }}</dd></div>
                <div><dt>Overdue</dt><dd>{{ customer.overdue | currency: 'INR' }}</dd></div>
                <div><dt>Open invoices</dt><dd>{{ customer.invoiceCount }}</dd></div>
                <div><dt>Oldest overdue date</dt><dd>{{ (customer.oldestOverdueDate | date: 'd MMM yyyy') ?? '—' }}</dd></div>
              </dl>
              @if (selected() === customer.customerId) {
                @let detail = invoicePage();
                @if (detail && detail.state === 'ready') {
                  @for (invoice of detail.data.items; track invoice.invoiceId) {
                    <div class="stack">
                      <strong><a [routerLink]="['/billing/invoices', invoice.invoiceId]">{{ invoice.invoiceNumber }}</a></strong>
                      <dl class="detail-grid">
                        <div><dt>Due date</dt><dd>{{ invoice.dueDate | date: 'd MMM yyyy' }} @if (invoice.isOverdue) { · Overdue }</dd></div>
                        <div><dt>Original amount</dt><dd>{{ invoice.originalAmount | currency: 'INR' }}</dd></div>
                        <div><dt>Allocated payments</dt><dd>{{ invoice.allocatedPayments | currency: 'INR' }}</dd></div>
                        <div><dt>Remaining balance</dt><dd>{{ invoice.outstanding | currency: 'INR' }}</dd></div>
                      </dl>
                    </div>
                  }
                  <app-pagination [page]="detail.data" (pageChange)="goInvoice($event)" (sizeChange)="resizeInvoice($event)" />
                } @else if (detail && detail.state === 'error') {
                  <app-state kind="error" title="Invoices unavailable" [message]="detail.error" [retryable]="true" (retry)="goInvoice(detailQuery().pageNumber)" />
                } @else {
                  <app-loading label="Loading customer invoices" />
                }
              }
            </article>
          } @empty {
            <app-state title="No customers match these filters" />
          }
          <app-pagination [page]="result.data" (pageChange)="go($event)" (sizeChange)="resize($event)" />
        } @else if (result && result.state === 'error') {
          <app-state kind="error" title="Receivables unavailable" [message]="result.error" [retryable]="true" (retry)="go(query().pageNumber)" />
        } @else {
          <app-loading label="Loading customer receivables" />
        }
      </section>
    </div>
  `,
})
export class Receivables {
  private readonly api = inject(Api);
  protected search = '';
  protected overdueOnly = false;
  protected readonly selected = signal<string | null>(null);
  protected readonly query = signal({ pageNumber: 1, pageSize: 10, search: '', overdueOnly: 'false' });
  protected readonly detailQuery = signal({ pageNumber: 1, pageSize: 10 });
  private readonly invoiceQuery = computed(() => {
    const customer = this.selected();
    return customer ? { customer, ...this.detailQuery() } : null;
  });
  protected readonly page = toSignal(toObservable(this.query).pipe(
    switchMap((query) => load(this.api.get<Page<CustomerBalance>>('receivables/customers', query))),
  ));
  protected readonly invoicePage = toSignal(toObservable(this.invoiceQuery).pipe(
    switchMap((query) => query ? load(this.api.get<Page<InvoiceBalance>>(
      'receivables/customers/' + query.customer + '/invoices',
      { pageNumber: query.pageNumber, pageSize: query.pageSize },
    )) : of(null)),
  ));

  protected filter(): void {
    this.selected.set(null);
    this.query.update((query) => ({ ...query, search: this.search.trim(), overdueOnly: String(this.overdueOnly), pageNumber: 1 }));
  }

  protected go(pageNumber: number): void {
    this.selected.set(null);
    this.query.update((query) => ({ ...query, pageNumber }));
  }

  protected resize(pageSize: number): void {
    this.query.update((query) => ({ ...query, pageSize, pageNumber: 1 }));
  }

  protected toggle(customer: string): void {
    this.selected.update((id) => id === customer ? null : customer);
    this.goInvoice(1);
  }

  protected goInvoice(pageNumber: number): void {
    this.detailQuery.update((query) => ({ ...query, pageNumber }));
  }

  protected resizeInvoice(pageSize: number): void {
    this.detailQuery.set({ pageSize, pageNumber: 1 });
  }
}
