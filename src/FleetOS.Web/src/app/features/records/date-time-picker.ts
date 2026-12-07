import { ChangeDetectionStrategy, Component, forwardRef, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  type ControlValueAccessor,
  FormControl,
  FormGroup,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ReactiveFormsModule,
  TouchedChangeEvent,
  type ValidationErrors,
  type Validator,
} from '@angular/forms';
import { type ErrorStateMatcher, MAT_DATE_FORMATS, MAT_NATIVE_DATE_FORMATS } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTimepickerModule } from '@angular/material/timepicker';
import { filter } from 'rxjs';
import { LayoutViewport } from '../../layouts/responsive-layout';

@Component({
  selector: 'app-date-time-picker',
  imports: [MatDatepickerModule, MatFormFieldModule, MatInputModule, MatTimepickerModule, ReactiveFormsModule],
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => DateTimePicker), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => DateTimePicker), multi: true },
    {
      provide: MAT_DATE_FORMATS,
      useValue: {
        ...MAT_NATIVE_DATE_FORMATS,
        display: {
          ...MAT_NATIVE_DATE_FORMATS.display,
          timeInput: { ...MAT_NATIVE_DATE_FORMATS.display.timeInput, second: '2-digit' },
        },
      },
    },
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="field" role="group" [attr.aria-labelledby]="id() + '-label'">
      <span class="field-label" [id]="id() + '-label'">
        {{ label() }}
        @if (required()) {
          <span class="required" aria-hidden="true">*</span>
        }
      </span>
      <div class="date-time-inputs">
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Date</mat-label>
          <input matInput [id]="id()" [matDatepicker]="calendar" [formControl]="date"
            [required]="required()" [errorStateMatcher]="errorMatcher()"
            [aria-describedby]="message() ? id() + '-error' : ''" placeholder="DD/MM/YYYY" />
          <mat-datepicker-toggle matIconSuffix [for]="calendar" [disabled]="busy() || date.disabled" />
          <mat-datepicker #calendar [touchUi]="viewport.mobile()" [disabled]="busy() || date.disabled" />
        </mat-form-field>
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Time</mat-label>
          <input matInput [id]="id() + '-time'" [matTimepicker]="clock" [formControl]="time"
            [required]="required()" [errorStateMatcher]="errorMatcher()"
            [matTimepickerOpenOnClick]="false"
            [aria-describedby]="message() ? id() + '-error' : ''" placeholder="HH:MM" />
          <mat-timepicker-toggle matIconSuffix [for]="clock" [disabled]="busy() || time.disabled" />
          <mat-timepicker #clock interval="15m" />
        </mat-form-field>
      </div>
      @if (message(); as error) {
        <span class="field-error" [id]="id() + '-error'">{{ error }}</span>
      }
    </div>
  `,
  styles: `
    :host { display: block; min-inline-size: 0; }
    .date-time-inputs {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 10rem), 1fr));
      gap: var(--space-2);
    }
    mat-form-field { min-inline-size: 0; }
  `,
})
export class DateTimePicker implements ControlValueAccessor, Validator {
  protected readonly viewport = inject(LayoutViewport);
  readonly id = input.required<string>();
  readonly label = input.required<string>();
  readonly required = input(false);
  readonly busy = input(false);
  readonly message = input('');
  readonly errorMatcher = input.required<ErrorStateMatcher>();

  protected readonly date = new FormControl<Date | null>(null);
  protected readonly time = new FormControl<Date | null>(null);
  private readonly parts = new FormGroup({ date: this.date, time: this.time });
  private onChange: (value: Date | null) => void = () => {};
  private onTouched = () => {};
  private onValidatorChange = () => {};

  constructor() {
    this.parts.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.onChange(this.combined()));
    this.parts.statusChanges.pipe(takeUntilDestroyed()).subscribe(() => this.onValidatorChange());
    this.parts.events.pipe(
      filter((event) => event instanceof TouchedChangeEvent && event.touched),
      takeUntilDestroyed(),
    ).subscribe(() => this.onTouched());
  }

  writeValue(value: Date | null): void {
    this.parts.setValue({ date: value, time: value }, { emitEvent: false });
  }

  registerOnChange(fn: (value: Date | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    if (disabled) this.parts.disable({ emitEvent: false });
    else this.parts.enable({ emitEvent: false });
  }

  registerOnValidatorChange(fn: () => void): void {
    this.onValidatorChange = fn;
  }

  validate(): ValidationErrors | null {
    const { date, time } = this.parts.getRawValue();
    if (this.date.hasError('matDatepickerParse')) return { matDatepickerParse: true };
    if (this.time.hasError('matTimepickerParse') || (time && Number.isNaN(time.getTime()))) {
      return { matTimepickerParse: true };
    }
    if (date && !time) return { incompleteDateTime: 'time' };
    if (time && !date) return { incompleteDateTime: 'date' };
    return null;
  }

  private combined(): Date | null {
    const { date, time } = this.parts.getRawValue();
    if (!date || !time || Number.isNaN(time.getTime())) return null;
    const value = new Date(date);
    value.setHours(time.getHours(), time.getMinutes(), time.getSeconds(), time.getMilliseconds());
    return value;
  }
}
