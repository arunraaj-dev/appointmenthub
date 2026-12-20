import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { CurrentOrganizationResponse } from '../api/models/current-organization-response';
import { ServiceResponse } from '../api/models/service-response';
import { OrganizationsService } from '../api/services/organizations.service';
import {
  AhNoticeComponent,
  AhSkeletonComponent,
} from '../../../projects/appointmenthub-ui/src/public-api';
import { apiErrorMessage } from '../shared/api-error-message';
import { ToastService } from '../shared/toast.service';
import { ADMIN_PAGE_STYLES } from './admin-page.styles';

@Component({
  selector: 'app-services',
  imports: [FormsModule, AhNoticeComponent, AhSkeletonComponent],
  template: `
    <header class="page-heading">
      <div>
        <p class="eyebrow">Workspace setup</p>
        <h1>Services</h1>
        <p>Create services, then set the price and duration offered at each location.</p>
      </div>
      <button class="button button--primary" type="button" (click)="openNewService()">
        {{ serviceFormOpen && editingServiceId === null ? 'Close form' : 'Add service' }}
      </button>
    </header>

    @if (message) {
      <ah-notice class="notice" [kind]="messageKind">{{ message }}</ah-notice>
    }

    @if (serviceFormOpen) {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>{{ editingServiceId === null ? 'Create a service' : 'Edit service' }}</h2>
            <p>Set the service name and optional description.</p>
          </div>
        </div>
        <form class="stack" (ngSubmit)="saveService()">
          <div class="grid">
            <div class="field">
              <label for="service-name">Service name</label
              ><input
                id="service-name"
                name="serviceName"
                [(ngModel)]="serviceForm.name"
                required
                maxlength="120"
              />
            </div>
            <div class="field">
              <label for="service-description">Description</label
              ><textarea
                id="service-description"
                name="serviceDescription"
                [(ngModel)]="serviceForm.description"
                maxlength="500"
              ></textarea>
            </div>
          </div>
          <div class="actions">
            <button class="button button--primary" type="submit" [disabled]="saving()">
              {{ editingServiceId === null ? 'Create service' : 'Save changes' }}
            </button>
            <button class="button" type="button" (click)="closeServiceForm()">Cancel</button>
          </div>
        </form>
      </section>
    }

    @if (offerFormOpen) {
      <section class="card">
        <div class="section-heading">
          <div>
            <h2>Location offer</h2>
            <p>
              Configure {{ serviceName(offerForm.serviceId) }} at a location. Price is in
              {{ organization?.baseCurrencyCode ?? 'your workspace currency' }}.
            </p>
          </div>
          <button class="button button--small" type="button" (click)="offerFormOpen = false">
            Close
          </button>
        </div>
        @if (organization?.locations?.length) {
          <form class="stack" (ngSubmit)="saveOffer()">
            <div class="grid">
              <div class="field">
                <label for="offer-location">Location</label>
                <select
                  id="offer-location"
                  name="offerLocation"
                  [(ngModel)]="offerForm.locationId"
                  required
                >
                  <option [ngValue]="null" disabled>Select a location</option>
                  @for (location of organization?.locations ?? []; track location.locationId) {
                    <option [ngValue]="toId(location.locationId)">
                      {{ location.locationName }}
                    </option>
                  }
                </select>
              </div>
              <div class="field">
                <label for="offer-duration">Duration (minutes)</label
                ><input
                  id="offer-duration"
                  name="offerDuration"
                  type="number"
                  min="1"
                  step="1"
                  [(ngModel)]="offerForm.durationMinutes"
                  required
                />
              </div>
              <div class="field">
                <label for="offer-price">Price ({{ organization?.baseCurrencyCode }})</label
                ><input
                  id="offer-price"
                  name="offerPrice"
                  type="number"
                  min="0"
                  step="0.01"
                  [(ngModel)]="offerForm.price"
                  required
                />
              </div>
            </div>
            <div class="actions">
              <button
                class="button button--primary"
                type="submit"
                [disabled]="saving() || offerForm.serviceId === null"
              >
                Save location offer
              </button>
            </div>
          </form>
        } @else {
          <p class="muted">Add a location before configuring service offers.</p>
        }
      </section>
    }

    @if (loading()) {
      <ah-skeleton variant="cards" [rows]="3" label="Loading services" />
    } @else if (services.length) {
      <section class="service-list">
        @for (service of services; track service.serviceId) {
          <article class="card service-card">
            <div class="row service-title">
              <div>
                <div class="inline-list">
                  <h2>{{ service.name }}</h2>
                  <span
                    class="badge {{ service.isActive ? 'badge--active' : 'badge--inactive' }}"
                    >{{ service.isActive ? 'Active' : 'Inactive' }}</span
                  >
                </div>
                <p class="muted">{{ service.description || 'No description' }}</p>
              </div>
              <div class="actions">
                <button class="button button--small" type="button" (click)="editService(service)">
                  Edit
                </button>
                <button class="button button--small" type="button" (click)="openOffer(service)">
                  Add offer
                </button>
                @if (service.isActive) {
                  <button
                    class="button button--small button--danger"
                    type="button"
                    (click)="deactivateService(service)"
                  >
                    Deactivate
                  </button>
                }
              </div>
            </div>
            <hr class="divider" />
            @if (service.locations.length) {
              <div class="offer-list">
                @for (offer of service.locations; track offer.locationId) {
                  <div class="offer-row">
                    <div>
                      <strong>{{ offer.locationName }}</strong><span
                        >{{ offer.durationMinutes }} min · {{ organization?.baseCurrencyCode }}
                        {{ offer.price }}</span
                      >
                    </div>
                    <div class="actions">
                      <span
                        class="badge {{ offer.isActive ? 'badge--active' : 'badge--inactive' }}"
                        >{{ offer.isActive ? 'Available' : 'Inactive' }}</span
                      >
                      <button
                        class="button button--small"
                        type="button"
                        (click)="editOffer(service, offer.locationId)"
                      >
                        Edit offer
                      </button>
                      @if (offer.isActive) {
                        <button
                          class="button button--small button--danger"
                          type="button"
                          (click)="deactivateOffer(service, offer.locationId)"
                        >
                          Remove
                        </button>
                      }
                    </div>
                  </div>
                }
              </div>
            } @else {
              <p class="muted">
                No location offers yet. Add an offer before making this service bookable.
              </p>
            }
          </article>
        }
      </section>
    } @else {
      <section class="card empty">
        No services yet. Create a service, then add a location offer.
      </section>
    }
  `,
  styles: [
    ADMIN_PAGE_STYLES,
    `
      .service-list {
        display: grid;
        gap: 14px;
      }
      .service-card h2 {
        margin: 0;
        font-size: 1rem;
      }
      .service-title .muted {
        margin-top: 5px;
      }
      .offer-list {
        display: grid;
        gap: 10px;
      }
      .offer-row {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
      }
      .offer-row > div:first-child strong,
      .offer-row > div:first-child span {
        display: block;
      }
      .offer-row > div:first-child strong {
        font-size: 0.82rem;
      }
      .offer-row > div:first-child span {
        margin-top: 4px;
        color: #71807d;
        font-size: 0.76rem;
      }
      @media (max-width: 680px) {
        .service-title,
        .offer-row {
          align-items: flex-start;
          flex-direction: column;
        }
      }
    `,
  ],
})
export class ServicesComponent implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly organizationsApi = inject(OrganizationsService);

  organization: CurrentOrganizationResponse | null = null;
  services: ServiceResponse[] = [];
  loading = signal(true);
  saving = signal(false);
  serviceFormOpen = false;
  offerFormOpen = false;
  editingServiceId: number | null = null;
  editingServiceActive = true;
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
  serviceForm = { name: '', description: '' };
  offerForm: {
    serviceId: number | null;
    locationId: number | null;
    price: number;
    durationMinutes: number;
  } = { serviceId: null, locationId: null, price: 0, durationMinutes: 30 };

  ngOnInit(): void {
    this.load();
  }

  toId(id: number | string): number {
    return Number(id);
  }

  openNewService(): void {
    if (this.serviceFormOpen && this.editingServiceId === null) {
      this.closeServiceForm();
      return;
    }
    this.errorMessage = '';
    this.serviceForm = { name: '', description: '' };
    this.editingServiceId = null;
    this.editingServiceActive = true;
    this.serviceFormOpen = true;
    this.offerFormOpen = false;
  }

  editService(service: ServiceResponse): void {
    this.errorMessage = '';
    this.serviceForm = { name: service.name, description: service.description ?? '' };
    this.editingServiceId = Number(service.serviceId);
    this.editingServiceActive = service.isActive;
    this.serviceFormOpen = true;
    this.offerFormOpen = false;
  }

  closeServiceForm(): void {
    this.serviceFormOpen = false;
    this.editingServiceId = null;
    this.editingServiceActive = true;
    this.serviceForm = { name: '', description: '' };
  }

  openOffer(service: ServiceResponse): void {
    this.editOffer(service, service.locations[0]?.locationId ?? null);
  }

  editOffer(service: ServiceResponse, locationId: number | string | null): void {
    const existing = service.locations.find(
      (offer) => Number(offer.locationId) === Number(locationId),
    );
    this.offerForm = {
      serviceId: Number(service.serviceId),
      locationId: locationId === null ? null : Number(locationId),
      price: existing ? Number(existing.price) : 0,
      durationMinutes: existing ? Number(existing.durationMinutes) : 30,
    };
    this.serviceFormOpen = false;
    this.offerFormOpen = true;
    this.errorMessage = '';
  }

  serviceName(serviceId: number | null): string {
    return (
      this.services.find((service) => Number(service.serviceId) === serviceId)?.name ??
      'the selected service'
    );
  }

  saveService(): void {
    if (this.saving()) return;
    const name = this.serviceForm.name.trim();
    if (!name) {
      this.errorMessage = 'Enter a service name.';
      return;
    }
    this.saving.set(true);
    this.errorMessage = '';
    this.message = '';
    const body = { name, description: this.serviceForm.description.trim() || null };
    if (this.editingServiceId === null) {
      this.organizationsApi.organizationsCreateService({ body }).subscribe({
        next: (created) => {
          this.offerForm.serviceId = Number(created.serviceId);
          this.finishServiceSave('Service created. Add a location offer to make it bookable.');
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The service could not be saved.');
          this.saving.set(false);
        },
      });
      return;
    }

    this.organizationsApi
      .organizationsUpdateService({
        serviceId: this.editingServiceId,
        body: { ...body, isActive: this.editingServiceActive },
      })
      .subscribe({
        next: () => {
          this.finishServiceSave('Service updated.');
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The service could not be saved.');
          this.saving.set(false);
        },
      });
  }

  private finishServiceSave(message: string): void {
    this.message = message;
    this.messageKind = 'success';
    this.closeServiceForm();
    this.saving.set(false);
    this.load();
  }

  saveOffer(): void {
    if (this.saving() || this.offerForm.serviceId === null || this.offerForm.locationId === null)
      return;
    if (
      !Number.isInteger(this.offerForm.durationMinutes) ||
      this.offerForm.durationMinutes < 1 ||
      !Number.isFinite(this.offerForm.price) ||
      this.offerForm.price < 0
    ) {
      this.errorMessage =
        'Enter a whole-number duration greater than zero and a valid non-negative price.';
      return;
    }
    this.saving.set(true);
    this.errorMessage = '';
    this.message = '';
    this.organizationsApi
      .organizationsSetServiceLocationOffer({
        serviceId: this.offerForm.serviceId,
        locationId: this.offerForm.locationId,
        body: {
          durationMinutes: this.offerForm.durationMinutes,
          price: this.offerForm.price,
          isActive: true,
        },
      })
      .subscribe({
        next: () => {
          this.message = 'Location offer saved.';
          this.messageKind = 'success';
          this.offerFormOpen = false;
          this.saving.set(false);
          this.load();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The location offer could not be saved.');
          this.saving.set(false);
        },
      });
  }

  deactivateService(service: ServiceResponse): void {
    if (!window.confirm(`Deactivate “${service.name}”?`)) return;
    this.errorMessage = '';
    this.organizationsApi
      .organizationsDeactivateService({ serviceId: Number(service.serviceId) })
      .subscribe({
        next: () => {
          this.message = 'Service deactivated.';
          this.messageKind = 'success';
          this.load();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The service could not be deactivated.');
        },
      });
  }

  deactivateOffer(service: ServiceResponse, locationId: number | string): void {
    if (!window.confirm(`Remove ${service.name} from this location?`)) return;
    this.errorMessage = '';
    this.organizationsApi
      .organizationsDeactivateServiceLocationOffer({
        serviceId: Number(service.serviceId),
        locationId: Number(locationId),
      })
      .subscribe({
        next: () => {
          this.message = 'Location offer removed.';
          this.messageKind = 'success';
          this.load();
        },
        error: (error: unknown) => {
          this.errorMessage = apiErrorMessage(error, 'The location offer could not be removed.');
        },
      });
  }

  private load(): void {
    this.loading.set(true);
    forkJoin({
      organization: this.organizationsApi.organizationsGetCurrent(),
      services: this.organizationsApi.organizationsGetServices(),
    }).subscribe({
      next: ({ organization, services }) => {
        this.organization = organization;
        this.services = services;
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Services could not be loaded.');
        this.loading.set(false);
      },
    });
  }
}
