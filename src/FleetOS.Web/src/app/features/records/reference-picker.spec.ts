import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Authorization } from '../../core/access';
import { ReferencePicker } from './reference-picker';

describe('ReferencePicker', () => {
  it('opens options in an overlay and restores trigger focus on Escape', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Authorization, useValue: { has: () => true } },
      ],
    });
    const fixture = TestBed.createComponent(ReferencePicker);
    fixture.componentRef.setInput('id', 'driver');
    fixture.componentRef.setInput('label', 'Driver');
    fixture.componentRef.setInput('reference', { resource: 'drivers', labelKey: 'driverName' });
    fixture.detectChanges();
    const trigger = fixture.nativeElement.querySelector('button') as HTMLButtonElement;

    trigger.click();
    fixture.detectChanges();

    const panel = document.getElementById('driver-options');
    const search = document.getElementById('driver-search');
    expect(panel?.closest('.cdk-overlay-pane')).toBeTruthy();
    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    expect(document.activeElement).toBe(search);

    search!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(document.getElementById('driver-options')).toBeNull();
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    expect(document.activeElement).toBe(trigger);
  });
});
