import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
  signal,
  TemplateRef,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';
import { Page } from '../core/api';
import { Column, compareRows, DataRow, valueLabel } from './records';
import { Badge, State } from './ui';

@Component({
  selector: 'app-table',
  imports: [Badge, LucideDynamicIcon, NgTemplateOutlet, RouterLink, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './table.html',
})
export class Table {
  readonly label = input.required<string>();
  readonly rows = input.required<readonly DataRow[]>();
  readonly columns = input.required<readonly Column[]>();
  readonly detailsBase = input('');
  readonly actions = input<TemplateRef<{ $implicit: DataRow }> | null>(null);
  readonly search = input('');
  readonly filter = input<{ key: string; value: string } | null>(null);
  readonly sortable = input(true);
  readonly emptyMessage = input('Records will appear here when available.');
  protected readonly ordering = signal<{
    key: string;
    direction: 'ascending' | 'descending';
  } | null>(null);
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
    const column = columns.find((item) => item.key === order?.key);
    if (column)
      rows.sort((a, b) => (order?.direction === 'descending' ? -1 : 1) * compareRows(a, b, column));
    return rows;
  });
  protected readonly format = valueLabel;

  protected sort(key: string): void {
    const old = this.ordering();
    this.ordering.set(
      old?.key === key && old.direction === 'ascending'
        ? { key, direction: 'descending' }
        : { key, direction: 'ascending' },
    );
  }
}

@Component({
  selector: 'app-pagination',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="pagination">
      <span role="status">{{ range() }}</span>
      <div class="cluster">
        <label for="page-size">Rows</label>
        <select
          #pageSize
          class="control"
          id="page-size"
          [value]="page().pageSize"
          (change)="sizeChange.emit(+pageSize.value)"
        >
          @for (size of sizes; track size) {
            <option [value]="size">{{ size }}</option>
          }
        </select>
        <button
          class="button button-secondary button-icon"
          type="button"
          aria-label="Previous page"
          [disabled]="page().pageNumber <= 1"
          (click)="pageChange.emit(page().pageNumber - 1)"
        >
          <svg class="ui-icon" lucideIcon="chevron-left" [size]="17" aria-hidden="true" />
        </button>
        <button
          class="button button-secondary button-icon"
          type="button"
          aria-label="Next page"
          [disabled]="page().pageNumber >= page().totalPages"
          (click)="pageChange.emit(page().pageNumber + 1)"
        >
          <svg class="ui-icon" lucideIcon="chevron-right" [size]="17" aria-hidden="true" />
        </button>
      </div>
    </div>
  `,
})
export class Pagination {
  readonly page = input.required<Page<unknown>>();
  readonly pageChange = output<number>();
  readonly sizeChange = output<number>();
  protected readonly sizes = [10, 20, 50, 100];
  protected readonly range = computed(() => {
    const { pageNumber, pageSize, totalRecords } = this.page();
    if (!totalRecords) return '0 records';
    return (
      (pageNumber - 1) * pageSize +
      1 +
      '–' +
      Math.min(pageNumber * pageSize, totalRecords) +
      ' of ' +
      totalRecords
    );
  });
}
