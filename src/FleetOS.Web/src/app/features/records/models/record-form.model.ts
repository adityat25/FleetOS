import type { FieldValue } from '../../../shared/models/records.model';

export type RecordPayload = Record<string, FieldValue>;
export type ControlValue = FieldValue | Date;

export interface RecordSaveResponse {
  data?: string | { id?: string };
}
