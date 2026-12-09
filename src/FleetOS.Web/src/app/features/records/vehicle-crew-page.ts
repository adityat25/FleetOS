import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { vehicleCrewLink } from '../../core/navigation';
import { PageHeader } from '../../shared/ui';
import type { Reference, ReferenceItem } from './models/record-reference.model';
import { ReferencePicker } from './reference-picker';
import { VehicleCrew } from './vehicle-crew';

@Component({
  selector: 'app-vehicle-crew-page',
  imports: [PageHeader, ReferencePicker, VehicleCrew],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header [title]="title" />
    <div class="stack">
      <section class="card card-padding">
        <div class="field">
          <label id="crew-vehicle-label" for="crew-vehicle">Vehicle</label>
          <app-reference-picker
            id="crew-vehicle"
            label="Vehicle"
            [reference]="vehicleReference"
            [value]="selectedVehicle()?.id ?? null"
            (optionChange)="selectedVehicle.set($event)"
          />
        </div>
      </section>
      @if (selectedVehicle(); as vehicle) {
        <app-vehicle-crew [vehicleId]="vehicle.id" [title]="vehicle.label + ' crew'" />
      }
    </div>
  `,
})
export class VehicleCrewPage {
  protected readonly title = vehicleCrewLink.title;
  protected readonly selectedVehicle = signal<ReferenceItem | null>(null);
  protected readonly vehicleReference: Reference = {
    resource: 'vehicles',
    labelKey: 'vehicleNumber',
    params: { towable: false },
  };
}
