import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { finalize, switchMap } from 'rxjs';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import { Badge, Loading, Notifications, PageHeader, State } from '../../shared/ui';
import { serviceTypes } from '../records/catalog-fleet';
import type { MaintenanceTemplate, ServiceInterval, TemplateDraft, VehicleTypeOption } from './maintenance.models';

@Component({
  selector: 'app-maintenance-templates',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Badge, FormsModule, Loading, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule,
    MatSelectModule, PageHeader, State,
  ],
  templateUrl: './maintenance-templates.html',
  styleUrl: './maintenance-templates.scss',
})
export class MaintenanceTemplates {
  private readonly api = inject(Api);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly refresh = signal(0);
  protected readonly services = serviceTypes;
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly editingId = signal<string | null>(null);
  protected readonly draft = signal<EditableDraft | null>(null);
  protected readonly templates = toSignal(toObservable(this.refresh).pipe(
    switchMap(() => load(this.api.get<readonly MaintenanceTemplate[]>('vehicle-maintenance/templates'))),
  ));
  protected readonly types = toSignal(toObservable(this.refresh).pipe(
    switchMap(() => load(this.api.get<readonly VehicleTypeOption[]>('vehicle-maintenance/types'))),
  ));

  protected edit(template?: MaintenanceTemplate, inPlace = false): void {
    this.error.set('');
    this.editingId.set(inPlace ? template?.id ?? null : null);
    this.draft.set(template ? {
      vehicleTypeId: template.vehicleTypeId,
      manufacturer: template.manufacturer,
      model: template.model,
      engineVariant: template.engineVariant,
      modelYearFrom: template.modelYearFrom,
      modelYearTo: template.modelYearTo,
      operatingProfile: template.operatingProfile,
      sourceReference: template.sourceReference,
      items: template.items.map((item) => ({ ...item })),
      revision: inPlace ? template.revision : undefined,
    } : {
      vehicleTypeId: null, manufacturer: '', model: '', engineVariant: null, modelYearFrom: null,
      modelYearTo: null, operatingProfile: null, sourceReference: null, items: [],
    });
  }

  protected addService(draft: EditableDraft): void {
    draft.items.push({ serviceType: null, intervalKm: null, intervalMonths: null });
  }

  protected cancelDraft(): void {
    this.draft.set(null);
    this.error.set('');
  }

  protected save(draft: EditableDraft): void {
    const id = this.editingId();
    this.send(id ? 'PUT' : 'POST', id ? 'templates/' + id : 'templates', draft, 'Template draft saved.');
  }

  protected changeStatus(template: MaintenanceTemplate, action: 'publish' | 'deactivate'): void {
    this.send('POST', 'templates/' + template.id + '/' + action, { revision: template.revision },
      action === 'publish' ? 'Template published.' : 'Template deactivated.');
  }

  protected reload(): void {
    this.refresh.update((value) => value + 1);
  }

  private send(method: 'POST' | 'PUT', path: string, body: object, message: string): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.api.send(method, 'vehicle-maintenance/' + path, body)
      .pipe(takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => { this.notifications.show(message); this.draft.set(null); this.reload(); },
        error: (failure: unknown) => this.error.set(readError(failure).message),
      });
  }
}

type EditableDraft = Omit<TemplateDraft, 'vehicleTypeId' | 'items'> & {
  vehicleTypeId: number | null;
  items: (Omit<ServiceInterval, 'serviceType'> & { serviceType: number | null })[];
};
