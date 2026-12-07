import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  Injectable,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormRecord,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { distinctUntilChanged } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import {
  DateAdapter,
  ErrorStateMatcher,
  MAT_DATE_LOCALE,
  NativeDateAdapter,
  provideNativeDateAdapter,
} from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import type { ApiError } from '../../core/models/api.model';
import { LayoutViewport } from '../../layouts/responsive-layout';
import type { DataRow, FieldValue } from '../../shared/models/records.model';
import { apiDate, valueLabel } from '../../shared/records';
import { DateTimePicker } from './date-time-picker';
import type { Field } from './models/record-catalog.model';
import type { ControlValue, RecordPayload } from './models/record-form.model';
import type { ReferenceItem } from './models/record-reference.model';
import { ReferencePicker } from './reference-picker';

function fieldValue(value: ControlValue, kind?: Field['kind']): FieldValue {
  if (!(value instanceof Date)) return value;
  if (Number.isNaN(value.getTime())) return null;
  if (kind === 'datetime') return value.toISOString();
  const year = String(value.getFullYear()).padStart(4, '0');
  const month = String(value.getMonth() + 1).padStart(2, '0');
  const day = String(value.getDate()).padStart(2, '0');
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
    return fieldValue(date) === canonical ? date : this.invalid();
  }
}

const nonBlank: ValidatorFn = (control) =>
  typeof control.value === 'string' && !control.value.trim() ? { required: true } : null;
const whole: ValidatorFn = (control) =>
  typeof control.value === 'number' && !Number.isSafeInteger(control.value)
    ? { integer: true }
    : null;

