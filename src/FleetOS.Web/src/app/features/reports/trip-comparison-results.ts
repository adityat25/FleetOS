import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Authorization, permission } from '../../core/access';
import type { TripComparison } from './trip-comparison.models';

@Component({
  selector: 'app-trip-comparison-results',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, DecimalPipe, RouterLink],
  template: `
    <div class="stack">
      @let report = result();
      <p>{{ report.period.from | date: 'd MMM yyyy' }} to {{ inclusiveEnd(report.period.until) | date: 'd MMM yyyy' }} · {{ report.dateBasis }}</p>
      @for (vehicle of report.vehicles; track vehicle.vehicleId) {
        <article class="card card-padding stack">
          <header class="cluster">
            @if (auth.has(fleetAccess)) {
              <a [routerLink]="['/fleet/vehicles', vehicle.vehicleId]">{{ vehicle.vehicleNumber }}</a>
            } @else {
              <strong>{{ vehicle.vehicleNumber }}</strong>
            }
            @if (vehicle.registrationNumber && vehicle.registrationNumber !== vehicle.vehicleNumber) {
              <span>{{ vehicle.registrationNumber }}</span>
            }
            <span>{{ vehicle.tripCount }} completed {{ vehicle.tripCount === 1 ? 'trip' : 'trips' }}</span>
          </header>
          <dl class="detail-grid">
            @if (report.includesProfit) {
              <div><dt>Vehicle profit</dt><dd>{{ (vehicle.profit | currency: report.currency) ?? '—' }}</dd></div>
              <div><dt>Freight</dt><dd>{{ (vehicle.freight | currency: report.currency) ?? '—' }}</dd></div>
              <div><dt>Total expenses</dt><dd>{{ (vehicle.expenses | currency: report.currency) ?? '—' }}</dd></div>
              <div><dt>Margin</dt><dd>{{ vehicle.marginPercent === null ? '—' : (vehicle.marginPercent | number: '1.0-2') + '%' }}</dd></div>
            }
            @if (report.includesFuel) {
              <div><dt>Fuel cost per km</dt><dd>{{ (vehicle.fuelCostPerKm | currency: report.currency) ?? 'Unavailable' }}</dd></div>
              <div><dt>Matched fuel purchases</dt><dd>{{ (vehicle.matchedFuelCost | currency: report.currency) ?? '—' }}</dd></div>
              <div><dt>Matched distance</dt><dd>{{ vehicle.matchedDistanceKm === null ? '—' : (vehicle.matchedDistanceKm | number) + ' km' }}</dd></div>
              <div><dt>Trips with matched fuel and distance</dt><dd>{{ vehicle.fuelTripCount }}</dd></div>
            }
          </dl>
          @if (vehicle.expenseCategories.length || vehicle.dailyCrewPay || vehicle.monthlyCrewPay) {
            <details>
              <summary>Expense categories</summary>
              <dl class="detail-grid">
                @for (expense of vehicle.expenseCategories; track expense.category) {
                  <div><dt>{{ categoryLabel(expense.category) }}</dt><dd>{{ expense.amount | currency: report.currency }}</dd></div>
                }
                @if (vehicle.dailyCrewPay) {
                  <div><dt>Daily crew pay</dt><dd>{{ vehicle.dailyCrewPay | currency: report.currency }}</dd></div>
                }
                @if (vehicle.monthlyCrewPay) {
                  <div><dt>Monthly crew pay</dt><dd>{{ vehicle.monthlyCrewPay | currency: report.currency }}</dd></div>
                }
              </dl>
            </details>
          }
        </article>
      } @empty {
        <p>No vehicle activity matches this period and filter.</p>
      }
    </div>
  `,
})
export class TripComparisonResults {
  readonly result = input.required<TripComparison>();
  protected readonly auth = inject(Authorization);
  protected readonly fleetAccess = permission.read;
  protected readonly labels = ['', 'Toll', 'Driver allowance', 'Fuel', 'Loading charges', 'Unloading charges', 'Repair', 'Parking', 'Police fine', 'Miscellaneous', 'Per-trip crew pay'];

  protected categoryLabel(category: number): string {
    return this.labels.at(category) || 'Other';
  }

  protected inclusiveEnd(until: string): string {
    const date = new Date(until + 'T00:00:00Z');
    date.setUTCDate(date.getUTCDate() - 1);
    return date.toISOString().slice(0, 10);
  }
}
