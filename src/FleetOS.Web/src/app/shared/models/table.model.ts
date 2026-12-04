import type { DataRow } from './records.model';

export interface TableActionContext {
  $implicit: DataRow;
}

export interface TableFilter {
  key: string;
  value: string;
}