@Component({
  selector: 'app-record-form',
  imports: [
    DateTimePicker,
    MatButtonModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    ReactiveFormsModule,
    ReferencePicker,
  ],
  providers: [
    provideNativeDateAdapter(),
    { provide: MAT_DATE_LOCALE, useValue: 'en-IN' },
    { provide: DateAdapter, useClass: RecordDateAdapter },
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-form.html',
  styles: `
    mat-form-field { inline-size: 100%; }
    .record-form-actions {
      padding-block-start: var(--space-4);
      border-block-start: 1px solid var(--color-border);
    }
  `,
})
export class RecordForm implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroy = inject(DestroyRef);
  protected readonly viewport = inject(LayoutViewport);
  readonly fields = input.required<readonly Field[]>();
  readonly record = input<DataRow | null>(null);
  readonly error = input<ApiError | null>(null);
  readonly busy = input(false);
  readonly submitLabel = input('Save');
  readonly formId = input('record');
  readonly saved = output<RecordPayload>();
  readonly cancelled = output<void>();
  readonly form = new FormRecord<FormControl<ControlValue>>({});
  private readonly fieldValues = signal<RecordPayload>({});
  protected readonly selections = signal<Readonly<Record<string, readonly ReferenceItem[]>>>({});
  protected readonly errorMatchers: Record<string, ErrorStateMatcher> = {};

  ngOnInit(): void {
    const record = this.record();
    for (const field of this.fields()) {
      this.errorMatchers[field.key] = { isErrorState: () => !!this.fieldMessage(field) };
      const validators: ValidatorFn[] = [];
      if (field.required) validators.push(Validators.required, nonBlank);
      if (field.kind === 'email') validators.push(Validators.email);
      if (field.kind === 'number') {
        if (field.min !== undefined) validators.push(Validators.min(field.min));
        if (field.step === 1) validators.push(whole);
      } else if (field.max !== undefined) {
        validators.push(Validators.maxLength(field.max));
      }
      const items = record ? (field.reference?.initialItems?.(record) ?? []) : [];
      if (field.kind === 'references')
        this.selections.update((map) => ({ ...map, [field.key]: items }));
      this.form.addControl(
        field.key,
        new FormControl(
          field.kind === 'references'
            ? items.map((item) => item.id)
            : this.initialValue(field, record?.[field.key]),
          validators,
        ),
      );
    }
    for (const field of this.fields()) {
      const filterBy = field.reference?.filterBy;
      const source = filterBy ? this.form.controls[filterBy] : undefined;
      if (!source) continue;
      source.valueChanges
        .pipe(distinctUntilChanged(), takeUntilDestroyed(this.destroy))
        .subscribe(() => this.form.controls[field.key].setValue(null));
    }
    this.syncFields();
    this.form.valueChanges
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => this.syncFields());
  }

  protected required(field: Field): boolean {
    return !!field.required || !!field.requiredWhen?.(this.conditionValues(), this.record());
  }

  private conditionValues(): RecordPayload {
    return Object.fromEntries(
      this.fields().map(({ key, kind }) => [key, fieldValue(this.form.controls[key].value, kind)]),
    );
  }

  private syncFields(): void {
    const values = this.conditionValues();
    this.fieldValues.set(values);
    for (const field of this.fields()) {
      const control = this.form.controls[field.key];
      const visible = field.when?.(values, this.record()) ?? true;
      if (visible !== control.enabled) {
        if (visible) control.enable({ emitEvent: false });
        else control.disable({ emitEvent: false });
      }
      if (!field.requiredWhen) continue;
      if (field.required || field.requiredWhen(values, this.record()))
        control.addValidators([Validators.required, nonBlank]);
      else control.removeValidators([Validators.required, nonBlank]);
      control.updateValueAndValidity({ emitEvent: false });
    }
  }

  private initialValue(field: Field, value: unknown): ControlValue {
    value ??= field.default ?? null;
    if (field.kind === 'date' || field.kind === 'datetime') {
      if (typeof value !== 'string') return null;
      const date = apiDate(field.kind === 'date' ? value.slice(0, 10) : value);
      return Number.isNaN(date.getTime()) ? null : date;
    }
    return typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean'
      ? value
      : null;
  }

  protected submit(): void {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      const invalid = this.fields().find((field) => this.form.controls[field.key].invalid);
      if (!invalid) return;
      const control = this.form.controls[invalid.key];
      const suffix = control.hasError('matTimepickerParse') || control.getError('incompleteDateTime') === 'time'
        ? '-time'
        : '';
      const field = this.host.nativeElement.ownerDocument.getElementById(this.formId() + '-' + invalid.key + suffix);
      (field?.querySelector('input') ?? field)?.focus();
      return;
    }
    const payload: RecordPayload = {};
    for (const field of this.fields()) {
      const control = this.form.controls[field.key];
      if (control.disabled) continue;
      const value = fieldValue(control.value, field.kind);
      payload[field.key] = typeof value === 'string' ? value.trim() || null : value;
    }
    this.saved.emit(payload);
  }

  protected choose(field: Field, item: ReferenceItem | null): void {
    if (field.kind === 'references') {
      const items = this.selections()[field.key] ?? [];
      if (item && !items.some((existing) => existing.id === item.id))
        this.setReferences(field, [...items, item]);
      return;
    }
    const control = this.form.controls[field.key];
    control.setValue(item?.id ?? null);
    control.markAsDirty();
    control.markAsTouched();
  }

  protected remove(field: Field, id: string): void {
    this.setReferences(
      field,
      (this.selections()[field.key] ?? []).filter((item) => item.id !== id),
    );
  }

  protected selectedIds(field: Field): readonly string[] {
    return (this.selections()[field.key] ?? []).map((item) => item.id);
  }

  private setReferences(field: Field, items: readonly ReferenceItem[]): void {
    this.selections.update((map) => ({ ...map, [field.key]: items }));
    const control = this.form.controls[field.key];
    control.setValue(items.map((item) => item.id));
    control.markAsDirty();
    control.markAsTouched();
  }

  protected selectedLabel(field: Field): string {
    const reference = field.reference;
    if (!reference || this.record()?.[field.key] !== this.referenceValue(field.key)) return '';
    const label = this.record()?.[reference.labelFromRecord ?? reference.labelKey];
    return label == null ? '' : valueLabel(label);
  }

  protected fieldMessage(field: Field): string {
    const control = this.form.controls[field.key];
    const server = this.error()?.fields[field.key.toLowerCase()]?.join(' ');
    if (server) return server;
    if (!control.touched) return '';
    if (control.hasError('matDatepickerParse')) return 'Enter a valid date.';
    if (control.hasError('matTimepickerParse')) return 'Enter a valid time.';
    const missing = control.getError('incompleteDateTime');
    if (missing) return `Enter a ${missing}.`;
    if (control.hasError('required')) return field.label + ' is required.';
    if (control.hasError('email')) return 'Enter a valid email address.';
    if (control.hasError('min')) return 'Enter a value of ' + field.min + ' or more.';
    if (control.hasError('maxlength')) return 'Enter ' + field.max + ' characters or fewer.';
    if (control.hasError('integer')) return 'Enter a whole number.';
    return '';
  }

  protected referenceValue(key: string): string | null {
    const value = this.form.controls[key].value;
    return typeof value === 'string' ? value : null;
  }

  protected referenceFilterValue(key: string): string | null {
    const value = this.form.controls[key] ? this.fieldValues()[key] : this.record()?.[key];
    return typeof value === 'string' ? value : null;
  }
}
