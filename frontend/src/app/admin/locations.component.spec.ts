import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OrganizationsService } from '../api/services/organizations.service';
import { AuthService } from '../auth/auth.service';
import { ToastService } from '../shared/toast.service';
import { LocationsComponent } from './locations.component';

describe('LocationsComponent', () => {
  let organizationsApi: {
    organizationsUpdateBusinessHours: ReturnType<typeof vi.fn>;
  };
  let fixture: ComponentFixture<LocationsComponent>;

  beforeEach(async () => {
    organizationsApi = {
      organizationsUpdateBusinessHours: vi.fn(() => of(undefined)),
    };
    await TestBed.configureTestingModule({
      imports: [LocationsComponent],
      providers: [
        { provide: AuthService, useValue: { session: () => ({ roleCode: 'Owner' }) } },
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
                locations: [
                  {
                    locationId: 12,
                    locationName: 'Downtown',
                    addressLine1: '100 Main St',
                    addressLine2: null,
                    city: 'Springfield',
                    region: null,
                    postalCode: null,
                    countryCode: 'US',
                    timeZoneId: 'America/Chicago',
                    businessHoursConfiguredAtUtc: null,
                    isDefault: true,
                  },
                ],
              }),
            ),
            organizationsGetBusinessHours: vi.fn(() => of({ locationId: 12, days: [] })),
            ...organizationsApi,
          },
        },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(LocationsComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('saves a complete seven-day business-hours schedule using API time values', () => {
    const component = fixture.componentInstance;
    component.days[0].intervals = [{ opensAt: '09:00', closesAt: '17:00' }];

    component.saveBusinessHours();

    expect(organizationsApi.organizationsUpdateBusinessHours).toHaveBeenCalledWith({
      locationId: 12,
      body: {
        days: [
          { dayOfWeek: 1, intervals: [{ opensAt: '09:00:00', closesAt: '17:00:00' }] },
          { dayOfWeek: 2, intervals: [] },
          { dayOfWeek: 3, intervals: [] },
          { dayOfWeek: 4, intervals: [] },
          { dayOfWeek: 5, intervals: [] },
          { dayOfWeek: 6, intervals: [] },
          { dayOfWeek: 7, intervals: [] },
        ],
      },
    });
    expect(component.message).toBe('Business hours saved.');
  });

  it('rejects overlapping intervals before calling the API', () => {
    const component = fixture.componentInstance;
    const toast = TestBed.inject(ToastService);
    component.days[0].intervals = [
      { opensAt: '09:00', closesAt: '12:00' },
      { opensAt: '11:00', closesAt: '15:00' },
    ];

    component.saveBusinessHours();

    expect(organizationsApi.organizationsUpdateBusinessHours).not.toHaveBeenCalled();
    expect(component.errorMessage).toContain('does not overlap');
    expect(toast.current()?.message).toContain('overlap');
  });
});
