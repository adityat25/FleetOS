import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import { LayoutViewport } from '../../layouts/responsive-layout';
import { apiDate } from '../../shared/records';
import { Loading, Modal, Notifications, State } from '../../shared/ui';
import { dateOnlyValue, recordDateProviders } from './record-date';

const roles = { 1: 'Driver', 2: 'Conductor', 3: 'Cleaner' } as const;
type Role = keyof typeof roles;

interface CrewAssignment {
  id: string;
  name: string;
  role: Role;
  assignedOn: string;
  releasedOn: string | null;
  canRecordDuty: boolean;
}

interface CrewMemberOption {
  id: string;
  name: string;
  defaultRole: 2 | 3;
}

interface DutyEntry {
  id: string;
  name: string;
  dutyOn: string;
  amount: number;
}

interface CrewRoster {
  today: string;
  canAssign: boolean;
  assignments: CrewAssignment[];
  availableMembers: CrewMemberOption[];
  recentDuty: DutyEntry[];
}

@Component({
  selector: 'app-vehicle-crew',
  imports: [
    CurrencyPipe,
    DatePipe,
    FormsModule,
    Loading,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    Modal,
    RouterLink,
    State,
  ],
  providers: recordDateProviders,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vehicle-crew.html',
  styles: `
    mat-form-field {
      min-inline-size: 0;
    }

    .crew-form-actions {
      padding-block-start: var(--space-4);
      border-block-start: 1px solid var(--color-border);
    }
  `,
})
export class VehicleCrew {
  readonly vehicleId = input.required<string>();
  readonly title = input('Vehicle crew');

  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly refresh = signal(0);
  private readonly endpoint = computed(() => 'vehicles/' + this.vehicleId() + '/crew');
  private readonly query = computed(() => [this.endpoint(), this.refresh()] as const);

  protected readonly roles = roles;
  protected readonly viewport = inject(LayoutViewport);
  protected readonly canWrite = computed(() => this.auth.has(permission.write));
  protected readonly roster = toSignal(
    toObservable(this.query).pipe(
      switchMap(([endpoint]) => load(this.api.get<CrewRoster>(endpoint))),
    ),
  );
  protected readonly active = computed(() => this.assignments().filter((row) => !row.releasedOn));
  protected readonly history = computed(() => this.assignments().filter((row) => !!row.releasedOn));
  private readonly assignments = computed(() => {
    const state = this.roster();
    return state?.state === 'ready' ? state.data.assignments : [];
  });

  protected readonly adding = signal(false);
  protected readonly releasing = signal<CrewAssignment | null>(null);
  protected readonly recordingDuty = signal<CrewAssignment | null>(null);
  protected readonly removingDuty = signal<DutyEntry | null>(null);
  protected readonly today = computed(() => {
    const state = this.roster();
    return state?.state === 'ready' ? apiDate(state.data.today) : null;
  });
  protected readonly releaseFrom = computed(() => {
    const assignment = this.releasing();
    return assignment ? apiDate(assignment.assignedOn) : null;
  });
  protected readonly dutyFrom = computed(() => {
    const assignment = this.recordingDuty();
    return assignment ? apiDate(assignment.assignedOn) : null;
  });
  protected readonly dutyThrough = computed(() => {
    const today = this.today();
    const releasedOn = this.recordingDuty()?.releasedOn;
    if (!releasedOn) return today;
    const previousDay = apiDate(releasedOn);
    previousDay.setDate(previousDay.getDate() - 1);
    return previousDay;
  });
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected member: CrewMemberOption | null = null;
  protected assignedOn: Date | null = null;
  protected releasedOn: Date | null = null;
  protected dutyOn: Date | null = null;

  protected reload(): void {
    this.refresh.update((value) => value + 1);
  }

  protected openAssign(): void {
    this.member = null;
    this.assignedOn = this.today();
    this.error.set('');
    this.adding.set(true);
  }

  protected openRelease(assignment: CrewAssignment): void {
    this.releasedOn = this.today();
    this.error.set('');
    this.releasing.set(assignment);
  }

  protected openDuty(assignment: CrewAssignment): void {
    this.error.set('');
    this.recordingDuty.set(assignment);
    this.dutyOn = this.dutyThrough();
  }

  protected openRemoveDuty(duty: DutyEntry): void {
    this.error.set('');
    this.removingDuty.set(duty);
  }

  protected close(): void {
    if (this.busy()) return;
    this.adding.set(false);
    this.releasing.set(null);
    this.recordingDuty.set(null);
    this.removingDuty.set(null);
  }

  protected assign(): void {
    const assignedOn = dateOnlyValue(this.assignedOn);
    const member = this.member;
    if (!member || !assignedOn) return;

    this.save('POST', this.endpoint(), {
      crewMemberId: member.id,
      role: member.defaultRole,
      assignedOn,
    }, 'Crew member assigned.');
  }

  protected release(assignment: CrewAssignment): void {
    const releasedOn = dateOnlyValue(this.releasedOn);
    if (!releasedOn || releasedOn < assignment.assignedOn) return;

    this.save('PUT', this.endpoint() + '/' + assignment.id + '/release', {
      releasedOn,
    }, 'Crew member released.');
  }

  protected recordDuty(assignment: CrewAssignment): void {
    const dutyOn = dateOnlyValue(this.dutyOn);
    if (!dutyOn) return;

    this.save('POST', this.endpoint() + '/' + assignment.id + '/duty', { dutyOn }, 'Duty day recorded.');
  }

  protected removeDuty(duty: DutyEntry): void {
    this.save('DELETE', this.endpoint() + '/duty/' + duty.id, undefined, 'Duty day removed.');
  }

  private save(method: 'POST' | 'PUT' | 'DELETE', endpoint: string, body: object | undefined, message: string): void {
    if (!this.canWrite() || this.busy()) return;

    this.busy.set(true);
    this.error.set('');
    this.api.send(method, endpoint, body).pipe(
      takeUntilDestroyed(this.destroy),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: () => {
        this.adding.set(false);
        this.releasing.set(null);
        this.recordingDuty.set(null);
        this.removingDuty.set(null);
        this.notifications.show(message);
        this.reload();
      },
      error: (error) => this.error.set(readError(error, 'Could not update the vehicle crew.').message),
    });
  }
}
