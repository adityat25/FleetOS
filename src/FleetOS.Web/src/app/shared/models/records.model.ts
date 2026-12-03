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
