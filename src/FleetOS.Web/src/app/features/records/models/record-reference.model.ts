import type { ResourceKey } from '../../../core/models/navigation.model';
import type { DataRow } from '../../../shared/models/records.model';

export interface Reference {
  resource: ResourceKey;
  labelKey: string;
  billingLookup?: string;
  includeArchived?: boolean;
  labelFromRecord?: string;
  params?: Record<string, string | number | boolean>;
  filterBy?: string;
  initialItems?: (row: DataRow) => readonly ReferenceItem[];
}

export interface ReferenceItem {
  id: string;
  label: string;
}

export interface LookupPage {
  items: readonly ReferenceItem[];
  hasNext: boolean;
}
