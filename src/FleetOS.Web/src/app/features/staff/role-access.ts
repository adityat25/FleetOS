import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { finalize, switchMap } from 'rxjs';
import { permission } from '../../core/access';
import { Api, readError } from '../../core/api';
import { load } from '../../core/load-state';
import type { Permission } from '../../core/models/access.model';
import { SessionService } from '../../core/session';
import { Loading, Notifications, PageHeader, readableLabel, State } from '../../shared/ui';
import type { RoleAccessData } from './models/role-access.model';

@Component({
  selector: 'app-role-access',
  imports: [Loading, MatButtonModule, MatCheckboxModule, MatFormFieldModule, MatSelectModule, PageHeader, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './role-access.html',
  styles: `
    .permission-option { display: block; padding-block: var(--space-2); border-block-end: 1px solid var(--color-border); }
    .role-picker { max-inline-size: 24rem; inline-size: 100%; }
  `,
})
export class RoleAccess {
  private readonly api = inject(Api);
  private readonly session = inject(SessionService);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(Notifications);
  private readonly updates = signal(0);
  private readonly selected = signal('');
  private readonly draft = signal<readonly Permission[] | null>(null);
  protected readonly roleLabel = readableLabel;
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly state = toSignal(
    toObservable(this.updates).pipe(switchMap(() => load(this.api.get<RoleAccessData>('role-access')))),
  );
  protected readonly role = computed(() => {
    const state = this.state();
    if (state?.state !== 'ready') return undefined;
    return state.data.roles.find((role) => role.id === this.selected()) ??
      state.data.roles.find((role) => role.name === 'Admin');
  });
  protected readonly grants = computed(() => this.draft() ?? this.role()?.permissions ?? []);
  protected readonly changed = computed(() => {
    const saved = this.role()?.permissions ?? [];
    return saved.length !== this.grants().length || this.grants().some((item) => !saved.includes(item));
  });

  protected choose(id: string): void {
    this.selected.set(id);
    this.discard();
  }

  protected discard(): void {
    this.draft.set(null);
    this.error.set('');
  }

  protected reload(): void {
    this.discard();
    this.updates.update((value) => value + 1);
  }

  protected toggle(key: Permission, checked: boolean): void {
    const grants = new Set(this.grants());
    if (checked) {
      grants.add(key);
      if (key === permission.write || key === permission.maintenancePredictions) grants.add(permission.read);
      if (key === permission.write || key === permission.billing) grants.add(permission.costs);
    } else {
      grants.delete(key);
      if (key === permission.read) {
        grants.delete(permission.write);
        grants.delete(permission.maintenancePredictions);
      }
      if (key === permission.costs) {
        grants.delete(permission.write);
        grants.delete(permission.billing);
      }
    }
    this.draft.set([...grants]);
    this.error.set('');
  }

  protected save(): void {
    const role = this.role();
    if (!role?.version || !this.changed() || this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.api.send<void>('PUT', 'role-access/' + role.id, {
      version: role.version,
      permissions: this.grants().filter((key) => key !== permission.admin),
    }).pipe(
      takeUntilDestroyed(this.destroy),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: () => {
        this.notifications.show(this.roleLabel(role.name) + ' access saved.');
        this.reload();
        if (this.session.user()?.roleId === role.id) {
          const generation = this.session.sessionGeneration();
          this.session.refresh(generation).pipe(takeUntilDestroyed(this.destroy)).subscribe({
            error: (error) => {
              if (error.status === 401) this.session.expire(generation);
            },
          });
        }
      },
      error: (error) => this.error.set(readError(error, 'Could not save role access.').message),
    });
  }
}
