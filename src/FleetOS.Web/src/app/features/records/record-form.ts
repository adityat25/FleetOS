import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  OnInit,
  output,
} from '@angular/core';
import {
  FormControl,
  FormRecord,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { ApiError } from '../../core/api';
import { apiDate, DataRow, FieldValue, valueLabel } from '../../shared/records';
import { Field } from './catalog-types';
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
  readonly fields = input.required<readonly Field[]>();
  readonly record = input<DataRow | null>(null);
  readonly error = input<ApiError | null>(null);
  readonly busy = input(false);
  readonly submitLabel = input('Save');
  readonly formId = input('record');
  readonly saved = output<RecordPayload>();
  readonly cancelled = output<void>();
  readonly form = new FormRecord<FormControl<FieldValue>>({});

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
      this.form.addControl(
        field.key,
        new FormControl(this.initialValue(field, record?.[field.key]), validators),
      );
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

  protected choose(field: Field, value: string | null): void {
    const control = this.form.controls[field.key];
    control.setValue(value);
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
