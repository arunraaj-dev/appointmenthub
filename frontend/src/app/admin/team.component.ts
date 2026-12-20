import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { StaffResponse } from '../api/models/staff-response';
import { OrganizationsService } from '../api/services/organizations.service';
import { StaffService } from '../api/services/staff.service';
import {
  AhNoticeComponent,
  AhSkeletonComponent,
} from '../../../projects/appointmenthub-ui/src/public-api';
import { apiErrorMessage } from '../shared/api-error-message';
import { ToastService } from '../shared/toast.service';
import { ADMIN_PAGE_STYLES } from './admin-page.styles';

@Component({
  selector: 'app-team',
  imports: [FormsModule, AhNoticeComponent, AhSkeletonComponent],
  template: `
    <header class="page-heading">
      <div>
        <p class="eyebrow">Workspace management</p>
        <h1>Team</h1>
        <p>Invite people to your workspace and choose which locations they can access.</p>
      </div>
      <div class="actions">
        <button
          class="button button--small"
          type="button"
          [disabled]="loading()"
          (click)="refresh()"
        >
          Refresh
        </button>
        <button
          class="button button--primary"
          type="button"
          (click)="showInviteForm = !showInviteForm"
        >
          {{ showInviteForm ? 'Close form' : 'Invite a teammate' }}
        </button>
      </div>
    </header>

    @if (message) {
      <ah-notice class="notice" [kind]="messageKind">{{ message }}</ah-notice>
    }

    @if (showInviteForm) {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>Send an invitation</h2>
            <p>The invited teammate will receive a link to create their account.</p>
          </div>
        </div>
        <form class="stack" (ngSubmit)="invite()">
          <div class="grid">
            <div class="field">
              <label for="invite-name">Name</label
              ><input
                id="invite-name"
                name="displayName"
                [(ngModel)]="inviteForm.displayName"
                required
                maxlength="120"
              />
            </div>
            <div class="field">
              <label for="invite-email">Email</label
              ><input
                id="invite-email"
                name="email"
                type="email"
                [(ngModel)]="inviteForm.email"
                required
                maxlength="254"
              />
            </div>
            <div class="field">
              <label for="invite-role">Role</label>
              <select id="invite-role" name="roleCode" [(ngModel)]="inviteForm.roleCode">
                <option value="Staff">Staff</option>
                <option value="Admin">Admin</option>
              </select>
            </div>
          </div>
          @if (locationsLoading()) {
            <ah-skeleton variant="content" [rows]="2" label="Loading locations" />
          } @else if (organization?.locations?.length) {
            <fieldset>
              <legend>Location access</legend>
              <p class="muted">
                Choose the locations this teammate can work at. You can update access later.
              </p>
              <div class="checkbox-list">
                @for (location of organization?.locations ?? []; track location.locationId) {
                  <label class="checkbox-row">
                    <input
                      type="checkbox"
                      [checked]="inviteLocationIds.includes(toId(location.locationId))"
                      (change)="toggleInviteLocation($event, toId(location.locationId))"
                    />
                    <span>{{ location.locationName }}</span>
                  </label>
                }
              </div>
            </fieldset>
          }
          <div class="actions">
            <button class="button button--primary" type="submit" [disabled]="saving()">
              Send invitation
            </button>
            <button class="button" type="button" (click)="showInviteForm = false">Cancel</button>
          </div>
        </form>
      </section>
    }

    @if (loading()) {
      <section class="card">
        <ah-skeleton variant="table" [rows]="5" [columns]="5" label="Loading team members" />
      </section>
    } @else if (staff.length) {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>Team members</h2>
            <p>{{ staff.length }} member{{ staff.length === 1 ? '' : 's' }} in your workspace.</p>
          </div>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Member</th>
                <th>Role</th>
                <th>Status</th>
                <th>Locations</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (member of staff; track member.userId) {
                <tr>
                  <td>
                    <strong>{{ member.displayName }}</strong><br /><span class="muted">{{
                      member.email
                    }}</span>
                  </td>
                  <td>{{ member.roleCode }}</td>
                  <td>
                    <span
                      class="badge {{ member.isActive ? 'badge--active' : 'badge--inactive' }}"
                      >{{ member.isActive ? 'Active' : 'Inactive' }}</span
                    >
                  </td>
                  <td>{{ activeLocationNames(member).join(', ') || 'None assigned' }}</td>
                  <td>
                    <div class="actions">
                      <button
                        class="button button--small"
                        type="button"
                        [disabled]="!member.isActive"
                        (click)="manageLocations(member)"
                      >
                        Locations
                      </button>
                      @if (member.isActive) {
                        <button
                          class="button button--small button--danger"
                          type="button"
                          (click)="deactivate(member)"
                        >
                          Deactivate
                        </button>
                      }
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    } @else {
      <section class="card empty">
        No team members yet. Invite someone to help manage appointments.
      </section>
    }

    @if (locationEditorMember) {
      <div class="dialog-backdrop" (click)="closeLocationEditor($event)">
        <section
          class="dialog card"
          role="dialog"
          aria-modal="true"
          aria-labelledby="location-editor-title"
        >
          <div class="section-heading">
            <div>
              <h2 id="location-editor-title">Location access</h2>
              <p>{{ locationEditorMember.displayName }}</p>
            </div>
            <button
              class="button button--small"
              type="button"
              (click)="locationEditorMember = null"
            >
              Close
            </button>
          </div>
          @if (locationsLoading()) {
            <ah-skeleton variant="content" [rows]="2" label="Loading location access" />
          } @else if (organization?.locations?.length) {
            <div class="checkbox-list">
              @for (location of organization?.locations ?? []; track location.locationId) {
                <label class="checkbox-row">
                  <input
                    type="checkbox"
                    [checked]="assignedLocationIds.includes(toId(location.locationId))"
                    (change)="toggleAssignedLocation($event, toId(location.locationId))"
                  />
                  <span>{{ location.locationName }}</span>
                </label>
              }
            </div>
          } @else {
            <p class="muted">Create a location before assigning team access.</p>
          }
          <div class="actions dialog-actions">
            <button
              class="button button--primary"
              type="button"
              [disabled]="saving()"
              (click)="saveLocations()"
            >
              Save access
            </button>
            <button class="button" type="button" (click)="locationEditorMember = null">
              Cancel
            </button>
          </div>
        </section>
      </div>
    }
  `,
  styles: [
    ADMIN_PAGE_STYLES,
    `
      fieldset {
        display: grid;
        gap: 9px;
        margin: 0;
        padding: 14px;
        border: 1px solid #e2e9e4;
        border-radius: 11px;
      }
      legend {
        padding: 0 6px;
        color: #40514d;
        font-size: 0.8rem;
        font-weight: 750;
      }
      fieldset .muted {
        margin: 0;
        font-size: 0.78rem;
      }
      .checkbox-list {
        display: grid;
        gap: 8px;
      }
      .checkbox-row {
        display: flex;
        align-items: center;
        gap: 9px;
        min-height: 36px;
        color: #40514d;
        font-size: 0.84rem;
        cursor: pointer;
      }
      .checkbox-row input {
        flex: 0 0 auto;
      }
      .dialog-backdrop {
        position: fixed;
        z-index: 20;
        inset: 0;
        display: grid;
        place-items: center;
        padding: 18px;
        background: rgb(18 32 28 / 45%);
      }
      .dialog {
        width: min(100%, 480px);
        max-height: 85vh;
        overflow: auto;
      }
      .dialog-actions {
        margin-top: 18px;
      }
      @media (max-width: 650px) {
        td .actions {
          align-items: flex-start;
          flex-direction: column;
        }
      }
    `,
  ],
})
export class TeamComponent implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly organizationsApi = inject(OrganizationsService);
  private readonly staffApi = inject(StaffService);

  organization: CurrentOrganizationResponse | null = null;
  staff: StaffResponse[] = [];
  loading = signal(true);
  locationsLoading = signal(true);
  saving = signal(false);
  showInviteForm = false;
  inviteLocationIds: number[] = [];
  assignedLocationIds: number[] = [];
  locationEditorMember: StaffResponse | null = null;
  inviteForm = { displayName: '', email: '', roleCode: 'Staff' };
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

  ngOnInit(): void {
    this.load();
  }

  refresh(): void {
    this.errorMessage = '';
    this.load();
  }

  toId(id: number | string): number {
    return Number(id);
  }

  activeLocationNames(member: StaffResponse): string[] {
    return member.locations
      .filter((location) => location.isActive)
      .map((location) => location.locationName);
  }

  toggleInviteLocation(event: Event, locationId: number): void {
    this.inviteLocationIds = this.toggleId(this.inviteLocationIds, event, locationId);
  }

  toggleAssignedLocation(event: Event, locationId: number): void {
    this.assignedLocationIds = this.toggleId(this.assignedLocationIds, event, locationId);
  }

  manageLocations(member: StaffResponse): void {
    this.locationEditorMember = member;
    this.assignedLocationIds = member.locations
      .filter((location) => location.isActive)
      .map((location) => Number(location.locationId));
  }

  closeLocationEditor(event: Event): void {
    if (event.target === event.currentTarget) this.locationEditorMember = null;
  }

  invite(): void {
    if (this.saving()) return;
    const displayName = this.inviteForm.displayName.trim();
    const email = this.inviteForm.email.trim();
    if (!displayName || !email || !['Staff', 'Admin'].includes(this.inviteForm.roleCode)) {
      this.errorMessage = 'Enter a name and valid email address, then choose a supported role.';
      return;
    }
    this.saving.set(true);
    this.errorMessage = '';
    this.message = '';
    this.staffApi
      .staffInvite({
        body: {
          displayName,
          email,
          roleCode: this.inviteForm.roleCode,
          locationIds: this.inviteLocationIds,
        },
      })
      .subscribe({
        next: () => {
          this.message =
            'Invitation sent. The API does not expose pending invitations in the team list.';
          this.messageKind = 'success';
          this.inviteForm = { displayName: '', email: '', roleCode: 'Staff' };
          this.inviteLocationIds = [];
          this.showInviteForm = false;
          this.saving.set(false);
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The invitation could not be sent.');
          this.saving.set(false);
        },
      });
  }

  saveLocations(): void {
    if (!this.locationEditorMember || this.saving()) return;
    this.saving.set(true);
    this.errorMessage = '';
    this.staffApi
      .staffReplaceLocations({
        staffUserId: Number(this.locationEditorMember.userId),
        body: { locationIds: this.assignedLocationIds },
      })
      .subscribe({
        next: () => {
          this.message = 'Location access updated.';
          this.messageKind = 'success';
          this.locationEditorMember = null;
          this.saving.set(false);
          this.load();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'Location access could not be updated.');
          this.saving.set(false);
        },
      });
  }

  deactivate(member: StaffResponse): void {
    if (!window.confirm(`Deactivate ${member.displayName}?`)) return;
    this.errorMessage = '';
    this.staffApi.staffDeactivate({ staffUserId: Number(member.userId) }).subscribe({
      next: () => {
        this.message = `${member.displayName} was deactivated.`;
        this.messageKind = 'success';
        this.load();
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'The team member could not be deactivated.');
      },
    });
  }

  private toggleId(ids: number[], event: Event, id: number): number[] {
    const checked = event.target instanceof HTMLInputElement && event.target.checked;
    return checked ? [...new Set([...ids, id])] : ids.filter((value) => value !== id);
  }

  private load(): void {
    this.loading.set(true);
    this.locationsLoading.set(true);
    this.organizationsApi.organizationsGetCurrent().subscribe({
      next: (organization) => {
        this.organization = organization;
        this.locationsLoading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Workspace locations could not be loaded.');
        this.locationsLoading.set(false);
      },
    });
    this.staffApi.staffGetAll().subscribe({
      next: (staff) => {
        this.staff = staff;
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Team members could not be loaded.');
        this.loading.set(false);
      },
    });
  }
}
