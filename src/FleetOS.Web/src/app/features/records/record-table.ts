import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { RouterLink } from '@angular/router';
import { Authorization, permission } from '../../core/access';
import { Api } from '../../core/api';
import type { Column, DataRow } from '../../shared/models/records.model';
import type { TableFilter, TableOperation } from '../../shared/models/table.model';
import { column, recordPath, valueLabel } from '../../shared/records';
import { Table } from '../../shared/table';
import { TableBulkActions, TableOperations } from '../../shared/table-operations';
import type { RecordConfig } from './models/record-catalog.model';

const archiveColumn = column('recordAvailability', 'Availability', 'badge');

@Component({
  selector: 'app-record-table',
  imports: [MatButtonModule, MatIconModule, MatMenuModule, RouterLink, Table, TableBulkActions, TableOperations],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-table
      [label]="label()" [rows]="tableRows()" [columns]="tableColumns()" [detailsBase]="base()"
      [compactDetails]="true" [search]="search()" [filter]="filter()"
      [actions]="canWrite() ? rowActions : null" [bulkActions]="canWrite() ? bulkActions : null"
      [selectable]="canSelect" [selectionDisabled]="loading() || operations.busy()"
    />

    <ng-template #rowActions let-row>
      @let activity = operationFor(row);
      @if (canEdit(row) || canDelete(row) || activity) {
        <button mat-icon-button type="button" [matMenuTriggerFor]="menu"
          [attr.aria-label]="actionLabel(row)" [disabled]="loading() || operations.busy()">
          <mat-icon aria-hidden="true">more_horiz</mat-icon>
        </button>
        <mat-menu #menu="matMenu">
          @if (canEdit(row)) {
            <a mat-menu-item [routerLink]="[base(), row.id, 'edit']">
              <mat-icon aria-hidden="true">edit</mat-icon>Edit
            </a>
          }
          @if (activity) {
            <button mat-menu-item type="button" (click)="run(operations, activity, [row])">
              <mat-icon aria-hidden="true">{{ activity === 'restore' ? 'unarchive' : 'archive' }}</mat-icon>
              {{ activity === 'restore' ? 'Restore' : 'Archive' }}
            </button>
          }
          @if (canDelete(row)) {
            <button mat-menu-item type="button" (click)="run(operations, 'delete', [row])">
              <mat-icon aria-hidden="true">delete</mat-icon>Delete
            </button>
          }
        </mat-menu>
      }
    </ng-template>

    <ng-template #bulkActions let-rows>
      <app-table-bulk-actions
        [activation]="canSetActivity(rows)" [archive]="true" [delete]="canDeleteSelected(rows)"
        [disabled]="loading() || operations.busy()"
        (chosen)="run(operations, $event, rows)"
      />
    </ng-template>

    <app-table-operations #operations [name]="name()" (finished)="changed.emit()" />
  `,
})
export class RecordTable {
  private readonly auth = inject(Authorization);
  private readonly api = inject(Api);
  readonly config = input.required<RecordConfig>();
  readonly name = input.required<string>();
  readonly label = input.required<string>();
  readonly endpoint = input.required<string>();
  readonly base = input.required<string>();
  readonly rows = input.required<readonly DataRow[]>();
  readonly columns = input.required<readonly Column[]>();
  readonly search = input('');
  readonly filter = input<TableFilter | null>(null);
  readonly loading = input(false);
  readonly changed = output<void>();

  protected readonly canWrite = computed(() => this.auth.has(this.config().write ?? permission.write));
  protected readonly tableRows = computed(() => this.config().archivable
    ? this.rows().map((row) => ({
      ...row,
      recordAvailability: row['isActive'] === false ? 'Archived' : 'Active',
    }))
    : this.rows());
  protected readonly tableColumns = computed(() => this.config().archivable
    ? [...this.columns(), archiveColumn]
    : this.columns());

  protected canEdit(row: DataRow): boolean {
    const config = this.config();
    return !!config.edit && (config.canEdit?.(row) ?? true);
  }

  protected canDelete(row: DataRow): boolean {
    return this.config().canDelete?.(row) ?? true;
  }

  protected operationFor(row: DataRow): 'archive' | 'restore' | null {
    const active = row['isActive'];
    if (!this.config().archivable || typeof active !== 'boolean') return null;
    return active ? 'archive' : 'restore';
  }

  protected readonly canSelect = (row: DataRow): boolean => this.canDelete(row) || !!this.operationFor(row);

  protected canSetActivity(rows: readonly DataRow[]): boolean {
    return rows.some((row) => this.operationFor(row) !== null);
  }

  protected canDeleteSelected(rows: readonly DataRow[]): boolean {
    return rows.some((row) => this.canDelete(row));
  }

  protected actionLabel(row: DataRow): string {
    const column = this.columns()[0];
    return 'Actions for ' + (column ? valueLabel(row[column.key], column) : this.name());
  }

  protected run(operations: TableOperations, operation: TableOperation, rows: readonly DataRow[]): void {
    if (!this.canWrite() || this.loading()) return;
    if (operation !== 'delete' && !this.canSetActivity(rows)) return;
    const eligible = rows.filter((row) => this.eligible(row, operation));
    const endpoint = this.endpoint();
    operations.open(operation, eligible, (row) => operation === 'delete'
      ? this.api.send('DELETE', recordPath(endpoint, row.id))
      : this.api.send('PUT', recordPath('record-activation/' + endpoint, row.id), {
        active: operation === 'restore',
      }));
  }

  private eligible(row: DataRow, operation: TableOperation): boolean {
    return operation === 'delete' ? this.canDelete(row) : this.operationFor(row) === operation;
  }
}
