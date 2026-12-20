import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AppointmentsService } from '../api/services/appointments.service';
import { OrganizationsService } from '../api/services/organizations.service';
import { StaffAvailabilityService } from '../api/services/staff-availability.service';
import { StaffService } from '../api/services/staff.service';
import { AppointmentsComponent } from './appointments.component';

describe('AppointmentsComponent', () => {
  let appointmentsApi: {
    appointmentsGetAll: ReturnType<typeof vi.fn>;
    appointmentsCreate: ReturnType<typeof vi.fn>;
  };
  let fixture: ComponentFixture<AppointmentsComponent>;

  beforeEach(async () => {
    appointmentsApi = {
      appointmentsGetAll: vi.fn(() => of([])),
      appointmentsCreate: vi.fn(() => of({})),
    };
    await TestBed.configureTestingModule({
      imports: [AppointmentsComponent],
      providers: [
        { provide: AppointmentsService, useValue: appointmentsApi },
        {
          provide: OrganizationsService,
          useValue: {
            organizationsGetCurrent: vi.fn(() =>
              of({
                organizationId: 1,
                organizationName: 'Test workspace',
                businessType: 'Wellness',
                baseCurrencyCode: 'USD',
                contactEmail: 'owner@example.test',
                contactPhone: null,
                locations: [],
              }),
            ),
            organizationsGetServices: vi.fn(() => of([])),
          },
        },
        { provide: StaffService, useValue: { staffGetAll: vi.fn(() => of([])) } },
        { provide: StaffAvailabilityService, useValue: { staffAvailabilityGet: vi.fn() } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(AppointmentsComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('refuses to create an appointment at a time not returned by availability', () => {
    const component = fixture.componentInstance;
    component.bookingForm = {
      locationId: 12,
      serviceId: 8,
      staffUserId: 41,
      date: '2026-04-15',
      startsAt: '10:00:00',
      customerName: 'Jamie Rivera',
      customerPhone: '5551234567',
      customerEmail: '',
      note: '',
    };
    component.availability = {
      date: '2026-04-15',
      durationMinutes: 30,
      locationId: 12,
      locationTimeZoneId: 'UTC',
      serviceId: 8,
      serviceName: 'Consultation',
      staffUserId: 41,
      slots: [{ startsAt: '09:00:00', endsAt: '09:30:00' }],
    };

    component.createAppointment();

    expect(appointmentsApi.appointmentsCreate).not.toHaveBeenCalled();
    expect(component.errorMessage).toContain('availability results');
  });

  it('creates an appointment using the selected API-provided slot and identifiers', () => {
    const component = fixture.componentInstance;
    component.bookingForm = {
      locationId: 12,
      serviceId: 8,
      staffUserId: 41,
      date: '2026-04-15',
      startsAt: '09:00:00',
      customerName: 'Jamie Rivera',
      customerPhone: '5551234567',
      customerEmail: 'jamie@example.test',
      note: 'First visit',
    };
    component.availability = {
      date: '2026-04-15',
      durationMinutes: 30,
      locationId: 12,
      locationTimeZoneId: 'UTC',
      serviceId: 8,
      serviceName: 'Consultation',
      staffUserId: 41,
      slots: [{ startsAt: '09:00:00', endsAt: '09:30:00' }],
    };

    component.createAppointment();

    expect(appointmentsApi.appointmentsCreate).toHaveBeenCalledWith({
      body: {
        locationId: 12,
        serviceId: 8,
        staffUserId: 41,
        date: '2026-04-15',
        startsAt: '09:00:00',
        customerName: 'Jamie Rivera',
        customerPhone: '5551234567',
        customerEmail: 'jamie@example.test',
        note: 'First visit',
      },
    });
    expect(component.message).toBe('Appointment created.');
  });
});
