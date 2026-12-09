import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { catchError, concatMap, defer, finalize, from, map, type Observable, of, toArray } from 'rxjs';
import { readError } from '../core/api';
import type { DataRow } from './models/records.model';
import type { TableOperation } from './models/table.model';
import { Modal, Notifications } from './ui';

const labels: Record<TableOperation, string> = {
  activate: 'Activate',
  deactivate: 'Deactivate',
  archive: 'Archive',
  restore: 'Restore',
  delete: 'Delete',
};

const completed: Record<TableOperation, string> = {
  activate: 'activated',
  deactivate: 'deactivated',
  archive: 'archived',
  restore: 'restored',
  delete: 'deleted',
};

interface Command {
  readonly operation: TableOperation;
  readonly rows: readonly DataRow[];
  readonly run: (row: DataRow) => Observable<unknown>;
}

@Component({
  selector: 'app-table-operations',
  imports: [MatButtonModule, Modal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (command(); as current) {
      <app-modal [title]="labels[current.operation] + ' ' + subject(current)" [compact]="true" [busy]="busy()" (dismissed)="close()">
        <div class="stack">
          <p>{{ labels[current.operation] }} {{ subject(current) }}?</p>
          @if (current.operation === 'archive') {
            <p>Archived records are unavailable for new trips. Their history stays visible.</p>
          }
          <div class="form-actions">
            <button mat-stroked-button type="button" [disabled]="busy()" (click)="close()">Cancel</button>
            <button mat-flat-button type="button" [class.material-danger]="current.operation === 'delete'"
              [disabled]="busy()" (click)="confirm()">
              {{ busy() ? 'Working…' : labels[current.operation] }}
            </button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class TableOperations {
  private readonly notifications = inject(Notifications);
  private readonly destroy = takeUntilDestroyed<readonly (string | null)[]>();
  readonly name = input.required<string>();
  readonly finished = output<void>();
  readonly busy = signal(false);
  protected readonly command = signal<Command | null>(null);
  protected readonly labels = labels;

  open(operation: TableOperation, rows: readonly DataRow[], run: Command['run']): void {
    if (this.command()) return;
    if (rows.length) {
      this.command.set({ operation, rows, run });
    } else if (operation !== 'delete') {
      const active = operation === 'activate' || operation === 'restore';
      const state = active ? 'active' : operation === 'archive' ? 'archived' : 'inactive';
      this.notifications.show(`The selection is already ${state}.`);
    }
  }

  protected close(): void {
    if (!this.busy()) this.command.set(null);
  }

  protected subject({ rows }: Command): string {
    return rows.length === 1 ? `this ${this.name()}` : `${rows.length} records`;
  }

  protected confirm(): void {
    const command = this.command();
    if (!command || this.busy()) return;
    this.busy.set(true);
    from(command.rows).pipe(
      concatMap((row) => defer(() => command.run(row)).pipe(
        map(() => null),
        catchError((error: unknown) => of(readError(error, 'Could not update the record.').message)),
      )),
      toArray(),
      this.destroy,
      finalize(() => this.busy.set(false)),
    ).subscribe((results) => {
      this.command.set(null);
      this.finished.emit();
      const failures = results.filter((message) => message !== null);
      const changed = results.length - failures.length;
      const count = `${changed} ${changed === 1 ? 'record' : 'records'} ${completed[command.operation]}.`;
      this.notifications.show(
        failures.length ? `${count} ${failures.length} failed. ${failures[0]}` : count,
        failures.length > 0,
      );
    });
  }
}

@Component({
  selector: 'app-table-bulk-actions',
  imports: [MatButtonModule, MatIconModule, MatMenuModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button mat-stroked-button type="button" [matMenuTriggerFor]="menu"
      [disabled]="disabled() || !(activation() || delete())">
      Bulk actions
      <mat-icon iconPositionEnd aria-hidden="true">expand_more</mat-icon>
    </button>
    <mat-menu #menu="matMenu">
      @if (activation()) {
        <button mat-menu-item type="button" (click)="chosen.emit(archive() ? 'restore' : 'activate')">
          <mat-icon aria-hidden="true">{{ archive() ? 'unarchive' : 'check_circle' }}</mat-icon>
          {{ archive() ? 'Restore' : 'Activate' }}
        </button>
        <button mat-menu-item type="button" (click)="chosen.emit(archive() ? 'archive' : 'deactivate')">
          <mat-icon aria-hidden="true">{{ archive() ? 'archive' : 'block' }}</mat-icon>
          {{ archive() ? 'Archive' : 'Deactivate' }}
        </button>
      }
      <button mat-menu-item type="button" [disabled]="!delete()" (click)="chosen.emit('delete')">
        <mat-icon aria-hidden="true">delete</mat-icon>Delete
      </button>
    </mat-menu>
  `,
})
export class TableBulkActions {
  readonly disabled = input(false);
  readonly activation = input(false);
  readonly archive = input(false);
  readonly delete = input(false);
  readonly chosen = output<TableOperation>();
}
