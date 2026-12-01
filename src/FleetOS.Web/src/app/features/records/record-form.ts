import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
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
import { ApiError } from '../../core/api';
import { apiDate, DataRow, FieldValue, valueLabel } from '../../shared/records';
import { Field, ReferenceItem } from './catalog-types';
import { ReferencePicker } from './reference-picker';

export type RecordPayload = Record<string, FieldValue>;
const nonBlank: ValidatorFn = (control) =>
  typeof control.value === 'string' && !control.value.trim() ? { required: true } : null;
const whole: ValidatorFn = (control) =>
  typeof control.value === 'number' && !Number.isSafeInteger(control.value)
    ? { integer: true }
    : null;

@Component({
  selector: 'app-record-form',
  imports: [ReactiveFormsModule, ReferencePicker],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-form.html',
})
export class RecordForm implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroy = inject(DestroyRef);
  readonly fields = input.required<readonly Field[]>();
  readonly record = input<DataRow | null>(null);
  readonly error = input<ApiError | null>(null);
  readonly busy = input(false);
  readonly submitLabel = input('Save');
  readonly formId = input('record');
  readonly saved = output<RecordPayload>();
  readonly cancelled = output<void>();
  readonly form = new FormRecord<FormControl<FieldValue>>({});
  protected readonly selections = signal<Readonly<Record<string, readonly ReferenceItem[]>>>({});

  ngOnInit(): void {
    const record = this.record();
    for (const field of this.fields()) {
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
    this.syncFields();
    this.form.valueChanges
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => this.syncFields());
  }

  protected required(field: Field): boolean {
    return !!field.required || !!field.requiredWhen?.(this.form.getRawValue(), this.record());
  }

  private syncFields(): void {
    const values = this.form.getRawValue();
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

  protected initialValue(field: Field, value: unknown): FieldValue {
    if (value === null || value === undefined) return field.default ?? null;
    if (typeof value !== 'string')
      return typeof value === 'number' || typeof value === 'boolean' ? value : null;
    if (field.kind === 'date') return value.slice(0, 10);
    if (field.kind === 'datetime') {
      const date = apiDate(value);
      if (Number.isNaN(date.getTime())) return null;
      return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 19);
    }
    return value;
  }

  protected submit(): void {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      const key = this.fields().find((field) => this.form.controls[field.key].invalid)?.key;
      this.host.nativeElement.ownerDocument.getElementById(this.formId() + '-' + key)?.focus();
      return;
    }
    const payload: RecordPayload = {};
    for (const field of this.fields()) {
      const control = this.form.controls[field.key];
      if (control.disabled) continue;
      const value = control.value;
      if (typeof value !== 'string') {
        payload[field.key] = value;
      } else if (field.kind === 'datetime' && value) {
        const original = this.record()?.[field.key];
        payload[field.key] =
          !control.dirty && typeof original === 'string'
            ? apiDate(original).toISOString()
            : new Date(value).toISOString();
      } else {
        payload[field.key] = value.trim() || null;
      }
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
    if (!reference) return '';
    const label = this.record()?.[reference.labelFromRecord ?? reference.labelKey];
    return label == null ? '' : valueLabel(label);
  }

  protected fieldMessage(field: Field): string {
    const control = this.form.controls[field.key];
    const server = this.error()?.fields[field.key.toLowerCase()]?.join(' ');
    if (server) return server;
    if (!control.touched) return '';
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
}
