import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serviceTypes } from '../records/catalog-fleet';
import { Badge } from '../../shared/ui';
import type { ServicePrediction } from './maintenance.models';

@Component({
  selector: 'app-maintenance-thresholds',
  imports: [Badge, DatePipe, DecimalPipe, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="stack">
      @for (item of services(); track item.vehicleId + '/' + item.serviceType) {
        <article class="card card-padding stack">
          <header class="cluster">
            @if (showVehicle()) {
              <a [routerLink]="['/fleet/vehicles', item.vehicleId]">{{ item.vehicleNumber }}</a>
              @if (item.registrationNumber && item.registrationNumber !== item.vehicleNumber) {
                <span>{{ item.registrationNumber }}</span>
              }
            }
            <strong>{{ serviceTypes[item.serviceType - 1]?.label ?? 'Service' }}</strong>
            <app-badge [text]="item.status" />
          </header>
          <dl class="detail-grid">
            <div>
              <dt>Target odometer</dt>
              <dd>
                @if (item.targetOdometerKm !== null) {
                  {{ item.targetOdometerKm | number }} km · {{ item.odometerSource }}
                } @else { — }
              </dd>
            </div>
            <div><dt>Remaining distance</dt><dd>{{ item.remainingKm === null ? '—' : (item.remainingKm | number) + ' km' }}</dd></div>
            <div>
              <dt>Scheduled date</dt>
              <dd>
                @if (item.scheduledDate) {
                  {{ item.scheduledDate | date: 'd MMM yyyy' }} · {{ item.dateSource }}
                } @else { — }
              </dd>
            </div>
            <div><dt>Projected mileage date</dt><dd>{{ (item.projectedMileageDate | date: 'd MMM yyyy') ?? '—' }}</dd></div>
            <div><dt>Calculated</dt><dd>{{ item.calculatedAt | date: 'd MMM yyyy, h:mm a' : '+0530' }} IST</dd></div>
          </dl>
          @if (item.reason) { <p>{{ item.reason }}</p> }
          @if (item.serviceHistoryId) {
            <a [routerLink]="['/maintenance/service', item.serviceHistoryId]">Service record</a>
          }
        </article>
      }
    </div>
  `,
})
export class MaintenanceThresholds {
  readonly services = input.required<readonly ServicePrediction[]>();
  readonly showVehicle = input(false);
  protected readonly serviceTypes = serviceTypes;
}
