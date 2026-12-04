import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
  TemplateRef,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorIntl, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import type { Page } from '../core/models/api.model';
import { LayoutViewport } from '../layouts/responsive-layout';
import type { Column, DataRow } from './models/records.model';
import type { TableActionContext, TableFilter } from './models/table.model';
import { compareRows, valueLabel } from './records';
import { Badge, State } from './ui';

@Component({
  selector: 'app-table',
  imports: [
    Badge,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatSelectModule,
    MatSortModule,
    MatTableModule,
    NgTemplateOutlet,
    RouterLink,
    State,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './table.html',
  styleUrl: './table.scss',
})
export class Table {
  protected readonly viewport = inject(LayoutViewport);
  readonly label = input.required<string>();
  readonly rows = input.required<readonly DataRow[]>();
  readonly columns = input.required<readonly Column[]>();
  readonly detailsBase = input('');
  readonly compactDetails = input(false);
  readonly actions = input<TemplateRef<TableActionContext> | null>(null);
  readonly search = input('');
  readonly filter = input<TableFilter | null>(null);
  readonly sortable = input(true);
  readonly emptyMessage = input('Records will appear here when available.');
  protected readonly ordering = signal<Sort>({ active: '', direction: '' });
  protected readonly statusColumn = computed(() =>
    this.columns().slice(1).find((column) => column.type === 'badge'),
  );
  protected readonly displayed = computed(() => {
    const columns = this.columns();
    if (!this.viewport.tablet() || !this.compactDetails()) return columns;
    const status = this.statusColumn();
    const active = this.ordering().active;
    return columns.filter((column, index) => index < 3 || column === status || column.key === active);
  });
  protected readonly displayedKeys = computed(() => {
    const columns = this.displayed().map((column) => column.key);
    if (this.actions()) columns.push('__actions');
    return columns;
  });
  protected readonly secondary = computed(() => {
    const columns = this.columns().slice(1).filter((column) => column !== this.statusColumn());
    if (!this.compactDetails()) return columns;
    const active = this.ordering().active;
    return columns.filter((column, index) => index < 3 || column.key === active);
  });
  protected readonly visible = computed(() => {
    const term = this.search().trim().toLocaleLowerCase();
    const filter = this.filter();
    const columns = this.columns();
    const rows = this.rows().filter(
      (row) =>
        (!filter || String(row[filter.key]) === filter.value) &&
        (!term ||
          columns.some((column) =>
            valueLabel(row[column.key], column).toLocaleLowerCase().includes(term),
          )),
    );
    const order = this.ordering();
    const column = columns.find((item) => item.key === order.active);
    if (column)
      rows.sort((a, b) => (order.direction === 'desc' ? -1 : 1) * compareRows(a, b, column));
    return rows;
  });
  protected readonly format = valueLabel;
  protected readonly rowId = (_index: number, row: DataRow) => row.id;

  protected orderBy(active: string): void {
    this.ordering.set({ active, direction: 'asc' });
  }

  protected reverseOrder(): void {
    this.ordering.update((order) => ({
      ...order,
      direction: order.direction === 'asc' ? 'desc' : 'asc',
    }));
  }
}

function paginationLabels(): MatPaginatorIntl {
  const labels = new MatPaginatorIntl();
  labels.itemsPerPageLabel = 'Rows';
  labels.getRangeLabel = (page, size, count) => {
    if (!count || !size) return '0 records';
    const start = page * size;
    return Math.min(start + 1, count) + '\u2013' + Math.min(start + size, count) + ' of ' + count;
  };
  return labels;
}

@Component({
  selector: 'app-pagination',
  imports: [MatPaginatorModule],
  providers: [{ provide: MatPaginatorIntl, useFactory: paginationLabels }],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-paginator
      aria-label="Record pages"
      [length]="page().totalRecords"
      [pageIndex]="page().pageNumber - 1"
      [pageSize]="page().pageSize"
      [pageSizeOptions]="[10, 20, 50, 100]"
      (page)="changePage($event)"
    />
  `,
  styles: `
    :host {
      display: block;
      border-block-start: 1px solid var(--color-border);
    }
  `,
})
export class Pagination {
  readonly page = input.required<Page<unknown>>();
  readonly pageChange = output<number>();
  readonly sizeChange = output<number>();
  protected changePage(event: PageEvent): void {
    if (event.pageSize !== this.page().pageSize) this.sizeChange.emit(event.pageSize);
    else this.pageChange.emit(event.pageIndex + 1);
  }
}
