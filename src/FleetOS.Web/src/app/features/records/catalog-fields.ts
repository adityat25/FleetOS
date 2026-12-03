import type { Option } from '../../shared/models/records.model';
import { readableLabel } from '../../shared/ui';
import type { Field } from './models/record-catalog.model';
import type { Reference } from './models/record-reference.model';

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
