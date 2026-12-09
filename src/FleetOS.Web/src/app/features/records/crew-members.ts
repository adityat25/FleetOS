import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { finalize, of, switchMap } from 'rxjs';
import { Authorization, permission } from '../../core/access';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { ApiError } from '../../core/models/api.model';
import type { DataRow } from '../../shared/models/records.model';
import { Loading, Modal, Notifications, PageHeader, State } from '../../shared/ui';
import { crewPayBases, crewProfileFields, crewRateFields, vehicleCrewRoles } from './crew-fields';
import type { RecordPayload } from './models/record-form.model';
import { RecordForm } from './record-form';

interface PayRate {
  id: string;
  amount: number;
  payBasis: number;
  effectiveFrom: string;
}

interface CrewProfile extends DataRow {
  name: string;
  defaultRole: number | null;
  currentRate: PayRate | null;
}

type Editor =
  | { kind: 'add' }
  | { kind: 'edit' | 'rate' | 'history'; member: CrewProfile };

@Component({
  selector: 'app-crew-members',
  imports: [
    CurrencyPipe, DatePipe, FormsModule, Loading, MatButtonModule, MatFormFieldModule,
    MatInputModule, Modal, PageHeader, RecordForm, State,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './crew-members.html',
  styles: `
    .crew-member-table {
      max-inline-size: 100%;
      overflow-x: auto;
    }

    .crew-member-table table {
      inline-size: 100%;
    }
  `,
})
export class CrewMembers {
  private readonly api = inject(Api);
  private readonly auth = inject(Authorization);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  protected readonly canWrite = computed(() => this.auth.has(permission.write));
  protected readonly canReadCosts = computed(() => this.auth.has(permission.costs));
  private readonly listQuery = signal({ page: 1, search: '' });
  protected search = '';
  protected readonly state = toSignal(toObservable(this.listQuery).pipe(
    switchMap(({ page, search }) => load(this.api.page<CrewProfile>('crew-members', page, 10, { search }))),
  ));
  protected readonly editor = signal<Editor | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  private readonly historyMember = computed(() => {
    const editor = this.editor();
    return editor?.kind === 'history' ? editor.member.id : null;
  });
  protected readonly history = toSignal(toObservable(this.historyMember).pipe(
    switchMap((id) => id ? load(this.api.get<PayRate[]>('crew-members/' + id + '/rates')) : of(null)),
  ));
  protected readonly addFields = [...crewProfileFields, ...crewRateFields];
  protected readonly profileFields = crewProfileFields;
  protected readonly rateFields = crewRateFields;

  protected roleLabel(value: number | null): string {
    return vehicleCrewRoles.find((role) => role.value === value)?.label ?? 'Choose a default role';
  }

  protected payLabel(value: number): string {
    return crewPayBases.find((basis) => basis.value === value)?.label ?? '';
  }

  protected goTo(page = 1): void {
    this.listQuery.set({ page, search: this.search.trim() });
  }

  protected open(editor: Editor): void {
    this.error.set(null);
    this.editor.set(editor);
  }

  protected close(): void {
    if (!this.busy()) this.editor.set(null);
  }

  protected save(payload: RecordPayload): void {
    const editor = this.editor();
    if (!editor || editor.kind === 'history' || this.busy() || !this.canWrite()) return;

    const { name, defaultRole, amount, payBasis, effectiveFrom } = payload;
    const profile = { name, defaultRole };
    const rate = { amount, payBasis, effectiveFrom };
    const root = 'crew-members';
    const endpoint = editor.kind === 'add' ? root :
      root + '/' + editor.member.id + (editor.kind === 'rate' ? '/rates' : '');
    const body = editor.kind === 'add' ? { ...profile, rate } : editor.kind === 'rate' ? rate : profile;

    this.busy.set(true);
    this.error.set(null);
    this.api.send(editor.kind === 'edit' ? 'PUT' : 'POST', endpoint, body).pipe(
      takeUntilDestroyed(this.destroy),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: () => {
        this.editor.set(null);
        this.listQuery.update((query) => ({ ...query }));
        this.notifications.show(editor.kind === 'rate' ? 'Pay rate saved.' : 'Crew profile saved.');
      },
      error: (error) => this.error.set(readError(error, 'Could not save the crew record.')),
    });
  }
}
