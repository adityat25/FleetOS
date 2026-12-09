import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { Api } from '../../core/api';
import { load } from '../../core/load-state';
import { Loading, PageHeader, State } from '../../shared/ui';
import { TripComparisonResults } from './trip-comparison-results';
import type { TripComparison } from './trip-comparison.models';

@Component({
  selector: 'app-trip-comparison-report',
  imports: [FormsModule, Loading, MatButtonModule, PageHeader, RouterLink, State, TripComparisonResults],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header title="Vehicle trip comparison" description="Vehicle profit, recorded crew costs, and matched fuel cost per kilometre.">
      <a mat-stroked-button routerLink="/reports">All reports</a>
    </app-page-header>
    <section class="card card-padding stack">
      <form class="cluster" (ngSubmit)="apply()">
        <label>Booking from <input name="from" type="date" [(ngModel)]="from" /></label>
        <label>Booking through <input name="through" type="date" [(ngModel)]="through" /></label>
        <button mat-flat-button type="submit" [disabled]="!from || !through || from > through">Apply dates</button>
        @if (vehicleId()) {
          <button mat-stroked-button type="button" (click)="clearVehicle()">Show all vehicles</button>
        }
      </form>
      @let response = result();
      @if (response && response.state === 'ready') {
        <app-trip-comparison-results [result]="response.data" />
      } @else if (response && response.state === 'error') {
        <app-state kind="error" title="Trip comparison unavailable" [message]="response.error" [retryable]="true" (retry)="retry()" />
      } @else {
        <app-loading label="Loading vehicle trip comparison" />
      }
    </section>
  `,
})
export class TripComparisonReport {
  private readonly api = inject(Api);
  private readonly route = inject(ActivatedRoute);
  protected readonly vehicleId = signal(this.route.snapshot.queryParamMap.get('vehicleId'));
  protected from = this.route.snapshot.queryParamMap.get('from') ?? '';
  protected through = this.route.snapshot.queryParamMap.get('through') ?? '';
  private readonly params = signal(this.buildParams());
  protected readonly result = toSignal(toObservable(this.params).pipe(
    switchMap((params) => load(this.api.get<TripComparison>('analytics/vehicle-trip-comparison', params))),
  ));

  protected apply(): void {
    this.params.set(this.buildParams());
  }

  protected clearVehicle(): void {
    this.vehicleId.set(null);
    this.apply();
  }

  protected retry(): void {
    this.params.update((params) => ({ ...params }));
  }

  private buildParams(): Record<string, string> {
    const params: Record<string, string> = {};
    const vehicle = this.vehicleId();
    if (vehicle) params['vehicleId'] = vehicle;
    if (this.from && this.through) {
      const end = new Date(this.through + 'T00:00:00Z');
      end.setUTCDate(end.getUTCDate() + 1);
      params['from'] = this.from;
      params['until'] = end.toISOString().slice(0, 10);
    }
    return params;
  }
}
