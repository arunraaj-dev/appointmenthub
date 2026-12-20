import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideApiConfiguration } from '../api/api-configuration';
import { PublicBookingApiService } from './public-booking-api.service';

describe('PublicBookingApiService', () => {
  let api: PublicBookingApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        PublicBookingApiService,
        provideHttpClient(),
        provideHttpClientTesting(),
        provideApiConfiguration(''),
      ],
    });
    api = TestBed.inject(PublicBookingApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads public booking options from the organization booking route', () => {
    api.getOptions('org-123').subscribe((options) => expect(options).toEqual([]));

    const request = http.expectOne('/api/public/organizations/org-123/booking/options');
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('sends the selected identifiers and local date when requesting availability', () => {
    api.getAvailability('org-123', 41, 12, 8, '2026-04-15').subscribe();

    const request = http.expectOne(
      (candidate) =>
        candidate.url === '/api/public/organizations/org-123/booking/availability' &&
        candidate.params.get('staffUserId') === '41' &&
        candidate.params.get('locationId') === '12' &&
        candidate.params.get('serviceId') === '8' &&
        candidate.params.get('date') === '2026-04-15',
    );
    expect(request.request.method).toBe('GET');
    request.flush({
      staffUserId: 41,
      locationId: 12,
      serviceId: 8,
      serviceName: 'Consultation',
      locationTimeZoneId: 'UTC',
      date: '2026-04-15',
      durationMinutes: 30,
      slots: [],
    });
  });

  it('sends guest details as JSON to the generated verification endpoint', () => {
    api
      .requestVerification('org-123', {
        staffUserId: 41,
        locationId: 12,
        serviceId: 8,
        date: '2026-04-15',
        startsAt: '09:00:00',
        customerName: 'Jamie Rivera',
        customerPhone: '5551234567',
        customerEmail: 'jamie@example.com',
        note: null,
      })
      .subscribe();

    const request = http.expectOne('/api/public/organizations/org-123/booking/verifications');
    expect(request.request.method).toBe('POST');
    expect(request.request.headers.get('Content-Type')).toBe('application/json');
    expect(request.request.body).toEqual({
      staffUserId: 41,
      locationId: 12,
      serviceId: 8,
      date: '2026-04-15',
      startsAt: '09:00:00',
      customerName: 'Jamie Rivera',
      customerPhone: '5551234567',
      customerEmail: 'jamie@example.com',
      note: null,
    });
    request.flush({ verificationId: 'c3b66b4c-88ed-43bd-969c-2dff2879c41e' });
  });

  it('posts the verification code to the selected verification resource', () => {
    const verificationId = 'c3b66b4c-88ed-43bd-969c-2dff2879c41e';
    api.confirmVerification('org-123', verificationId, '12345678').subscribe();

    const request = http.expectOne(
      `/api/public/organizations/org-123/booking/verifications/${verificationId}/confirm`,
    );
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ code: '12345678' });
    request.flush({});
  });
});
