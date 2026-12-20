import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { StaffResponse } from '../api/models/staff-response';
import { OrganizationsService } from '../api/services/organizations.service';
import { StaffService } from '../api/services/staff.service';
import { TeamComponent } from './team.component';

describe('TeamComponent', () => {
  it('replaces the skeleton with API results when requests resolve asynchronously', async () => {
    const organizationResponse = new Subject<CurrentOrganizationResponse>();
    const staffResponse = new Subject<StaffResponse[]>();

    await TestBed.configureTestingModule({
      imports: [TeamComponent],
      providers: [
        {
          provide: OrganizationsService,
          useValue: { organizationsGetCurrent: () => organizationResponse },
        },
        { provide: StaffService, useValue: { staffGetAll: () => staffResponse } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(TeamComponent);
    fixture.autoDetectChanges();
    expect(fixture.nativeElement.querySelector('ah-skeleton')).not.toBeNull();

    organizationResponse.next({
      organizationId: 1,
      organizationName: 'Demo Siddha Centre',
      baseCurrencyCode: 'INR',
      businessType: 'Siddha consultation',
      contactEmail: 'owner@example.test',
      contactPhone: null,
      locations: [],
    });
    staffResponse.next([
      {
        displayName: 'Ravi Kumar',
        email: 'ravi@example.test',
        isActive: true,
        locations: [],
        roleCode: 'Staff',
        userId: 2,
      },
    ]);

    await fixture.whenStable();

    expect(fixture.nativeElement.textContent).toContain('Ravi Kumar');
    expect(fixture.nativeElement.querySelector('ah-skeleton')).toBeNull();
  });
});
