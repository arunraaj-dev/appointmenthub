import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { LocationBusinessHoursDayResponse } from '../api/models/location-business-hours-day-response';
import { LocationResponse } from '../api/models/location-response';
import { OrganizationsService } from '../api/services/organizations.service';
import { AuthService } from '../auth/auth.service';
import {
  AhNoticeComponent,
  AhSkeletonComponent,
} from '../../../projects/appointmenthub-ui/src/public-api';
import { apiErrorMessage } from '../shared/api-error-message';
import { ToastService } from '../shared/toast.service';
import { ADMIN_PAGE_STYLES } from './admin-page.styles';

interface BusinessInterval {
  opensAt: string;
  closesAt: string;
}

interface BusinessDay {
  dayOfWeek: number;
  label: string;
  intervals: BusinessInterval[];
}

@Component({
  selector: 'app-locations',
  imports: [FormsModule, AhNoticeComponent, AhSkeletonComponent],
  template: `
    <header class="page-heading">
      <div>
        <p class="eyebrow">Workspace setup</p>
        <h1>Locations</h1>
        <p>Manage your business addresses and the hours customers can book.</p>
      </div>
      @if (!isReadOnly) {
        <button
          class="button button--primary"
          type="button"
          (click)="showCreateForm = !showCreateForm"
        >
          {{ showCreateForm ? 'Close form' : 'Add location' }}
        </button>
      }
    </header>

    @if (isReadOnly) {
      <ah-notice class="notice" kind="info" title="Read-only access">
        Your Staff role can view locations and business hours. Editing requires Owner or Admin
        access.
      </ah-notice>
    }

    @if (message) {
      <ah-notice class="notice" [kind]="messageKind">{{ message }}</ah-notice>
    }

    @if (showCreateForm && !isReadOnly) {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>Add a location</h2>
            <p>Use an IANA time zone, such as America/Chicago.</p>
          </div>
        </div>
        <form class="stack" (ngSubmit)="createLocation()">
          <div class="grid">
            <div class="field">
              <label for="location-name">Location name</label
              ><input
                id="location-name"
                name="locationName"
                [(ngModel)]="newLocation.locationName"
                required
                maxlength="120"
              />
            </div>
            <div class="field">
              <label for="location-timezone">Time zone</label
              ><input
                id="location-timezone"
                name="timeZoneId"
                [(ngModel)]="newLocation.timeZoneId"
                required
                placeholder="America/Chicago"
              />
            </div>
            <div class="field">
              <label for="location-address">Address</label
              ><input
                id="location-address"
                name="addressLine1"
                [(ngModel)]="newLocation.addressLine1"
                required
                maxlength="200"
              />
            </div>
            <div class="field">
              <label for="location-address-2">Address line 2</label
              ><input
                id="location-address-2"
                name="addressLine2"
                [(ngModel)]="newLocation.addressLine2"
                maxlength="200"
              />
            </div>
            <div class="field">
              <label for="location-city">City</label
              ><input
                id="location-city"
                name="city"
                [(ngModel)]="newLocation.city"
                required
                maxlength="100"
              />
            </div>
            <div class="field">
              <label for="location-region">State / region</label
              ><input
                id="location-region"
                name="region"
                [(ngModel)]="newLocation.region"
                maxlength="100"
              />
            </div>
            <div class="field">
              <label for="location-postal">Postal code</label
              ><input
                id="location-postal"
                name="postalCode"
                [(ngModel)]="newLocation.postalCode"
                maxlength="24"
              />
            </div>
            <div class="field">
              <label for="location-country">Country code</label
              ><input
                id="location-country"
                name="countryCode"
                [(ngModel)]="newLocation.countryCode"
                required
                minlength="2"
                maxlength="2"
                placeholder="US"
              />
            </div>
          </div>
          <div class="actions">
            <button class="button button--primary" type="submit" [disabled]="saving()">
              Create location
            </button>
            <button class="button" type="button" (click)="showCreateForm = false">Cancel</button>
          </div>
        </form>
      </section>
    }

    @if (loading()) {
      <ah-skeleton variant="cards" [rows]="2" label="Loading locations" />
    } @else if (organization) {
      @if (organization.locations.length) {
        <section class="card">
          <div class="section-heading">
            <div>
              <h2>Your locations</h2>
              <p>
                {{ organization.locations.length }} location{{
                  organization.locations.length === 1 ? '' : 's'
                }}
                in {{ organization.organizationName }}.
              </p>
            </div>
          </div>
          <div class="location-list">
            @for (location of organization.locations; track location.locationId) {
              <button
                type="button"
                class="location-choice"
                [class.location-choice--selected]="isSelected(location.locationId)"
                (click)="selectLocation(location)"
              >
                <span
                  ><strong>{{ location.locationName }}</strong
                  ><small
                    >{{ location.city }}, {{ location.countryCode }} ·
                    {{ location.timeZoneId }}</small
                  ></span
                >
                @if (location.isDefault) {
                  <span class="badge badge--active">Default</span>
                }
              </button>
            }
          </div>
        </section>
      } @else {
        <section class="card empty">
          You do not have a location yet. Add one to configure your workspace.
        </section>
      }

      @if (selectedLocationId !== null) {
        <section class="card">
          <div class="section-heading">
            <div>
              <h2>Business hours</h2>
              <p>These hours determine when services may be booked at this location.</p>
            </div>
            @if (!isReadOnly) {
              <button
                class="button button--primary"
                type="button"
                [disabled]="saving() || hoursLoading()"
                (click)="saveBusinessHours()"
              >
                Save hours
              </button>
            }
          </div>
          @if (hoursLoading()) {
            <ah-skeleton variant="form" [rows]="7" label="Loading business hours" />
          } @else {
            <div class="hours-list">
              @for (day of days; track day.dayOfWeek) {
                <div class="hours-row">
                  <strong>{{ day.label }}</strong>
                  <div class="intervals">
                    @if (!day.intervals.length) {
                      <span class="muted">Closed</span>
                    }
                    @for (interval of day.intervals; track $index) {
                      <div class="inline-list">
                        <input
                          type="time"
                          [attr.aria-label]="day.label + ' opens at'"
                          [(ngModel)]="interval.opensAt"
                          [ngModelOptions]="{ standalone: true }"
                          [disabled]="isReadOnly"
                        />
                        <span class="muted">to</span>
                        <input
                          type="time"
                          [attr.aria-label]="day.label + ' closes at'"
                          [(ngModel)]="interval.closesAt"
                          [ngModelOptions]="{ standalone: true }"
                          [disabled]="isReadOnly"
                        />
                        @if (!isReadOnly) {
                          <button
                            class="button button--small button--danger"
                            type="button"
                            (click)="removeInterval(day, $index)"
                            [attr.aria-label]="'Remove ' + day.label + ' interval'"
                          >
                            Remove
                          </button>
                        }
                      </div>
                    }
                    @if (!isReadOnly) {
                      <button class="button button--small" type="button" (click)="addInterval(day)">
                        Add hours
                      </button>
                    }
                  </div>
                </div>
              }
            </div>
          }
        </section>
      }
    }
  `,
  styles: [
    ADMIN_PAGE_STYLES,
    `
      .location-list {
        display: grid;
        gap: 8px;
      }
      .location-choice {
        display: flex;
        min-height: 64px;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        padding: 11px 13px;
        border: 1px solid #e4e9e5;
        border-radius: 11px;
        background: #fff;
        color: #1d2b29;
        text-align: left;
        cursor: pointer;
      }
      .location-choice:hover,
      .location-choice--selected {
        border-color: #a9c8b7;
        background: #f4f8f5;
      }
      .location-choice strong,
      .location-choice small {
        display: block;
      }
      .location-choice strong {
        font-size: 0.86rem;
      }
      .location-choice small {
        margin-top: 4px;
        color: #71807d;
        font-size: 0.75rem;
      }
      .hours-list {
        display: grid;
      }
      .hours-row {
        display: grid;
        grid-template-columns: 115px minmax(0, 1fr);
        align-items: start;
        gap: 14px;
        padding: 14px 0;
        border-top: 1px solid #edf1ee;
      }
      .hours-row > strong {
        padding-top: 9px;
        font-size: 0.84rem;
      }
      .intervals {
        display: grid;
        gap: 9px;
      }
      .intervals input {
        min-height: 36px;
        padding: 6px 8px;
        border: 1px solid #d6e0da;
        border-radius: 8px;
        font: inherit;
        font-size: 0.8rem;
      }
      @media (max-width: 600px) {
        .hours-row {
          grid-template-columns: 1fr;
          gap: 8px;
        }
      }
    `,
  ],
})
export class LocationsComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly organizationsApi = inject(OrganizationsService);
  private readonly toast = inject(ToastService);

  organization: CurrentOrganizationResponse | null = null;
  selectedLocationId: number | null = null;
  days: BusinessDay[] = this.createDefaultDays();
  loading = signal(true);
  hoursLoading = signal(false);
  saving = signal(false);
  showCreateForm = false;
  private currentErrorMessage = '';
  get errorMessage(): string {
    return this.currentErrorMessage;
  }
  set errorMessage(message: string) {
    this.currentErrorMessage = message;
    if (message) this.toast.showError(message);
    else this.toast.dismiss();
  }
  message = '';
  messageKind: 'success' | 'info' = 'success';
  newLocation = {
    locationName: '',
    addressLine1: '',
    addressLine2: '',
    city: '',
    region: '',
    postalCode: '',
    countryCode: '',
    timeZoneId: '',
  };

  get isReadOnly(): boolean {
    const roleCode = this.auth.session()?.roleCode;
    return roleCode !== 'Owner' && roleCode !== 'Admin';
  }

  ngOnInit(): void {
    this.loadOrganization();
  }

  selectLocation(location: LocationResponse): void {
    this.selectedLocationId = Number(location.locationId);
    this.errorMessage = '';
    this.message = '';
    this.loadBusinessHours();
  }

  isSelected(locationId: number | string): boolean {
    return this.selectedLocationId === Number(locationId);
  }

  createLocation(): void {
    if (this.isReadOnly || this.saving()) return;
    const body = {
      locationName: this.newLocation.locationName.trim(),
      addressLine1: this.newLocation.addressLine1.trim(),
      addressLine2: this.newLocation.addressLine2.trim() || null,
      city: this.newLocation.city.trim(),
      region: this.newLocation.region.trim() || null,
      postalCode: this.newLocation.postalCode.trim() || null,
      countryCode: this.newLocation.countryCode.trim().toUpperCase(),
      timeZoneId: this.newLocation.timeZoneId.trim(),
    };
    if (
      !body.locationName ||
      !body.addressLine1 ||
      !body.city ||
      body.countryCode.length !== 2 ||
      !body.timeZoneId
    ) {
      this.errorMessage = 'Complete all required fields. Country code must contain two letters.';
      return;
    }

    this.saving.set(true);
    this.errorMessage = '';
    this.organizationsApi.organizationsCreateLocation({ body }).subscribe({
      next: (location) => {
        this.newLocation = {
          locationName: '',
          addressLine1: '',
          addressLine2: '',
          city: '',
          region: '',
          postalCode: '',
          countryCode: '',
          timeZoneId: '',
        };
        this.showCreateForm = false;
        this.message = 'Location created.';
        this.messageKind = 'success';
        this.saving.set(false);
        this.loadOrganization(Number(location.locationId));
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'The location could not be created.');
        this.saving.set(false);
      },
    });
  }

  addInterval(day: BusinessDay): void {
    day.intervals.push({ opensAt: '13:00', closesAt: '17:00' });
  }

  removeInterval(day: BusinessDay, index: number): void {
    day.intervals.splice(index, 1);
  }

  saveBusinessHours(): void {
    if (this.isReadOnly || this.saving() || this.selectedLocationId === null) return;
    const invalid = this.days.some((day) => {
      const sorted = [...day.intervals].sort((a, b) => a.opensAt.localeCompare(b.opensAt));
      return sorted.some(
        (interval, index) =>
          !interval.opensAt ||
          !interval.closesAt ||
          interval.opensAt >= interval.closesAt ||
          (index > 0 && sorted[index - 1].closesAt > interval.opensAt),
      );
    });
    if (invalid) {
      this.errorMessage =
        'Check that each time range is valid and does not overlap another range on the same day.';
      return;
    }

    this.saving.set(true);
    this.errorMessage = '';
    this.organizationsApi
      .organizationsUpdateBusinessHours({
        locationId: this.selectedLocationId,
        body: {
          days: this.days.map((day) => ({
            dayOfWeek: day.dayOfWeek,
            intervals: day.intervals.map((interval) => ({
              opensAt: `${interval.opensAt}:00`,
              closesAt: `${interval.closesAt}:00`,
            })),
          })),
        },
      })
      .subscribe({
        next: () => {
          this.message = 'Business hours saved.';
          this.messageKind = 'success';
          this.saving.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Business hours could not be saved.');
          this.saving.set(false);
        },
      });
  }

  private loadOrganization(selectLocationId?: number): void {
    this.loading.set(true);
    this.organizationsApi.organizationsGetCurrent().subscribe({
      next: (organization) => {
        this.organization = organization;
        const selected =
          organization.locations.find(
            (location) =>
              Number(location.locationId) === (selectLocationId ?? this.selectedLocationId),
          ) ?? organization.locations[0];
        this.selectedLocationId = selected ? Number(selected.locationId) : null;
        this.loading.set(false);
        if (selected) this.loadBusinessHours();
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Locations could not be loaded.');
        this.loading.set(false);
      },
    });
  }

  private loadBusinessHours(): void {
    if (this.selectedLocationId === null) return;
    this.hoursLoading.set(true);
    this.organizationsApi
      .organizationsGetBusinessHours({ locationId: this.selectedLocationId })
      .subscribe({
        next: (response) => {
          this.days = this.createDefaultDays().map((day) => {
            const savedDay = response.days.find(
              (candidate) => this.dayNumber(candidate.dayOfWeek) === day.dayOfWeek,
            );
            return {
              ...day,
              intervals:
                savedDay?.intervals.map((interval) => ({
                  opensAt: interval.opensAt.slice(0, 5),
                  closesAt: interval.closesAt.slice(0, 5),
                })) ?? [],
            };
          });
          this.hoursLoading.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Business hours could not be loaded.');
          this.hoursLoading.set(false);
        },
      });
  }

  private createDefaultDays(): BusinessDay[] {
    return [
      { dayOfWeek: 1, label: 'Monday', intervals: [] },
      { dayOfWeek: 2, label: 'Tuesday', intervals: [] },
      { dayOfWeek: 3, label: 'Wednesday', intervals: [] },
      { dayOfWeek: 4, label: 'Thursday', intervals: [] },
      { dayOfWeek: 5, label: 'Friday', intervals: [] },
      { dayOfWeek: 6, label: 'Saturday', intervals: [] },
      { dayOfWeek: 7, label: 'Sunday', intervals: [] },
    ];
  }

  private dayNumber(value: number | string): number {
    if (typeof value === 'number') return value === 0 ? 7 : value;
    const names = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'];
    const namedDay = names.indexOf(value.toLowerCase());
    const number = namedDay >= 0 ? namedDay + 1 : Number(value);
    return number === 0 ? 7 : number;
  }
}
