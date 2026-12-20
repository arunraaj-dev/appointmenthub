import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { AppointmentResponse } from '../api/models/appointment-response';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { AppointmentsService } from '../api/services/appointments.service';
import { OrganizationsService } from '../api/services/organizations.service';
import { AuthService } from '../auth/auth.service';
import { AhSkeletonComponent } from '../../../projects/appointmenthub-ui/src/public-api';
import { apiErrorMessage } from '../shared/api-error-message';
import { ToastService } from '../shared/toast.service';
import { ADMIN_PAGE_STYLES } from './admin-page.styles';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, AhSkeletonComponent],
  template: `
    <header class="page-heading">
      <div>
        <p class="eyebrow">Workspace overview</p>
        <h1>Good to see you</h1>
        <p>
          {{
            canManageAppointments
              ? 'Here’s what’s happening with your appointments today.'
              : 'View workspace information available to your role.'
          }}
        </p>
      </div>
      @if (canManageAppointments) {
        <a class="button button--primary" routerLink="/app/appointments">Manage appointments</a>
      }
    </header>

    @if (loading()) {
      <div class="dashboard-loading">
        <ah-skeleton
          variant="cards"
          [rows]="canManageAppointments ? 3 : 2"
          label="Loading workspace summary"
        />
        @if (canManageAppointments) {
          <section class="card">
            <ah-skeleton
              variant="table"
              [rows]="4"
              [columns]="5"
              label="Loading today’s appointments"
            />
          </section>
        }
      </div>
    } @else if (organization) {
      <div class="stat-grid">
        @if (canManageAppointments) {
          <article class="stat">
            <span>Appointments today</span>
            <strong>{{ appointments.length }}</strong>
          </article>
        }
        <article class="stat">
          <span>Active locations</span>
          <strong>{{ organization.locations.length }}</strong>
        </article>
        <article class="stat">
          <span>Workspace</span>
          <strong class="workspace-name">{{ organization.organizationName }}</strong>
        </article>
      </div>

      @if (canManageAppointments) {
        <section class="card">
          <div class="section-heading">
            <div>
              <h2>Today’s appointments</h2>
              <p>{{ todayLabel }}</p>
            </div>
            <a class="button button--small" routerLink="/app/appointments">View all</a>
          </div>
          @if (appointments.length) {
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Time</th>
                    <th>Customer</th>
                    <th>Service</th>
                    <th>Location</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody>
                  @for (appointment of appointments; track appointment.appointmentId) {
                    <tr>
                      <td>
                        <strong>{{ appointment.startsAt }}</strong>
                      </td>
                      <td>{{ appointment.customerName }}</td>
                      <td>{{ appointment.serviceName }}</td>
                      <td>{{ locationName(appointment.locationId) }}</td>
                      <td>
                        <span class="badge {{ statusClass(appointment.status) }}">{{
                          appointment.status
                        }}</span>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          } @else {
            <div class="empty">No appointments are scheduled for today.</div>
          }
        </section>
      }

      @if (canManageAppointments) {
        <section class="quick-links">
          <a class="card quick-link" routerLink="/app/locations"
            ><strong>Set up locations</strong><span>Manage addresses and business hours →</span></a
          >
          <a class="card quick-link" routerLink="/app/services"
            ><strong>Manage services</strong
            ><span>Configure services and location offers →</span></a
          >
          <a class="card quick-link" routerLink="/app/team"
            ><strong>Invite your team</strong><span>Manage members and location access →</span></a
          >
        </section>
      } @else {
        <section class="card">
          <h2>Staff access</h2>
          <p>
            Your current role can view workspace and location information. Appointment, service,
            team, and schedule tools require Owner or Admin access.
          </p>
          <a class="button button--primary" routerLink="/app/locations">View locations</a>
        </section>
      }
    }
  `,
  styles: [
    ADMIN_PAGE_STYLES,
    `
      .workspace-name {
        overflow-wrap: anywhere;
        font-size: 1rem;
        line-height: 1.3;
      }
      .dashboard-loading {
        display: grid;
        gap: 16px;
      }
      .quick-links {
        display: grid;
        grid-template-columns: repeat(3, minmax(0, 1fr));
        gap: 13px;
        margin-top: 16px;
      }
      .quick-link {
        display: grid;
        gap: 7px;
        color: inherit;
        text-decoration: none;
      }
      .quick-link strong {
        font-size: 0.9rem;
      }
      .quick-link span {
        color: #71807d;
        font-size: 0.76rem;
        line-height: 1.5;
      }
      .quick-link:hover {
        border-color: #b9d1c5;
      }
      @media (max-width: 720px) {
        .quick-links {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class DashboardComponent implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly organizations = inject(OrganizationsService);
  private readonly appointmentsApi = inject(AppointmentsService);
  private readonly auth = inject(AuthService);

  organization: CurrentOrganizationResponse | null = null;
  appointments: AppointmentResponse[] = [];
  loading = signal(true);
  private currentErrorMessage = '';
  get errorMessage(): string {
    return this.currentErrorMessage;
  }
  set errorMessage(message: string) {
    this.currentErrorMessage = message;
    if (message) this.toast.showError(message, 'Could not load your workspace');
    else this.toast.dismiss();
  }
  readonly today = this.toLocalDate(new Date());
  readonly todayLabel = new Intl.DateTimeFormat(undefined, {
    weekday: 'long',
    month: 'long',
    day: 'numeric',
  }).format(new Date());

  get canManageAppointments(): boolean {
    const roleCode = this.auth.session()?.roleCode;
    return roleCode === 'Owner' || roleCode === 'Admin';
  }

  ngOnInit(): void {
    if (!this.canManageAppointments) {
      this.organizations.organizationsGetCurrent().subscribe({
        next: (organization) => {
          this.organization = organization;
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Please try again.');
          this.loading.set(false);
        },
      });
      return;
    }

    forkJoin({
      organization: this.organizations.organizationsGetCurrent(),
      appointments: this.appointmentsApi.appointmentsGetAll({
        fromDate: this.today,
        toDate: this.today,
      }),
    }).subscribe({
      next: ({ organization, appointments }) => {
        this.organization = organization;
        this.appointments = appointments;
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Please try again.');
        this.loading.set(false);
      },
    });
  }

  locationName(locationId: number | string): string {
    return (
      this.organization?.locations.find(
        (location) => Number(location.locationId) === Number(locationId),
      )?.locationName ?? '—'
    );
  }

  statusClass(status: string): string {
    return `badge--${status.toLowerCase()}`;
  }

  private toLocalDate(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}
