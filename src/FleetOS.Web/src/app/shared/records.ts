import { readableLabel } from './ui';

export type FieldValue = string | number | boolean | readonly string[] | null;
export interface DataRow {
  readonly id: string;
  readonly [key: string]: unknown;
}
export interface Option {
  readonly value: string | number;
  readonly label: string;
}
export type ColumnType = 'number' | 'date' | 'datetime' | 'money' | 'percentage' | 'badge' | 'text';
export interface Column {
  readonly key: string;
  readonly label: string;
  readonly type?: ColumnType;
  readonly options?: readonly Option[];
  readonly sortKey?: string;
}

export function column(
  key: string,
  label = readableLabel(key),
  type?: ColumnType,
  options?: readonly Option[],
): Column {
  return { key, label, type, options };
}

export function options(...names: string[]): readonly Option[] {
  return names.map((label, index) => ({ value: index + 1, label }));
}

const number = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 });
const money = new Intl.NumberFormat('en-IN', {
  style: 'currency',
  currency: 'INR',
  maximumFractionDigits: 2,
});
const date = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' });
const datetime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' });
const dateOnly = /^\d{4}-\d{2}-\d{2}$/;
const unspecifiedTime = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?$/;

export function apiDate(value: string): Date {
  if (dateOnly.test(value)) return new Date(value + 'T00:00:00');
  // SQL Server returns UTC timestamps without an offset when read from datetime2 columns.
  return new Date(unspecifiedTime.test(value) ? value + 'Z' : value);
}

export function valueLabel(value: unknown, column?: Column): string {
  if (value === undefined || value === null || value === '') return '—';
  const option = column?.options?.find((option) => option.value === value);
  if (option) return option.label;
  if (typeof value === 'boolean') return value ? 'Yes' : 'No';
  if (typeof value === 'number') {
    if (column?.type === 'money') return money.format(value);
    if (column?.type === 'percentage') return number.format(value) + '%';
    return number.format(value);
  }
  if (typeof value !== 'string') return '—';
  if (column?.type === 'date' || column?.type === 'datetime') {
    const parsed = apiDate(value);
    if (!Number.isNaN(parsed.getTime()))
      return (column.type === 'date' ? date : datetime).format(parsed);
  }
  return column?.type === 'badge' ? readableLabel(value) : value;
}

export function compareRows(left: DataRow, right: DataRow, column: Column): number {
  const a = left[column.sortKey ?? column.key];
  const b = right[column.sortKey ?? column.key];
  if (typeof a === 'number' && typeof b === 'number' && !column.options) return a - b;
  if (
    (column.type === 'date' || column.type === 'datetime') &&
    typeof a === 'string' &&
    typeof b === 'string'
  ) {
    return a.localeCompare(b);
  }
  return valueLabel(a, column).localeCompare(valueLabel(b, column), undefined, {
    numeric: true,
    sensitivity: 'base',
  });
}

export function guid(value: string | null): string | null {
  return value && /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(value) ? value : null;
}

export function recordPath(resource: string, id?: string): string {
  return id ? resource + '/' + encodeURIComponent(id) : resource;
}
