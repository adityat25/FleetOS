import { Permission } from '../../core/access';
import { ResourceKey } from '../../core/navigation';
import { Column, DataRow, FieldValue, Option } from '../../shared/records';
import { readableLabel } from '../../shared/ui';

export interface Reference {
  resource: ResourceKey;
  labelKey: string;
  billingLookup?: string;
  labelFromRecord?: string;
  params?: Record<string, string | number | boolean>;
  initialItems?: (row: DataRow) => readonly ReferenceItem[];
}

export interface ReferenceItem {
  id: string;
  label: string;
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

export interface RecordConfig {
  columns: readonly Column[];
  create: readonly Field[];
  edit?: readonly Field[];
  extras?: readonly Column[];
  write?: Permission;
  canEdit?: (record: DataRow) => boolean;
  canDelete?: (record: DataRow) => boolean;
  actions?: readonly RecordAction[];
  collections?: readonly { key: string; title: string; columns: readonly Column[] }[];
}

export function field(key: string, kind: Field['kind'], config: Partial<Field> = {}): Field {
  return { key, kind, label: readableLabel(key), required: true, ...config };
}

export function text(key: string, max?: number, label?: string): Field {
  return field(key, 'text', { max, ...(label && { label }) });
}

export function optional(key: string, max?: number, label?: string): Field {
  return { ...text(key, max, label), required: false };
}

export function memo(key = 'remarks', max?: number): Field {
  return field(key, 'memo', { required: false, wide: true, max });
}

export function number(key: string, label?: string, config: Partial<Field> = {}): Field {
  return field(key, 'number', { min: 0, step: 0.01, ...(label && { label }), ...config });
}

export function money(key: string, label?: string, config: Partial<Field> = {}): Field {
  return number(key, label, { format: 'money', ...config });
}

export function select(key: string, options: readonly Option[], label?: string): Field {
  return field(key, 'select', { options, ...(label && { label }) });
}

export function reference(key: string, label: string, config: Reference, required = true): Field {
  return field(key, 'reference', { label, reference: config, required });
}

export function date(key: string, label?: string, required = true): Field {
  return field(key, 'date', { ...(label && { label }), required });
}

export function datetime(key: string, label?: string, required = true): Field {
  return field(key, 'datetime', { ...(label && { label }), required });
}

export function flag(key: string, label: string): Field {
  return field(key, 'boolean', { label, required: false, default: true });
}
