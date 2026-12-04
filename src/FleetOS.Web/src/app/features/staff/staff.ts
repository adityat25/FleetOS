import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { finalize, forkJoin, Observable, switchMap } from 'rxjs';
import { Authorization } from '../../core/access';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { ApiError } from '../../core/models/api.model';
import type { DataRow } from '../../shared/models/records.model';
import { column as c } from '../../shared/records';
import { Table } from '../../shared/table';
import { Loading, Modal, Notifications, PageHeader, readableLabel, State } from '../../shared/ui';
import { field, flag, select } from '../records/catalog-fields';
import type { RecordPayload } from '../records/models/record-form.model';
import { RecordForm } from '../records/record-form';
import type { Dialog, SetupCode, StaffRole, StaffRow } from './models/staff.model';

@Component({
  selector: 'app-staff',
  imports: [
    Loading, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatMenuModule,
    Modal, PageHeader, RecordForm, State, Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff.html',
})
export class Staff {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  protected readonly canManageSuperAdmins = computed(() => this.auth.allows({ roles: ['SuperAdmin'] }));
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly refresh = signal(0);
  protected readonly search = signal('');
  protected readonly dialog = signal<Dialog | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly state = toSignal(
    toObservable(this.refresh).pipe(
      switchMap(() =>
        load(
          forkJoin({
            staff: this.api.get<readonly StaffRow[]>('staff'),
            roles: this.api.get<readonly StaffRole[]>('staff/roles'),
          }),
        ),
      ),
    ),
  );
  protected readonly columns = [
    c('email', 'Staff email'),
    c('roleLabel', 'Role'),
    c('accountStatus', 'Account', 'badge'),
    c('confirmation', 'Password setup', 'badge'),
  ];
  protected readonly rows = computed(() => {
    const state = this.state();
    return state?.state === 'ready'
      ? state.data.staff.map((row) => ({
          ...row,
          roleLabel: readableLabel(row.role),
          accountStatus: row.isEnabled ? 'Enabled' : 'Disabled',
          confirmation: row.emailConfirmed ? 'Confirmed' : 'Pending',
        }))
      : [];
  });
  protected readonly staffFields = computed(() => {
    const state = this.state();
    const roles = state?.state === 'ready' ? state.data.roles : [];
    const role = select(
      'roleId',
      roles.map((item) => ({ value: item.id, label: readableLabel(item.name) })),
      'Role',
    );
    return this.dialog()?.mode === 'invite'
      ? [field('email', 'email', { max: 254 }), role]
      : [role, flag('isEnabled', 'Account enabled')];
  });

  protected choose(mode: 'invite' | 'edit' | 'reset', row?: DataRow): void {
    this.error.set(null);
    const staff = this.rows().find((item) => item.id === row?.id);
    if (mode === 'invite') this.dialog.set({ mode });
    else if (staff) this.dialog.set({ mode, row: staff });
  }

  protected reload(): void {
    this.refresh.update((value) => value + 1);
  }
  protected close(): void {
    if (!this.busy()) this.dialog.set(null);
  }

  protected save(payload?: RecordPayload): void {
    const dialog = this.dialog();
    if (this.busy() || !dialog || dialog.mode === 'code') return;
    this.busy.set(true);
    this.error.set(null);
    const request: Observable<SetupCode | null> =
      dialog.mode === 'invite'
        ? this.api.send<SetupCode>('POST', 'staff/invitations', payload)
        : dialog.mode === 'reset'
          ? this.api.send<SetupCode>('POST', 'staff/' + dialog.row.id + '/password-setup')
          : this.api.send<null>('PUT', 'staff/' + dialog.row.id, payload);

    request
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: (code) => {
          this.dialog.set(code ? { mode: 'code', code } : null);
          this.notifications.show(
            dialog.mode === 'invite'
              ? 'Staff invitation created.'
              : dialog.mode === 'reset'
                ? 'Password setup code issued.'
                : 'Staff access updated.',
          );
          this.reload();
        },
        error: (error) => this.error.set(readError(error, 'Could not update staff access.')),
      });
  }

  protected async copy(code: SetupCode): Promise<void> {
    try {
      await navigator.clipboard.writeText(
        'Account ID: ' + code.userId + '\nOne-time code: ' + code.token,
      );
      this.notifications.show('Setup details copied.');
    } catch {
      this.notifications.show('Clipboard unavailable. Select and copy the setup details.', true);
    }
  }
}
