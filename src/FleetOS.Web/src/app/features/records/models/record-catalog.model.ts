import type { Permission } from '../../../core/models/access.model';
import type { ResourceKey, ResourceLink } from '../../../core/models/navigation.model';
import type { Column, DataRow, FieldValue, Option } from '../../../shared/models/records.model';
import type { Reference } from './record-reference.model';

export interface RecordResource extends ResourceLink {
  key: ResourceKey;
  group: string;
}

type FieldCondition = (
  values: Readonly<Record<string, FieldValue>>,
  row: DataRow | null,
) => boolean;

export interface Field {
  key: string;
  label: string;
  kind:
    | 'text'
    | 'email'
    | 'date'
    | 'datetime'
    | 'number'
    | 'memo'
    | 'select'
    | 'boolean'
    | 'reference'
    | 'references';
  required?: boolean;
  requiredWhen?: FieldCondition;
  when?: FieldCondition;
  default?: FieldValue;
  options?: readonly Option[];
  reference?: Reference;
  max?: number;
  min?: number;
  step?: number;
  format?: 'money' | 'percentage';
  wide?: boolean;
}

export interface RecordAction {
  label: string;
  path: string;
  fields: readonly Field[] | ((record: DataRow) => readonly Field[]);
  applies?: (record: DataRow) => boolean;
}

interface RecordCollection {
  key: string;
  title: string;
  columns: readonly Column[];
}

export interface RecordConfig {
  columns: readonly Column[];
  create: readonly Field[];
  edit?: readonly Field[];
  extras?: readonly Column[];
  write?: Permission;
  archivable?: boolean;
  canEdit?: (record: DataRow) => boolean;
  canDelete?: (record: DataRow) => boolean;
  actions?: readonly RecordAction[];
  collections?: readonly RecordCollection[];
}
