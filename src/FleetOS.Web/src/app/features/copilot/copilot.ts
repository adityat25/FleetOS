import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Api, readError } from '../../core/api';
import { Authorization, permission } from '../../core/access';
import { column, valueLabel } from '../../shared/records';
import { PageHeader, State } from '../../shared/ui';
import type { ChatResponse, Exchange } from './models/copilot.model';
import { MaintenanceThresholds } from '../maintenance/maintenance-thresholds';
import { TripComparisonResults } from '../reports/trip-comparison-results';

@Component({
  selector: 'app-copilot',
  imports: [CurrencyPipe, DatePipe, MaintenanceThresholds, TripComparisonResults, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatProgressBarModule, PageHeader, ReactiveFormsModule, RouterLink, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header title="Fleet Copilot" description="Ask for help with fleet operations." />
    <section class="card card-padding stack" aria-label="Fleet Copilot">
      @if (!messages().length) {
        <app-state
          title="Ask Fleet Copilot"
          [message]="auth.has(maintenanceAccess) ? 'Try asking which vehicles need service next.' : 'Ask for help with fleet operations.'"
        />
      }
      <div role="log" aria-label="Copilot messages" class="stack">
        @for (message of messages(); track message.id) {
          <article class="stack">
            <div class="message message-staff">
              <h3>You</h3>
              <p>{{ message.prompt }}</p>
            </div>
            @if (message.answer) {
              <div class="message">
                <h3>Fleet Copilot</h3>
                <p>{{ message.answer }}</p>
                @if (message.scheduledMaintenance?.length) {
                  <app-maintenance-thresholds [services]="message.scheduledMaintenance ?? []" [showVehicle]="true" />
                }
                @if (message.tripComparison; as comparison) {
                  <app-trip-comparison-results [result]="comparison" />
                  <a routerLink="/reports/vehicle-comparison"
                    [queryParams]="{ from: comparison.period.from, through: inclusiveEnd(comparison.period.until) }">Vehicle trip comparison report</a>
                }
                @if (message.billingReconciliation; as reconciliation) {
                  <section class="card card-padding stack">
                    <h4>Booked and billed freight</h4>
                    <dl class="detail-grid">
                      <div><dt>Original booked freight</dt><dd>{{ (reconciliation.bookedFreight | currency: reconciliation.currency) ?? 'Unavailable' }}</dd></div>
                      <div><dt>Invoice total</dt><dd>{{ (reconciliation.billedAmount | currency: reconciliation.currency) ?? 'No issued invoice' }}</dd></div>
                      <div><dt>Posted charges</dt><dd>{{ reconciliation.postedCharges | currency: reconciliation.currency }}</dd></div>
                      <div><dt>Posted deductions</dt><dd>{{ reconciliation.postedDeductions | currency: reconciliation.currency }}</dd></div>
                      <div><dt>Pending deductions</dt><dd>{{ reconciliation.pendingDeductions | currency: reconciliation.currency }}</dd></div>
                      <div><dt>Approved deductions awaiting posting</dt><dd>{{ reconciliation.approvedUnpostedDeductions | currency: reconciliation.currency }}</dd></div>
                      @if (reconciliation.creditBalance > 0) {
                        <div><dt>Invoice credit balance</dt><dd>{{ reconciliation.creditBalance | currency: reconciliation.currency }}</dd></div>
                      }
                    </dl>
                    @if (reconciliation.invoiceId) {
                      <div class="cluster">
                        <a [routerLink]="['/billing/invoices', reconciliation.invoiceId]">{{ reconciliation.invoiceNumber }}</a>
                        <a routerLink="/reports/invoice-adjustments" [queryParams]="{ invoiceId: reconciliation.invoiceId }">Invoice adjustments</a>
                      </div>
                    }
                  </section>
                }
                @if (message.adjustmentStatus; as adjustments) {
                  <section class="card card-padding stack">
                    <h4>Invoice adjustments</h4>
                    <p>{{ adjustments.totalRecords }} matching requests</p>
                    @if (adjustments.requests.length) {
                      <ul>
                        @for (request of adjustments.requests; track request.id) {
                          <li>{{ request.state }} · {{ request.kind }} · {{ request.amount | currency: 'INR' }}
                            · <a [routerLink]="['/billing/invoices', request.invoiceId]">{{ request.invoiceNumber }}</a>
                          </li>
                        }
                      </ul>
                    }
                    <a routerLink="/reports/invoice-adjustments" [queryParams]="{ state: adjustments.state }">Open approval queue</a>
                  </section>
                }
                @if (message.cashForecast; as forecast) {
                  <section class="card card-padding stack">
                    <h4>{{ forecast.scenario }} cash forecast · {{ forecast.from | date: 'MMMM yyyy' }}</h4>
                    <dl class="detail-grid">
                      <div><dt>Opening cash</dt><dd>{{ forecast.openingCash | currency: forecast.currency }}</dd></div>
                      <div><dt>Upcoming EMIs</dt><dd>{{ forecast.financingDue | currency: forecast.currency }}</dd></div>
                      <div><dt>Dated outflows</dt><dd>{{ forecast.datedOutflows | currency: forecast.currency }}</dd></div>
                      <div><dt>Dated receipts</dt><dd>{{ forecast.datedReceipts | currency: forecast.currency }}</dd></div>
                      <div><dt>Peak shortfall</dt><dd>{{ forecast.peakShortfall | currency: forecast.currency }} · {{ forecast.minimumBalanceDate | date: 'd MMM yyyy' }}</dd></div>
                    </dl>
                    <a routerLink="/reports/cash-forecast" [queryParams]="{ snapshot: forecast.snapshotId }">Open published forecast snapshot</a>
                  </section>
                }
                @if (message.maintenancePredictions?.length) {
                  <h4>FleetOS maintenance estimates</h4>
                  <ol>
                    @for (estimate of message.maintenancePredictions; track estimate.vehicleId) {
                      <li>
                        <a [routerLink]="['/fleet/vehicles', estimate.vehicleId]">{{ estimate.vehicleNumber }}</a>
                        @if (estimate.predictedServiceDate) {
                          · Estimated service {{ formatDate(estimate.predictedServiceDate) }}
                        }
                        · Calculated {{ formatCalculated(estimate.generatedAt) }}
                        @if (estimate.predictionReason) {
                          <p>{{ estimate.predictionReason }}</p>
                        }
                      </li>
                    }
                  </ol>
                }
              </div>
            }
            @if (message.error) {
              <p class="alert alert-error" role="alert">{{ message.error }}</p>
            }
          </article>
        }
      </div>
      <form class="stack" (submit)="$event.preventDefault(); send()">
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Your question</mat-label>
          <textarea matInput id="copilot-prompt" rows="3" maxlength="2000" [formControl]="prompt" required></textarea>
        </mat-form-field>
        @if (busy()) {
          <mat-progress-bar mode="indeterminate" aria-label="Waiting for Copilot" />
        }
        <div class="form-actions">
          <button mat-flat-button type="submit" [disabled]="busy() || !prompt.value.trim()">
            <mat-icon aria-hidden="true">send</mat-icon>
            {{ busy() ? 'Waiting for reply…' : 'Send question' }}
          </button>
        </div>
      </form>
    </section>
  `,
})
export class Copilot {
  private readonly api = inject(Api);
  private readonly destroy = inject(DestroyRef);
  protected readonly auth = inject(Authorization);
  protected readonly maintenanceAccess = permission.maintenancePredictions;
  protected readonly messages = signal<readonly Exchange[]>([]);
  protected readonly busy = signal(false);
  protected readonly prompt = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  private counter = 0;
  private contextToken: string | null = null;

  protected send(): void {
    const question = this.prompt.value.trim();
    if (!question || this.busy()) return;
    const recentQuestions = this.messages()
      .filter((message) => !!message.answer)
      .slice(-4)
      .map((message) => message.prompt);
    const id = ++this.counter;
    this.messages.update((messages) => [...messages, { id, prompt: question }]);
    this.prompt.reset();
    this.busy.set(true);
    this.api
      .send<ChatResponse>('POST', 'ai/conversation', { question, recentQuestions, contextToken: this.contextToken })
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: ({ answer, maintenancePredictions, scheduledMaintenance, tripComparison, cashForecast, billingReconciliation, adjustmentStatus, contextToken }) => {
          this.contextToken = contextToken ?? null;
          this.update(id, {
            answer: answer || 'Fleet Copilot returned an empty reply.',
            maintenancePredictions,
            scheduledMaintenance,
            tripComparison,
            cashForecast,
            billingReconciliation,
            adjustmentStatus,
          });
        },
        error: (error) =>
          this.update(id, {
            error: readError(error, 'Fleet Copilot could not answer right now.').message,
          }),
      });
  }

  protected inclusiveEnd(until: string): string {
    const date = new Date(until + 'T00:00:00Z');
    date.setUTCDate(date.getUTCDate() - 1);
    return date.toISOString().slice(0, 10);
  }

  protected formatDate(value: string): string {
    return valueLabel(value.slice(0, 10), column('predictedServiceDate', '', 'date'));
  }

  protected formatCalculated(value: string): string {
    return valueLabel(value, column('generatedAt', '', 'datetime'));
  }

  private update(id: number, data: Partial<Exchange>): void {
    this.messages.update((messages) =>
      messages.map((message) => (message.id === id ? { ...message, ...data } : message)),
    );
  }
}
