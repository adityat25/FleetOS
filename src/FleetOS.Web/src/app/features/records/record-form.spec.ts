import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDatepickerInputHarness } from '@angular/material/datepicker/testing';
import { MatTimepickerHarness, MatTimepickerInputHarness, MatTimepickerToggleHarness } from '@angular/material/timepicker/testing';
import { By } from '@angular/platform-browser';
import { Authorization } from '../../core/access';
import { LayoutViewport } from '../../layouts/responsive-layout';
import { datetime } from './catalog-fields';
import { fleetRecords } from './catalog-fleet';
import { RecordForm } from './record-form';
import { ReferencePicker } from './reference-picker';

describe('Service history odometer picker', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Authorization, useValue: { has: () => true } },
        { provide: LayoutViewport, useValue: { mobile: () => false } },
      ],
    });
  });

  it('selects readings for the current vehicle and clears a previous selection', () => {
    const fixture = TestBed.createComponent(RecordForm);
    fixture.componentRef.setInput('fields', fleetRecords.service.create);
    fixture.detectChanges();
    const pickers = fixture.debugElement.queryAll(By.directive(ReferencePicker));
    const odometer = pickers[1].componentInstance as ReferencePicker;
    const trigger = pickers[1].nativeElement.querySelector('button') as HTMLButtonElement;
    expect(trigger.disabled).toBe(true);

    const { vehicleId, vehicleOdometerHistoryId } = fixture.componentInstance.form.controls;
    vehicleId.setValue('vehicle-1');
    fixture.detectChanges();
    expect(odometer.filterValue()).toBe('vehicle-1');
    expect(trigger.disabled).toBe(false);

    vehicleOdometerHistoryId.setValue('reading-1');
    vehicleId.setValue('vehicle-2');
    fixture.detectChanges();
    expect(odometer.filterValue()).toBe('vehicle-2');
    expect(vehicleOdometerHistoryId.value).toBeNull();
  });

  it('uses the recorded vehicle when editing a service', () => {
    const fixture = TestBed.createComponent(RecordForm);
    fixture.componentRef.setInput('fields', fleetRecords.service.edit);
    fixture.componentRef.setInput('record', {
      id: 'service-1',
      vehicleId: 'vehicle-1',
      vehicleOdometerHistoryId: 'reading-1',
    });
    fixture.detectChanges();
    const odometer = fixture.debugElement.query(By.directive(ReferencePicker))
      .componentInstance as ReferencePicker;
    expect(odometer.filterValue()).toBe('vehicle-1');
    expect(odometer.value()).toBe('reading-1');
  });
});

describe('Record date-time picker', () => {
  function render(required: boolean, original?: string) {
    TestBed.configureTestingModule({
      providers: [{ provide: LayoutViewport, useValue: { mobile: () => false } }],
    });
    const fixture = TestBed.createComponent(RecordForm);
    fixture.componentRef.setInput('fields', [datetime('bookingDate', 'Booking date', required)]);
    fixture.componentRef.setInput('record', original ? { id: 'trip-1', bookingDate: original } : null);
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement;
    return {
      fixture,
      saved,
      submit: () => button.click(),
      loader: TestbedHarnessEnvironment.loader(fixture),
    };
  }

  it('preserves the saved timestamp and merges calendar and clock selections', async () => {
    const original = new Date(2026, 10, 18, 18, 35, 24, 250);
    const { saved, submit, loader } = render(true, original.toISOString().slice(0, -1));
    submit();
    expect(saved).toHaveBeenLastCalledWith({ bookingDate: original.toISOString() });

    const calendarInput = await loader.getHarness(MatDatepickerInputHarness);
    await calendarInput.openCalendar();
    const calendar = await calendarInput.getCalendar();
    await calendar.selectCell({ text: '19' });
    const changed = new Date(original);
    changed.setDate(19);
    submit();
    expect(saved).toHaveBeenLastCalledWith({ bookingDate: changed.toISOString() });

    const toggle = await loader.getHarness(MatTimepickerToggleHarness);
    await toggle.openTimepicker();
    const timepicker = await loader.getHarness(MatTimepickerHarness);
    const times = await timepicker.getOptions();
    await times[45].click();
    changed.setHours(11, 15, 0, 0);
    submit();
    expect(saved).toHaveBeenLastCalledWith({ bookingDate: changed.toISOString() });
  });

  it('rejects partial or invalid values and supports clearing an optional date-time', async () => {
    const { fixture, saved, submit, loader } = render(false);
    const date = await loader.getHarness(MatDatepickerInputHarness);
    const time = await loader.getHarness(MatTimepickerInputHarness);

    await date.setValue('20/11/2026');
    submit();
    fixture.detectChanges();
    expect(saved).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Enter a time.');
    expect(await time.isFocused()).toBe(true);

    await time.setValue('25:99');
    submit();
    fixture.detectChanges();
    expect(saved).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Enter a valid time.');

    await time.setValue('17:05:43');
    submit();
    expect(saved).toHaveBeenLastCalledWith({ bookingDate: new Date(2026, 10, 20, 17, 5, 43).toISOString() });

    await date.setValue('');
    await time.setValue('');
    submit();
    expect(saved).toHaveBeenLastCalledWith({ bookingDate: null });
  });
});
