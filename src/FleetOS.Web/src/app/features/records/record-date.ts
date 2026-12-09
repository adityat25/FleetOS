import { Injectable } from '@angular/core';
import {
  DateAdapter,
  MAT_DATE_LOCALE,
  NativeDateAdapter,
  provideNativeDateAdapter,
} from '@angular/material/core';
import { apiDate } from '../../shared/records';

export function dateOnlyValue(date: Date | null): string | null {
  if (!date || Number.isNaN(date.getTime())) return null;

  const year = String(date.getFullYear()).padStart(4, '0');
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

@Injectable()
class RecordDateAdapter extends NativeDateAdapter {
  override parse(value: unknown): Date | null {
    if (typeof value !== 'string') return super.parse(value);
    const input = value.trim();
    if (!input) return null;
    const local = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(input);
    const canonical = local
      ? `${local[3]}-${local[2].padStart(2, '0')}-${local[1].padStart(2, '0')}`
      : input;
    const date = apiDate(canonical);
    return dateOnlyValue(date) === canonical ? date : this.invalid();
  }
}

export const recordDateProviders = [
  provideNativeDateAdapter(),
  { provide: MAT_DATE_LOCALE, useValue: 'en-IN' },
  { provide: DateAdapter, useClass: RecordDateAdapter },
];
