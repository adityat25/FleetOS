import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { Page } from '../../core/models/api.model';
import { Pagination } from '../../shared/table';
import { Loading, Notifications, PageHeader, State } from '../../shared/ui';
import type { VehicleTypeOption } from '../maintenance/maintenance.models';
import type { Reference } from '../records/models/record-reference.model';
import { ReferencePicker } from '../records/reference-picker';

interface RateAgreement {
  id: string;
  customerName: string;
  routeCode: string | null;
  vehicleType: string;
  effectiveFrom: string;
  effectiveUntil: string | null;
  rate: number;
  currency: string;
  sourceReference: string;
  version: number;
  isActive: boolean;
}

@Component({
  selector: 'app-customer-rates',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, FormsModule, Loading, MatButtonModule, PageHeader, Pagination, ReferencePicker, RouterLink, State],
  template: `
    <app-page-header title="Customer rates" description="Effective-dated flat rates by customer, vehicle type, and route.">
      <a mat-stroked-button routerLink="/reports">All reports</a>
    </app-page-header>
    <div class="stack">
      <section class="card card-padding stack">
        <h2>Add agreement</h2>
        @let typeResult = types();
        @if (typeResult && typeResult.state === 'ready') {
          <form class="stack" #form="ngForm" (ngSubmit)="save()">
            <div class="cluster">
              <app-reference-picker id="rate-customer" label="Customer" [reference]="customerReference"
                [value]="customerId" (optionChange)="customerId = $event?.id ?? null" />
              <app-reference-picker id="rate-route" label="Route (optional)" [reference]="routeReference"
                [value]="routeId" (optionChange)="routeId = $event?.id ?? null" />
              <label>Vehicle type
                <select name="type" [(ngModel)]="vehicleTypeId" required>
                  <option [ngValue]="null">Choose type</option>
                  @for (type of typeResult.data; track type.id) {
                    <option [ngValue]="type.id">{{ type.name }}</option>
                  }
                </select>
              </label>
              <label>Effective from <input name="start" type="date" [(ngModel)]="effectiveFrom" required /></label>
              <label>End date (exclusive) <input name="end" type="date" [(ngModel)]="effectiveUntil" /></label>
              <label>Flat rate (₹) <input name="rate" type="number" min="0.01" step="0.01" [(ngModel)]="rate" required /></label>
              <label>Source reference <input name="source" maxlength="300" [(ngModel)]="sourceReference" required /></label>
            </div>
            <div class="form-actions">
              <button mat-flat-button type="submit" [disabled]="busy() || form.invalid || !customerId">Save agreement</button>
            </div>
          </form>
        } @else if (typeResult && typeResult.state === 'error') {
          <app-state kind="error" title="Vehicle types unavailable" [message]="typeResult.error" />
        } @else {
          <app-loading label="Loading vehicle types" />
        }
        @if (error()) { <p role="alert" class="alert alert-error">{{ error() }}</p> }
      </section>

      @let response = agreements();
      @if (response && response.state === 'ready') {
        @for (agreement of response.data.items; track agreement.id) {
          <article class="card card-padding stack">
            <h2>{{ agreement.customerName }} · {{ agreement.vehicleType }} · v{{ agreement.version }}</h2>
            <dl class="detail-grid">
              <div><dt>Route</dt><dd>{{ agreement.routeCode ?? 'Any route' }}</dd></div>
              <div><dt>Flat rate</dt><dd>{{ agreement.rate | currency: agreement.currency }}</dd></div>
              <div><dt>Effective from</dt><dd>{{ agreement.effectiveFrom | date: 'd MMM yyyy' }}</dd></div>
              <div><dt>End date (exclusive)</dt><dd>{{ (agreement.effectiveUntil | date: 'd MMM yyyy') ?? 'Open ended' }}</dd></div>
              <div><dt>Source</dt><dd>{{ agreement.sourceReference }}</dd></div>
              <div><dt>Status</dt><dd>{{ agreement.isActive ? 'Active' : 'Inactive' }}</dd></div>
            </dl>
            @if (agreement.isActive) {
              <div><button mat-stroked-button type="button" (click)="deactivate(agreement.id)" [disabled]="busy()">Deactivate agreement</button></div>
            }
          </article>
        } @empty {
          <app-state title="No customer rates have been recorded" />
        }
        <app-pagination [page]="response.data" (pageChange)="page($event)" (sizeChange)="size($event)" />
      } @else if (response && response.state === 'error') {
        <app-state kind="error" title="Customer rates unavailable" [message]="response.error" [retryable]="true" (retry)="page(query().pageNumber)" />
      } @else {
        <app-loading label="Loading customer agreements" />
      }
    </div>
  `,
})
export class CustomerRates {
  private readonly api = inject(Api);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  protected readonly customerReference: Reference = { resource: 'customers', labelKey: 'customerName', billingLookup: 'customers' };
  protected readonly routeReference: Reference = { resource: 'routes', labelKey: 'routeCode', billingLookup: 'routes' };
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly query = signal({ pageNumber: 1, pageSize: 10 });
  protected readonly types = toSignal(load(this.api.get<readonly VehicleTypeOption[]>('trip-pricing/vehicle-types')));
  protected readonly agreements = toSignal(toObservable(this.query).pipe(
    switchMap((query) => load(this.api.get<Page<RateAgreement>>('trip-pricing/agreements', query))),
  ));
  protected customerId: string | null = null;
  protected routeId: string | null = null;
  protected vehicleTypeId: number | null = null;
  protected effectiveFrom = '';
  protected effectiveUntil = '';
  protected rate: number | null = null;
  protected sourceReference = '';

  protected save(): void {
    this.send('trip-pricing/agreements', {
      customerId: this.customerId, routeId: this.routeId, vehicleTypeId: this.vehicleTypeId,
      effectiveFrom: this.effectiveFrom, effectiveUntil: this.effectiveUntil || null, rate: this.rate,
      sourceReference: this.sourceReference,
    }, 'Rate agreement saved.');
  }

  protected deactivate(id: string): void {
    this.send('trip-pricing/agreements/' + id + '/deactivate', {}, 'Rate agreement deactivated.');
  }

  protected page(pageNumber: number): void { this.query.update((previous) => ({ ...previous, pageNumber })); }
  protected size(pageSize: number): void { this.query.set({ pageNumber: 1, pageSize }); }

  private send(endpoint: string, body: object, message: string): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.api.send('POST', endpoint, body)
      .pipe(takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => { this.notifications.show(message); this.page(this.query().pageNumber); },
        error: (failure: unknown) => this.error.set(readError(failure).message),
      });
  }
}
