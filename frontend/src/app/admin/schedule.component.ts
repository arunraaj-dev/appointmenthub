import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { AvailabilitySlotResponse } from '../api/models/availability-slot-response';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { ServiceResponse } from '../api/models/service-response';
import { StaffResponse } from '../api/models/staff-response';
import { StaffTimeOffResponse } from '../api/models/staff-time-off-response';
import { OrganizationsService } from '../api/services/organizations.service';
import { StaffAvailabilityService } from '../api/services/staff-availability.service';
import { StaffSchedulesService } from '../api/services/staff-schedules.service';
import { StaffService } from '../api/services/staff.service';
import { StaffTimeOffService } from '../api/services/staff-time-off.service';
import {
  AhNoticeComponent,
  AhSkeletonComponent,
} from '../../../projects/appointmenthub-ui/src/public-api';
import { apiErrorMessage } from '../shared/api-error-message';
import { ToastService } from '../shared/toast.service';
import { ADMIN_PAGE_STYLES } from './admin-page.styles';

interface ScheduleInterval {
  opensAt: string;
  closesAt: string;
}

interface ScheduleDay {
  dayOfWeek: number;
  label: string;
  intervals: ScheduleInterval[];
}

@Component({
  selector: 'app-schedule',
  imports: [FormsModule, AhNoticeComponent, AhSkeletonComponent],
  template: `
    <header class="page-heading">
      <div>
        <p class="eyebrow">Workspace management</p>
        <h1>Schedule & time off</h1>
        <p>Set a teammate’s weekly hours, record time off, and preview bookable slots.</p>
      </div>
    </header>

    @if (message) {
      <ah-notice class="notice" [kind]="messageKind">{{ message }}</ah-notice>
    }

    @if (loading()) {
      <section class="card">
        <ah-skeleton variant="form" [rows]="3" label="Loading scheduling data" />
      </section>
    } @else {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>Choose a schedule</h2>
            <p>Schedules are configured per teammate and location.</p>
          </div>
        </div>
        <div class="grid">
          <div class="field">
            <label for="schedule-staff">Team member</label>
            <select
              id="schedule-staff"
              name="scheduleStaff"
              [(ngModel)]="selectedStaffId"
              (ngModelChange)="onSelectionChanged()"
            >
              <option [ngValue]="null" disabled>Select a team member</option>
              @for (member of availableStaff; track member.userId) {
                <option [ngValue]="toId(member.userId)">{{ member.displayName }}</option>
              }
            </select>
          </div>
          <div class="field">
            <label for="schedule-location">Location</label>
            <select
              id="schedule-location"
              name="scheduleLocation"
              [(ngModel)]="selectedLocationId"
              (ngModelChange)="onSelectionChanged()"
            >
              <option [ngValue]="null" disabled>Select a location</option>
              @for (location of availableLocations; track location.locationId) {
                <option [ngValue]="toId(location.locationId)">{{ location.locationName }}</option>
              }
            </select>
          </div>
        </div>
      </section>

      @if (selectedStaffId !== null && selectedLocationId !== null) {
        <section class="card">
          <div class="section-heading">
            <div>
              <h2>Weekly working hours</h2>
              <p>All times are local to {{ selectedLocationName }}.</p>
            </div>
            <button
              class="button button--primary"
              type="button"
              [disabled]="saving() || scheduleLoading()"
              (click)="saveSchedule()"
            >
              Save schedule
            </button>
          </div>
          @if (scheduleLoading()) {
            <ah-skeleton variant="form" [rows]="7" label="Loading weekly schedule" />
          } @else {
            <div class="schedule-list">
              @for (day of days; track day.dayOfWeek) {
                <div class="schedule-row">
                  <strong>{{ day.label }}</strong>
                  <div class="intervals">
                    @if (!day.intervals.length) {
                      <span class="muted">Not scheduled</span>
                    }
                    @for (interval of day.intervals; track $index) {
                      <div class="inline-list">
                        <input
                          type="time"
                          [attr.aria-label]="day.label + ' starts at'"
                          [(ngModel)]="interval.opensAt"
                          [ngModelOptions]="{ standalone: true }"
                        />
                        <span class="muted">to</span>
                        <input
                          type="time"
                          [attr.aria-label]="day.label + ' ends at'"
                          [(ngModel)]="interval.closesAt"
                          [ngModelOptions]="{ standalone: true }"
                        />
                        <button
                          class="button button--small button--danger"
                          type="button"
                          (click)="removeInterval(day, $index)"
                        >
                          Remove
                        </button>
                      </div>
                    }
                    <button class="button button--small" type="button" (click)="addInterval(day)">
                      Add hours
                    </button>
                  </div>
                </div>
              }
            </div>
          }
        </section>

        <section class="card">
          <div class="section-heading">
            <div>
              <h2>Time off</h2>
              <p>Record a full-day absence or a partial-day block for this teammate.</p>
            </div>
          </div>
          <form class="stack" (ngSubmit)="createTimeOff()">
            <div class="grid grid--three">
              <div class="field">
                <label for="timeoff-start-date">Start date</label
                ><input
                  id="timeoff-start-date"
                  name="startDate"
                  type="date"
                  [(ngModel)]="timeOffForm.startDate"
                  required
                />
              </div>
              <div class="field">
                <label for="timeoff-end-date">End date</label
                ><input
                  id="timeoff-end-date"
                  name="endDate"
                  type="date"
                  [(ngModel)]="timeOffForm.endDate"
                  required
                />
              </div>
              <div class="field">
                <label for="timeoff-reason">Reason</label>
                <select id="timeoff-reason" name="reasonCode" [(ngModel)]="timeOffForm.reasonCode">
                  <option value="Vacation">Vacation</option>
                  <option value="SickLeave">Sick leave</option>
                  <option value="Personal">Personal</option>
                  <option value="Other">Other</option>
                </select>
              </div>
              <div class="field">
                <label for="timeoff-start-time"
                  >Start time <span class="muted">(optional)</span></label
                ><input
                  id="timeoff-start-time"
                  name="startTime"
                  type="time"
                  [(ngModel)]="timeOffForm.startTime"
                />
              </div>
              <div class="field">
                <label for="timeoff-end-time">End time <span class="muted">(optional)</span></label
                ><input
                  id="timeoff-end-time"
                  name="endTime"
                  type="time"
                  [(ngModel)]="timeOffForm.endTime"
                />
              </div>
              <div class="field">
                <label for="timeoff-note">Note <span class="muted">(optional)</span></label
                ><input
                  id="timeoff-note"
                  name="note"
                  [(ngModel)]="timeOffForm.note"
                  maxlength="500"
                />
              </div>
            </div>
            <p class="muted">
              For a partial day, enter both times and choose a single date. The time zone is
              {{ selectedLocationTimeZone }}.
            </p>
            <div class="actions">
              <button class="button button--primary" type="submit" [disabled]="saving()">
                Add time off
              </button>
            </div>
          </form>

          @if (timeOffLoading()) {
            <ah-skeleton variant="table" [rows]="3" [columns]="6" label="Loading time off" />
          } @else if (timeOff.length) {
            <div class="table-wrap timeoff-table">
              <table>
                <thead>
                  <tr>
                    <th>Dates</th>
                    <th>Time</th>
                    <th>Reason</th>
                    <th>Note</th>
                    <th>Status</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  @for (entry of timeOff; track entry.timeOffId) {
                    <tr>
                      <td>
                        {{ entry.startDate
                        }}{{ entry.endDate !== entry.startDate ? ' – ' + entry.endDate : '' }}
                      </td>
                      <td>
                        {{
                          entry.startTime
                            ? entry.startTime.slice(0, 5) + '–' + (entry.endTime ?? '').slice(0, 5)
                            : 'All day'
                        }}
                      </td>
                      <td>{{ entry.reasonCode }}</td>
                      <td>{{ entry.note || '—' }}</td>
                      <td>
                        <span
                          class="badge {{ entry.isActive ? 'badge--active' : 'badge--inactive' }}"
                          >{{ entry.isActive ? 'Active' : 'Cancelled' }}</span
                        >
                      </td>
                      <td>
                        @if (entry.isActive) {
                          <button
                            class="button button--small button--danger"
                            type="button"
                            (click)="cancelTimeOff(entry)"
                          >
                            Cancel
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          } @else {
            <div class="empty">No time off is recorded for the next 30 days.</div>
          }
        </section>

        <section class="card">
          <div class="section-heading">
            <div>
              <h2>Availability preview</h2>
              <p>Preview generated appointment slots for this teammate.</p>
            </div>
          </div>
          <div class="grid">
            <div class="field">
              <label for="availability-service">Service</label>
              <select
                id="availability-service"
                name="availabilityService"
                [(ngModel)]="selectedServiceId"
                (ngModelChange)="availability = null"
                [disabled]="servicesLoading()"
              >
                <option [ngValue]="null" disabled>
                  {{ servicesLoading() ? 'Loading services…' : 'Select a service' }}
                </option>
                @for (service of availableServices; track service.serviceId) {
                  <option [ngValue]="toId(service.serviceId)">{{ service.name }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label for="availability-date">Date</label
              ><input
                id="availability-date"
                name="availabilityDate"
                type="date"
                [(ngModel)]="availabilityDate"
              />
            </div>
          </div>
          <div class="actions preview-actions">
            <button
              class="button button--primary"
              type="button"
              [disabled]="
                !selectedServiceId ||
                !selectedStaffId ||
                !selectedLocationId ||
                !availabilityDate ||
                availabilityLoading()
              "
              (click)="loadAvailability()"
            >
              Show availability
            </button>
          </div>
          @if (availabilityLoading()) {
            <ah-skeleton variant="content" [rows]="2" label="Checking availability" />
          }
          @if (availability) {
            @if (availability.slots.length) {
              <div class="inline-list slots">
                @for (slot of availability.slots; track slot.startsAt) {
                  <span class="badge"
                    >{{ displayTime(slot.startsAt) }} – {{ displayTime(slot.endsAt) }}</span
                  >
                }
              </div>
            } @else {
              <div class="empty">No available appointment slots for this selection.</div>
            }
          }
        </section>
      } @else if (!availableStaff.length || !availableLocations.length) {
        <section class="card empty">
          Add a location and an active team member with location access to configure schedules.
        </section>
      }
    }
  `,
  styles: [
    ADMIN_PAGE_STYLES,
    `
      .schedule-list {
        display: grid;
      }
      .schedule-row {
        display: grid;
        grid-template-columns: 115px minmax(0, 1fr);
        align-items: start;
        gap: 14px;
        padding: 14px 0;
        border-top: 1px solid #edf1ee;
      }
      .schedule-row > strong {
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
      .timeoff-table {
        margin-top: 20px;
      }
      .preview-actions {
        margin-top: 14px;
      }
      .slots {
        margin-top: 14px;
      }
      @media (max-width: 600px) {
        .schedule-row {
          grid-template-columns: 1fr;
          gap: 8px;
        }
      }
    `,
  ],
})
export class ScheduleComponent implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly organizationsApi = inject(OrganizationsService);
  private readonly staffApi = inject(StaffService);
  private readonly schedulesApi = inject(StaffSchedulesService);
  private readonly timeOffApi = inject(StaffTimeOffService);
  private readonly availabilityApi = inject(StaffAvailabilityService);

  organization: CurrentOrganizationResponse | null = null;
  staff: StaffResponse[] = [];
  services: ServiceResponse[] = [];
  days: ScheduleDay[] = this.createDefaultDays();
  timeOff: StaffTimeOffResponse[] = [];
  availability: { slots: AvailabilitySlotResponse[] } | null = null;
  selectedStaffId: number | null = null;
  selectedLocationId: number | null = null;
  selectedServiceId: number | null = null;
  availabilityDate = this.localDate(new Date());
  timeOffForm = {
    startDate: this.localDate(new Date()),
    endDate: this.localDate(new Date()),
    reasonCode: 'Vacation',
    startTime: '',
    endTime: '',
    note: '',
  };
  loading = signal(true);
  scheduleLoading = signal(false);
  timeOffLoading = signal(false);
  availabilityLoading = signal(false);
  servicesLoading = signal(true);
  saving = signal(false);
  message = '';
  messageKind: 'success' | 'info' = 'success';
  private currentErrorMessage = '';
  get errorMessage(): string {
    return this.currentErrorMessage;
  }
  set errorMessage(message: string) {
    this.currentErrorMessage = message;
    if (message) this.toast.showError(message);
    else this.toast.dismiss();
  }

  get availableStaff(): StaffResponse[] {
    return this.staff.filter((member) => member.isActive);
  }

  get availableLocations() {
    const locations = this.organization?.locations ?? [];
    const member = this.staff.find(
      (candidate) => Number(candidate.userId) === this.selectedStaffId,
    );
    if (!member) return locations;
    return locations.filter((location) =>
      member.locations.some(
        (assignment) =>
          assignment.isActive && Number(assignment.locationId) === Number(location.locationId),
      ),
    );
  }

  get availableServices(): ServiceResponse[] {
    return this.services.filter(
      (service) =>
        service.isActive &&
        service.locations.some(
          (offer) => offer.isActive && Number(offer.locationId) === this.selectedLocationId,
        ),
    );
  }

  get selectedLocationName(): string {
    return (
      this.availableLocations.find(
        (location) => Number(location.locationId) === this.selectedLocationId,
      )?.locationName ?? 'the selected location'
    );
  }

  get selectedLocationTimeZone(): string {
    return (
      this.availableLocations.find(
        (location) => Number(location.locationId) === this.selectedLocationId,
      )?.timeZoneId ?? 'the location time zone'
    );
  }

  ngOnInit(): void {
    this.loadServices();
    forkJoin({
      organization: this.organizationsApi.organizationsGetCurrent(),
      staff: this.staffApi.staffGetAll(),
    }).subscribe({
      next: ({ organization, staff }) => {
        this.organization = organization;
        this.staff = staff;
        this.loading.set(false);
        const member = this.availableStaff.find((candidate) =>
          candidate.locations.some((location) => location.isActive),
        );
        if (member) {
          this.selectedStaffId = Number(member.userId);
          const assigned = member.locations.find((location) => location.isActive);
          this.selectedLocationId = assigned ? Number(assigned.locationId) : null;
        } else {
          this.selectedLocationId = organization.locations[0]
            ? Number(organization.locations[0].locationId)
            : null;
        }
        this.selectFirstAvailableService();
        this.loadSelectedData();
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Scheduling data could not be loaded.');
        this.loading.set(false);
      },
    });
  }

  private loadServices(): void {
    this.organizationsApi.organizationsGetServices().subscribe({
      next: (services) => {
        this.services = services;
        this.servicesLoading.set(false);
        this.selectFirstAvailableService();
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Services could not be loaded.');
        this.servicesLoading.set(false);
      },
    });
  }

  toId(id: number | string): number {
    return Number(id);
  }

  onSelectionChanged(): void {
    this.errorMessage = '';
    this.message = '';
    this.availability = null;
    const permittedLocationIds = this.availableLocations.map((location) =>
      Number(location.locationId),
    );
    if (
      this.selectedLocationId !== null &&
      !permittedLocationIds.includes(this.selectedLocationId)
    ) {
      this.selectedLocationId = permittedLocationIds[0] ?? null;
    }
    this.selectFirstAvailableService();
    this.loadSelectedData();
  }

  addInterval(day: ScheduleDay): void {
    day.intervals.push({ opensAt: '13:00', closesAt: '17:00' });
  }

  removeInterval(day: ScheduleDay, index: number): void {
    day.intervals.splice(index, 1);
  }

  saveSchedule(): void {
    if (this.saving() || this.selectedStaffId === null || this.selectedLocationId === null) return;
    if (!this.validIntervals()) {
      this.errorMessage =
        'Check that each time range is valid and does not overlap another range on the same day.';
      return;
    }
    this.saving.set(true);
    this.errorMessage = '';
    this.schedulesApi
      .staffSchedulesReplace({
        staffUserId: this.selectedStaffId,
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
          this.message = 'Weekly schedule saved.';
          this.messageKind = 'success';
          this.saving.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The weekly schedule could not be saved.');
          this.saving.set(false);
        },
      });
  }

  createTimeOff(): void {
    if (this.saving() || this.selectedStaffId === null || this.selectedLocationId === null) return;
    const hasStartTime = Boolean(this.timeOffForm.startTime);
    const hasEndTime = Boolean(this.timeOffForm.endTime);
    if (
      !this.timeOffForm.startDate ||
      !this.timeOffForm.endDate ||
      this.timeOffForm.endDate < this.timeOffForm.startDate
    ) {
      this.errorMessage =
        'Choose a valid date range; the end date must be on or after the start date.';
      return;
    }
    if (
      hasStartTime !== hasEndTime ||
      (hasStartTime &&
        (this.timeOffForm.startDate !== this.timeOffForm.endDate ||
          this.timeOffForm.startTime >= this.timeOffForm.endTime))
    ) {
      this.errorMessage =
        'For partial-day time off, provide both times on one date and make the end time later.';
      return;
    }
    this.saving.set(true);
    this.errorMessage = '';
    this.timeOffApi
      .staffTimeOffCreate({
        staffUserId: this.selectedStaffId,
        locationId: this.selectedLocationId,
        body: {
          startDate: this.timeOffForm.startDate,
          endDate: this.timeOffForm.endDate,
          startTime: hasStartTime ? `${this.timeOffForm.startTime}:00` : null,
          endTime: hasEndTime ? `${this.timeOffForm.endTime}:00` : null,
          reasonCode: this.timeOffForm.reasonCode,
          note: this.timeOffForm.note.trim() || null,
        },
      })
      .subscribe({
        next: () => {
          this.message = 'Time off recorded.';
          this.messageKind = 'success';
          this.saving.set(false);
          this.loadTimeOff();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Time off could not be recorded.');
          this.saving.set(false);
        },
      });
  }

  cancelTimeOff(entry: StaffTimeOffResponse): void {
    if (this.selectedStaffId === null || this.selectedLocationId === null) return;
    if (!window.confirm('Cancel this time-off entry?')) return;
    this.errorMessage = '';
    this.timeOffApi
      .staffTimeOffCancel({
        staffUserId: this.selectedStaffId,
        locationId: this.selectedLocationId,
        timeOffId: Number(entry.timeOffId),
      })
      .subscribe({
        next: () => {
          this.message = 'Time off cancelled.';
          this.messageKind = 'success';
          this.loadTimeOff();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Time off could not be cancelled.');
        },
      });
  }

  loadAvailability(): void {
    if (
      !this.selectedServiceId ||
      !this.selectedStaffId ||
      !this.selectedLocationId ||
      !this.availabilityDate
    )
      return;
    this.availability = null;
    this.availabilityLoading.set(true);
    this.errorMessage = '';
    this.availabilityApi
      .staffAvailabilityGet({
        staffUserId: this.selectedStaffId,
        locationId: this.selectedLocationId,
        serviceId: this.selectedServiceId,
        date: this.availabilityDate,
        slotIntervalMinutes: 30,
      })
      .subscribe({
        next: (response) => {
          this.availability = response;
          this.availabilityLoading.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Availability could not be loaded.');
          this.availabilityLoading.set(false);
        },
      });
  }

  displayTime(value: string): string {
    return value.slice(0, 5);
  }

  private loadSelectedData(): void {
    if (this.selectedStaffId === null || this.selectedLocationId === null) return;
    this.scheduleLoading.set(true);
    this.timeOffLoading.set(true);
    forkJoin({
      schedule: this.schedulesApi.staffSchedulesGet({
        staffUserId: this.selectedStaffId,
        locationId: this.selectedLocationId,
      }),
      timeOff: this.timeOffApi.staffTimeOffGetAll({
        staffUserId: this.selectedStaffId,
        locationId: this.selectedLocationId,
        fromDate: this.localDate(new Date()),
        toDate: this.dateAfterDays(30),
      }),
    }).subscribe({
      next: ({ schedule, timeOff }) => {
        this.days = this.createDefaultDays().map((day) => {
          const savedDay = schedule.days.find(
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
        this.timeOff = timeOff;
        this.scheduleLoading.set(false);
        this.timeOffLoading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'The schedule or time off could not be loaded.');
        this.scheduleLoading.set(false);
        this.timeOffLoading.set(false);
      },
    });
  }

  private loadTimeOff(): void {
    if (this.selectedStaffId === null || this.selectedLocationId === null) return;
    this.timeOffLoading.set(true);
    this.timeOffApi
      .staffTimeOffGetAll({
        staffUserId: this.selectedStaffId,
        locationId: this.selectedLocationId,
        fromDate: this.localDate(new Date()),
        toDate: this.dateAfterDays(30),
      })
      .subscribe({
        next: (entries) => {
          this.timeOff = entries;
          this.timeOffLoading.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Time off could not be refreshed.');
          this.timeOffLoading.set(false);
        },
      });
  }

  private validIntervals(): boolean {
    return this.days.every((day) => {
      const sorted = [...day.intervals].sort((a, b) => a.opensAt.localeCompare(b.opensAt));
      return sorted.every(
        (interval, index) =>
          Boolean(interval.opensAt && interval.closesAt && interval.opensAt < interval.closesAt) &&
          (index === 0 || sorted[index - 1].closesAt <= interval.opensAt),
      );
    });
  }

  private selectFirstAvailableService(): void {
    this.selectedServiceId = this.availableServices[0]
      ? Number(this.availableServices[0].serviceId)
      : null;
  }

  private createDefaultDays(): ScheduleDay[] {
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

  private localDate(date: Date): string {
    return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  }

  private dateAfterDays(days: number): string {
    const date = new Date();
    date.setDate(date.getDate() + days);
    return this.localDate(date);
  }
}
