import type { DataRow } from './records.model';

export interface TableActionContext {
  $implicit: DataRow;
}

export interface TableBulkContext {
  $implicit: readonly DataRow[];
}

export type TableOperation = 'activate' | 'deactivate' | 'archive' | 'restore' | 'delete';

export interface TableFilter {
  key: string;
  value: string;
}
