import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable, forkJoin } from 'rxjs';
import { AppointmentResponse } from '../api/models/appointment-response';
import { AvailabilityResponse } from '../api/models/availability-response';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { ServiceResponse } from '../api/models/service-response';
import { StaffResponse } from '../api/models/staff-response';
import { AppointmentsService } from '../api/services/appointments.service';
import { OrganizationsService } from '../api/services/organizations.service';
import { StaffAvailabilityService } from '../api/services/staff-availability.service';
import { StaffService } from '../api/services/staff.service';
import {
  AhNoticeComponent,
  AhSkeletonComponent,
} from '../../../projects/appointmenthub-ui/src/public-api';
import { apiErrorMessage } from '../shared/api-error-message';
import { ToastService } from '../shared/toast.service';
import { ADMIN_PAGE_STYLES } from './admin-page.styles';

type AppointmentAction = 'cancel' | 'complete' | 'no-show';

@Component({
  selector: 'app-appointments',
  imports: [FormsModule, AhNoticeComponent, AhSkeletonComponent],
  template: `
    <header class="page-heading">
      <div>
        <p class="eyebrow">Workspace</p>
        <h1>Appointments</h1>
        <p>Review bookings, manage their status, or create one using live availability.</p>
      </div>
      <button
        class="button button--primary"
        type="button"
        [disabled]="filterDataLoading()"
        (click)="showCreateForm = !showCreateForm"
      >
        {{
          filterDataLoading()
            ? 'Loading options…'
            : showCreateForm
              ? 'Close form'
              : 'New appointment'
        }}
      </button>
    </header>

    @if (message) {
      <ah-notice class="notice" [kind]="messageKind">{{ message }}</ah-notice>
    }

    @if (showCreateForm) {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>Create an appointment</h2>
            <p>Choose an available slot returned by the scheduling API.</p>
          </div>
        </div>
        <form class="stack" (ngSubmit)="createAppointment()">
          <div class="grid">
            <div class="field">
              <label for="booking-location">Location</label>
              <select
                id="booking-location"
                name="bookingLocation"
                [(ngModel)]="bookingForm.locationId"
                (ngModelChange)="resetAvailability()"
                required
              >
                <option [ngValue]="null" disabled>Select a location</option>
                @for (location of organization?.locations ?? []; track location.locationId) {
                  <option [ngValue]="toId(location.locationId)">{{ location.locationName }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label for="booking-service">Service</label>
              <select
                id="booking-service"
                name="bookingService"
                [(ngModel)]="bookingForm.serviceId"
                (ngModelChange)="resetAvailability()"
                required
              >
                <option [ngValue]="null" disabled>Select a service</option>
                @for (service of availableServices; track service.serviceId) {
                  <option [ngValue]="toId(service.serviceId)">{{ service.name }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label for="booking-staff">Team member</label>
              <select
                id="booking-staff"
                name="bookingStaff"
                [(ngModel)]="bookingForm.staffUserId"
                (ngModelChange)="resetAvailability()"
                required
              >
                <option [ngValue]="null" disabled>Select a team member</option>
                @for (member of availableBookingStaff; track member.userId) {
                  <option [ngValue]="toId(member.userId)">{{ member.displayName }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label for="booking-date">Date</label
              ><input
                id="booking-date"
                name="bookingDate"
                type="date"
                [(ngModel)]="bookingForm.date"
                (ngModelChange)="resetAvailability()"
                required
              />
            </div>
          </div>
          <div class="actions">
            <button
              class="button"
              type="button"
              [disabled]="!canCheckAvailability || availabilityLoading()"
              (click)="loadAvailability()"
            >
              Show available times
            </button>
          </div>
          @if (availabilityLoading()) {
            <ah-skeleton variant="content" [rows]="2" label="Checking availability" />
          }
          @if (availability) {
            @if (availability.slots.length) {
              <fieldset class="slot-picker">
                <legend>Available times</legend>
                <div class="slot-list">
                  @for (slot of availability.slots; track slot.startsAt) {
                    <label
                      class="slot-option"
                      [class.slot-option--selected]="bookingForm.startsAt === slot.startsAt"
                    >
                      <input
                        type="radio"
                        name="appointmentSlot"
                        [value]="slot.startsAt"
                        [(ngModel)]="bookingForm.startsAt"
                      />
                      <span>{{ displayTime(slot.startsAt) }} – {{ displayTime(slot.endsAt) }}</span>
                    </label>
                  }
                </div>
              </fieldset>
            } @else {
              <div class="empty">
                No available times for this selection. Try another date, service, or teammate.
              </div>
            }
          }
          <div class="grid">
            <div class="field">
              <label for="customer-name">Customer name</label
              ><input
                id="customer-name"
                name="customerName"
                [(ngModel)]="bookingForm.customerName"
                required
                maxlength="120"
              />
            </div>
            <div class="field">
              <label for="customer-phone">Customer phone</label
              ><input
                id="customer-phone"
                name="customerPhone"
                type="tel"
                [(ngModel)]="bookingForm.customerPhone"
                required
                maxlength="40"
              />
            </div>
            <div class="field">
              <label for="customer-email"
                >Customer email <span class="muted">(optional)</span></label
              ><input
                id="customer-email"
                name="customerEmail"
                type="email"
                [(ngModel)]="bookingForm.customerEmail"
                maxlength="254"
              />
            </div>
            <div class="field">
              <label for="customer-note">Note <span class="muted">(optional)</span></label
              ><textarea
                id="customer-note"
                name="customerNote"
                [(ngModel)]="bookingForm.note"
                maxlength="500"
              ></textarea>
            </div>
          </div>
          <div class="actions">
            <button
              class="button button--primary"
              type="submit"
              [disabled]="saving() || !bookingForm.startsAt"
            >
              Create appointment
            </button>
            <button class="button" type="button" (click)="closeCreateForm()">Cancel</button>
          </div>
        </form>
      </section>
    }

    <section class="card">
      <div class="section-heading">
        <div>
          <h2>Appointment list</h2>
          <p>Filter by date, location, and teammate.</p>
        </div>
        <button
          class="button button--small"
          type="button"
          [disabled]="loading()"
          (click)="loadAppointments()"
        >
          Refresh
        </button>
      </div>
      <form class="filters" (ngSubmit)="applyFilters()">
        <div class="field">
          <label for="filter-from">From</label
          ><input
            id="filter-from"
            name="filterFrom"
            type="date"
            [(ngModel)]="filters.fromDate"
            required
          />
        </div>
        <div class="field">
          <label for="filter-to">To</label
          ><input
            id="filter-to"
            name="filterTo"
            type="date"
            [(ngModel)]="filters.toDate"
            required
          />
        </div>
        <div class="field">
          <label for="filter-location">Location</label>
          <select
            id="filter-location"
            name="filterLocation"
            [(ngModel)]="filters.locationId"
            [disabled]="filterDataLoading()"
          >
            <option [ngValue]="null">All locations</option>
            @for (location of organization?.locations ?? []; track location.locationId) {
              <option [ngValue]="toId(location.locationId)">{{ location.locationName }}</option>
            }
          </select>
        </div>
        <div class="field">
          <label for="filter-staff">Team member</label>
          <select
            id="filter-staff"
            name="filterStaff"
            [(ngModel)]="filters.staffUserId"
            [disabled]="filterDataLoading()"
          >
            <option [ngValue]="null">All team members</option>
            @for (member of staff; track member.userId) {
              <option [ngValue]="toId(member.userId)">{{ member.displayName }}</option>
            }
          </select>
        </div>
        <button class="button button--primary filter-button" type="submit" [disabled]="loading()">
          Apply filters
        </button>
      </form>
      @if (loading()) {
        <ah-skeleton variant="table" [rows]="5" [columns]="7" label="Loading appointments" />
      } @else if (appointments.length) {
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Date & time</th>
                <th>Customer</th>
                <th>Service</th>
                <th>Team member</th>
                <th>Location</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (appointment of appointments; track appointment.appointmentId) {
                <tr>
                  <td>
                    <strong>{{ appointment.date }} · {{ displayTime(appointment.startsAt) }}</strong
                    ><br /><span class="muted">{{ appointment.locationTimeZoneId }}</span>
                  </td>
                  <td>
                    <strong>{{ appointment.customerName }}</strong><br /><span class="muted">{{
                      appointment.customerPhone
                    }}</span>
                  </td>
                  <td>{{ appointment.serviceName }}</td>
                  <td>{{ staffName(appointment.staffUserId) }}</td>
                  <td>{{ locationName(appointment.locationId) }}</td>
                  <td>
                    <span class="badge {{ statusClass(appointment.status) }}">{{
                      appointment.status
                    }}</span>
                  </td>
                  <td>
                    @if (isScheduled(appointment.status)) {
                      <div class="actions action-list">
                        <button
                          class="button button--small"
                          type="button"
                          [disabled]="actionInProgress === toId(appointment.appointmentId)"
                          (click)="updateStatus(appointment, 'complete')"
                        >
                          Complete
                        </button>
                        <button
                          class="button button--small"
                          type="button"
                          [disabled]="actionInProgress === toId(appointment.appointmentId)"
                          (click)="updateStatus(appointment, 'no-show')"
                        >
                          No-show
                        </button>
                        <button
                          class="button button--small button--danger"
                          type="button"
                          [disabled]="actionInProgress === toId(appointment.appointmentId)"
                          (click)="updateStatus(appointment, 'cancel')"
                        >
                          Cancel
                        </button>
                      </div>
                    } @else {
                      <span class="muted">—</span>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      } @else {
        <div class="empty">No appointments match these filters.</div>
      }
    </section>
  `,
  styles: [
    ADMIN_PAGE_STYLES,
    `
      .filters {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr)) auto;
        align-items: end;
        gap: 10px;
        margin-bottom: 18px;
      }
      .filter-button {
        white-space: nowrap;
      }
      .slot-picker {
        display: grid;
        gap: 9px;
        margin: 0;
        padding: 14px;
        border: 1px solid #e2e9e4;
        border-radius: 11px;
      }
      .slot-picker legend {
        padding: 0 6px;
        color: #40514d;
        font-size: 0.8rem;
        font-weight: 750;
      }
      .slot-list {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
      }
      .slot-option {
        display: flex;
        align-items: center;
        gap: 7px;
        padding: 8px 10px;
        border: 1px solid #d6e0da;
        border-radius: 9px;
        color: #40514d;
        font-size: 0.8rem;
        cursor: pointer;
      }
      .slot-option--selected {
        border-color: #39716a;
        background: #eff7f2;
        color: #245550;
      }
      .slot-option input {
        accent-color: #2f6864;
      }
      .action-list {
        min-width: 190px;
      }
      @media (max-width: 1000px) {
        .filters {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }
      }
      @media (max-width: 600px) {
        .filters {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class AppointmentsComponent implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly appointmentsApi = inject(AppointmentsService);
  private readonly organizationsApi = inject(OrganizationsService);
  private readonly staffApi = inject(StaffService);
  private readonly availabilityApi = inject(StaffAvailabilityService);

  organization: CurrentOrganizationResponse | null = null;
  staff: StaffResponse[] = [];
  services: ServiceResponse[] = [];
  appointments: AppointmentResponse[] = [];
  availability: AvailabilityResponse | null = null;
  loading = signal(true);
  filterDataLoading = signal(true);
  availabilityLoading = signal(false);
  saving = signal(false);
  showCreateForm = false;
  actionInProgress: number | null = null;
  filters = {
    fromDate: this.localDate(new Date()),
    toDate: this.localDate(new Date()),
    locationId: null as number | null,
    staffUserId: null as number | null,
  };
  bookingForm = {
    locationId: null as number | null,
    serviceId: null as number | null,
    staffUserId: null as number | null,
    date: this.localDate(new Date()),
    startsAt: '',
    customerName: '',
    customerPhone: '',
    customerEmail: '',
    note: '',
  };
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

  get availableServices(): ServiceResponse[] {
    return this.services.filter(
      (service) =>
        service.isActive &&
        service.locations.some(
          (offer) => offer.isActive && Number(offer.locationId) === this.bookingForm.locationId,
        ),
    );
  }

  get availableBookingStaff(): StaffResponse[] {
    return this.staff.filter(
      (member) =>
        member.isActive &&
        member.locations.some(
          (location) =>
            location.isActive && Number(location.locationId) === this.bookingForm.locationId,
        ),
    );
  }

  get canCheckAvailability(): boolean {
    return (
      this.bookingForm.locationId !== null &&
      this.bookingForm.serviceId !== null &&
      this.bookingForm.staffUserId !== null &&
      Boolean(this.bookingForm.date)
    );
  }

  ngOnInit(): void {
    this.loadAppointments();
    forkJoin({
      organization: this.organizationsApi.organizationsGetCurrent(),
      staff: this.staffApi.staffGetAll(),
      services: this.organizationsApi.organizationsGetServices(),
    }).subscribe({
      next: ({ organization, staff, services }) => {
        this.organization = organization;
        this.staff = staff;
        this.services = services;
        this.filters.locationId = null;
        this.filterDataLoading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Appointment filters could not be loaded.');
        this.filterDataLoading.set(false);
      },
    });
  }

  toId(id: number | string): number {
    return Number(id);
  }

  applyFilters(): void {
    if (this.filters.toDate < this.filters.fromDate) {
      this.errorMessage = 'The end date must be on or after the start date.';
      return;
    }
    this.errorMessage = '';
    this.loadAppointments();
  }

  loadAppointments(): void {
    if (this.filters.toDate < this.filters.fromDate) {
      this.errorMessage = 'The end date must be on or after the start date.';
      this.loading.set(false);
      return;
    }
    this.loading.set(true);
    this.appointmentsApi
      .appointmentsGetAll({
        fromDate: this.filters.fromDate,
        toDate: this.filters.toDate,
        locationId: this.filters.locationId ?? undefined,
        staffUserId: this.filters.staffUserId ?? undefined,
      })
      .subscribe({
        next: (appointments) => {
          this.appointments = appointments;
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Appointments could not be loaded.');
          this.loading.set(false);
        },
      });
  }

  resetAvailability(): void {
    this.availability = null;
    this.bookingForm.startsAt = '';
    if (
      this.bookingForm.serviceId !== null &&
      !this.availableServices.some(
        (service) => Number(service.serviceId) === this.bookingForm.serviceId,
      )
    ) {
      this.bookingForm.serviceId = null;
    }
    if (
      this.bookingForm.staffUserId !== null &&
      !this.availableBookingStaff.some(
        (member) => Number(member.userId) === this.bookingForm.staffUserId,
      )
    ) {
      this.bookingForm.staffUserId = null;
    }
  }

  loadAvailability(): void {
    const { staffUserId, locationId, serviceId } = this.bookingForm;
    if (staffUserId === null || locationId === null || serviceId === null || !this.bookingForm.date)
      return;
    this.availability = null;
    this.availabilityLoading.set(true);
    this.errorMessage = '';
    this.availabilityApi
      .staffAvailabilityGet({
        staffUserId,
        locationId,
        serviceId,
        date: this.bookingForm.date,
        slotIntervalMinutes: 30,
      })
      .subscribe({
        next: (availability) => {
          this.availability = availability;
          this.availabilityLoading.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(
            error,
            'Available appointment times could not be loaded.',
          );
          this.availabilityLoading.set(false);
        },
      });
  }

  createAppointment(): void {
    const { locationId, serviceId, staffUserId } = this.bookingForm;
    if (
      this.saving() ||
      locationId === null ||
      serviceId === null ||
      staffUserId === null ||
      !this.bookingForm.date ||
      !this.bookingForm.startsAt
    ) {
      this.errorMessage = 'Select a location, service, teammate, date, and available time.';
      return;
    }
    if (!this.availability?.slots.some((slot) => slot.startsAt === this.bookingForm.startsAt)) {
      this.errorMessage = 'Select an appointment time from the availability results.';
      return;
    }
    const customerName = this.bookingForm.customerName.trim();
    const customerPhone = this.bookingForm.customerPhone.trim();
    const customerEmail = this.bookingForm.customerEmail.trim();
    if (!customerName || !customerPhone) {
      this.errorMessage = 'Enter the customer name and phone number.';
      return;
    }
    this.saving.set(true);
    this.errorMessage = '';
    this.appointmentsApi
      .appointmentsCreate({
        body: {
          locationId,
          serviceId,
          staffUserId,
          date: this.bookingForm.date,
          startsAt: this.bookingForm.startsAt,
          customerName,
          customerPhone,
          customerEmail: customerEmail || null,
          note: this.bookingForm.note.trim() || null,
        },
      })
      .subscribe({
        next: () => {
          this.message = 'Appointment created.';
          this.messageKind = 'success';
          this.saving.set(false);
          this.closeCreateForm();
          this.loadAppointments();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The appointment could not be created.');
          this.saving.set(false);
        },
      });
  }

  updateStatus(appointment: AppointmentResponse, action: AppointmentAction): void {
    if (
      action === 'cancel' &&
      !window.confirm(`Cancel the appointment for ${appointment.customerName}?`)
    )
      return;
    const appointmentId = Number(appointment.appointmentId);
    this.actionInProgress = appointmentId;
    this.errorMessage = '';
    let request: Observable<void>;
    switch (action) {
      case 'cancel':
        request = this.appointmentsApi.appointmentsCancel({ appointmentId });
        break;
      case 'complete':
        request = this.appointmentsApi.appointmentsComplete({ appointmentId });
        break;
      case 'no-show':
        request = this.appointmentsApi.appointmentsMarkNoShow({ appointmentId });
        break;
    }
    request.subscribe({
      next: () => {
        this.message =
          action === 'no-show'
            ? 'Appointment marked as no-show.'
            : `Appointment ${action === 'cancel' ? 'cancelled' : 'completed'}.`;
        this.messageKind = 'success';
        this.actionInProgress = null;
        this.loadAppointments();
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'The appointment status could not be updated.');
        this.actionInProgress = null;
      },
    });
  }

  closeCreateForm(): void {
    this.showCreateForm = false;
    this.availability = null;
    this.bookingForm = {
      locationId: null,
      serviceId: null,
      staffUserId: null,
      date: this.localDate(new Date()),
      startsAt: '',
      customerName: '',
      customerPhone: '',
      customerEmail: '',
      note: '',
    };
  }

  staffName(id: number | string): string {
    return this.staff.find((member) => Number(member.userId) === Number(id))?.displayName ?? '—';
  }

  locationName(id: number | string): string {
    return (
      this.organization?.locations.find((location) => Number(location.locationId) === Number(id))
        ?.locationName ?? '—'
    );
  }

  displayTime(value: string): string {
    return value.slice(0, 5);
  }

  isScheduled(status: string): boolean {
    return status.toLowerCase() === 'scheduled';
  }

  statusClass(status: string): string {
    return `badge--${status.toLowerCase()}`;
  }

  private localDate(date: Date): string {
    return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  }
}
