import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Authorization } from '../../core/access';
import { Copilot } from './copilot';
import type { ChatResponse } from './models/copilot.model';

describe('Copilot structured results', () => {
  it('renders verified service thresholds and carries protected context after provider failure', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: Authorization, useValue: { has: () => true } },
      ],
    });
    const fixture = TestBed.createComponent(Copilot);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const textarea = fixture.nativeElement.querySelector('textarea') as HTMLTextAreaElement;
    const form = fixture.nativeElement.querySelector('form') as HTMLFormElement;
    const ask = (question: string) => {
      textarea.value = question;
      textarea.dispatchEvent(new Event('input', { bubbles: true }));
      form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
      return http.expectOne('/api/ai/conversation');
    };

    const first = ask('When is the next service for VAN-2?');
    expect(first.request.body.contextToken).toBeNull();
    first.flush({
      answer: 'FleetOS retrieved the figures below. Copilot’s explanation is temporarily unavailable.',
      maintenancePredictions: [],
      explanationStatus: 'provider unavailable',
      contextToken: 'protected-context',
      scheduledMaintenance: [{
        vehicleId: 'vehicle-2',
        vehicleNumber: 'VAN-2',
        registrationNumber: 'MH02AB0102',
        serviceType: 3,
        targetOdometerKm: 89000,
        scheduledDate: '2027-02-15',
        projectedMileageDate: null,
        remainingKm: 1000,
        status: 'Missing data',
        odometerSource: 'Workshop',
        dateSource: 'Override',
        reason: 'Insufficient recent odometer history for a mileage projection.',
        serviceHistoryId: 'service-3',
        templateId: 'template-1',
        overrideId: 'override-1',
        calculatedAt: '2026-12-08T10:00:00Z',
      }],
    } satisfies ChatResponse);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('temporarily unavailable');
    expect(text).toContain('89,000 km · Workshop');
    expect(text).toContain('15 Feb 2027 · Override');
    expect(text).toContain('Missing data');
    expect(fixture.nativeElement.querySelector('a[href="/maintenance/service/service-3"]')).toBeTruthy();

    const followUp = ask('What about the first one?');
    expect(followUp.request.body.contextToken).toBe('protected-context');
    followUp.flush({ answer: 'The same van.', maintenancePredictions: [] } satisfies ChatResponse);
    http.verify();
  });
});
