import { HttpErrorResponse } from '@angular/common/http';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  AhButtonComponent,
  AhNoticeComponent,
  AhSelectFieldComponent,
  AhSelectOption,
  AhTextFieldComponent,
} from 'appointmenthub-ui';
import {
  AppointmentResponse,
  AvailabilityResponse,
  AvailabilitySlot,
  PublicBookingApiService,
  PublicBookingOption,
} from './public-booking-api.service';

@Component({
  selector: 'app-public-booking',
  imports: [
    AhButtonComponent,
    AhNoticeComponent,
    AhSelectFieldComponent,
    AhTextFieldComponent,
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
  ],
  template: `
    <div class="booking-page">
      <header class="topbar">
        <a class="brand" routerLink="/" aria-label="AppointmentHub home">
          <span class="brand__mark">ah</span>
          <span>AppointmentHub</span>
        </a>
        <span class="topbar__label">Book an appointment</span>
      </header>

      <main class="booking-main">
        @if (loadingOptions) {
          <section class="loading-card">
            <ah-button [loading]="true" [disabled]="true">Loading booking options</ah-button>
          </section>
        } @else if (errorMessage && !options.length) {
          <ah-notice kind="error" title="This booking page is unavailable">
            {{ errorMessage }}
          </ah-notice>
          <a class="back-link" routerLink="/">Back to AppointmentHub</a>
        } @else if (!options.length) {
          <ah-notice kind="info" title="Online booking is not available">
            This provider has no services available to book online right now.
          </ah-notice>
        } @else if (confirmedAppointment; as appointment) {
          <section class="confirmation-card">
            <span class="confirmation-card__check" aria-hidden="true">✓</span>
            <p class="eyebrow">You're all set</p>
            <h1>Appointment confirmed</h1>
            <p class="confirmation-card__copy">
              Thanks, {{ appointment.customerName }}. Your appointment has been scheduled.
            </p>
            <div class="appointment-summary">
              <div>
                <span>Service</span>
                <strong>{{ appointment.serviceName }}</strong>
              </div>
              <div>
                <span>Date and time</span>
                <strong>
                  {{ appointment.date }} · {{ formatTime(appointment.startsAt) }}
                </strong>
              </div>
              <div>
                <span>Confirmation</span>
                <strong>#{{ appointment.appointmentId }}</strong>
              </div>
              @if (appointment.customerEmail) {
                <div>
                  <span>Email</span>
                  <strong>{{ appointment.customerEmail }}</strong>
                </div>
              }
            </div>
            <a class="back-link" routerLink="/">Return to AppointmentHub</a>
          </section>
        } @else {
          <section class="booking-heading">
            <p class="eyebrow">Welcome to</p>
            <h1>{{ organizationName }}</h1>
            <p>Choose your service, a convenient time, and we'll take care of the rest.</p>
          </section>

          @if (pageNotice) {
            <ah-notice [kind]="pageNotice.kind" [title]="pageNotice.title">
              {{ pageNotice.message }}
            </ah-notice>
          }

          <section class="booking-card">
            <div class="section-heading">
              <span class="step-number">1</span>
              <div>
                <h2>Choose a time</h2>
                <p>Select a location, service, team member, and date.</p>
              </div>
            </div>

            <form class="selection-grid" [formGroup]="selectionForm">
              <ah-select-field
                label="Location"
                formControlName="locationId"
                [options]="locationOptions"
                [required]="true"
              />
              <ah-select-field
                label="Service"
                formControlName="serviceId"
                [options]="serviceOptions"
                [required]="true"
              />
              <ah-select-field
                label="Team member"
                formControlName="staffUserId"
                [options]="staffOptions"
                [required]="true"
              />
              <ah-text-field
                label="Appointment date"
                type="date"
                formControlName="date"
                [min]="today"
                [required]="true"
              />
            </form>

            @if (selectedOption; as option) {
              <div class="service-summary">
                <div>
                  <strong>{{ option.serviceName }}</strong>
                  <span>{{ option.durationMinutes }} minutes · {{ option.locationName }}</span>
                </div>
                <strong>{{ option.price | currency }}</strong>
              </div>
            }

            <ah-button
              type="button"
              [loading]="loadingAvailability"
              [disabled]="selectionForm.invalid || loadingAvailability"
              (click)="loadAvailability()"
            >
              Find available times
            </ah-button>

            @if (availability && !availability.slots.length) {
              <ah-notice kind="info" title="No times available">
                Try another date to see more appointment times.
              </ah-notice>
            }

            @if (availability?.slots?.length) {
              <div class="slots">
                <h3>Available times</h3>
                <div class="slots__list">
                  @for (slot of availability?.slots ?? []; track slot.startsAt) {
                    <button
                      type="button"
                      class="slot"
                      [class.slot--selected]="selectedStartTime === slot.startsAt"
                      [attr.aria-pressed]="selectedStartTime === slot.startsAt"
                      (click)="selectSlot(slot)"
                    >
                      {{ formatTime(slot.startsAt) }}
                    </button>
                  }
                </div>
                <p class="timezone-note">
                  Times are shown in {{ selectedOption?.locationTimeZoneId }}.
                </p>
              </div>
            }
          </section>

          @if (selectedStartTime && !verificationId) {
            <section class="booking-card">
              <div class="section-heading">
                <span class="step-number">2</span>
                <div>
                  <h2>Your details</h2>
                  <p>
                    {{ selectionForm.controls.date.value }} at
                    {{ formatTime(selectedStartTime) }}
                  </p>
                </div>
              </div>

              <form class="guest-grid" [formGroup]="customerForm" (ngSubmit)="requestCode()">
                <ah-text-field
                  label="Full name"
                  autocomplete="name"
                  formControlName="customerName"
                  [maxLength]="120"
                  [required]="true"
                />
                <ah-text-field
                  label="Email address"
                  type="email"
                  autocomplete="email"
                  formControlName="customerEmail"
                  [maxLength]="254"
                  [required]="true"
                />
                <ah-text-field
                  label="Phone number"
                  type="tel"
                  autocomplete="tel"
                  formControlName="customerPhone"
                  [maxLength]="30"
                  [required]="true"
                />
                <ah-text-field
                  label="Note (optional)"
                  formControlName="note"
                  [maxLength]="500"
                />
                <div class="guest-grid__action">
                  <ah-button
                    type="submit"
                    [loading]="requestingCode"
                    [disabled]="customerForm.invalid || requestingCode"
                  >
                    Email me a verification code
                  </ah-button>
                </div>
              </form>
            </section>
          }

          @if (verificationId) {
            <section class="booking-card">
              <div class="section-heading">
                <span class="step-number">3</span>
                <div>
                  <h2>Verify your email</h2>
                  <p>Enter the eight-digit code sent to {{ customerForm.controls.customerEmail.value }}.</p>
                </div>
              </div>

              @if (verificationExpiresAt) {
                <p class="expiry-note">
                  This code expires {{ verificationExpiresAt | date: 'shortTime' }}.
                </p>
              }

              <form
                class="verify-form"
                [formGroup]="verificationForm"
                (ngSubmit)="confirmBooking()"
              >
                <ah-text-field
                  label="Eight-digit verification code"
                  type="text"
                  inputMode="numeric"
                  autocomplete="one-time-code"
                  [maxLength]="8"
                  [error]="codeError"
                  formControlName="code"
                  [required]="true"
                />
                <ah-button
                  type="submit"
                  [loading]="confirming"
                  [disabled]="verificationCode.invalid || confirming"
                >
                  Confirm appointment
                </ah-button>
              </form>
              <p class="development-hint">
                If you're testing locally, check the API's development console for the code.
              </p>
            </section>
          }
        }
      </main>
      <footer class="page-footer">AppointmentHub · Appointments made easier</footer>
    </div>
  `,
  styles: `
    .booking-page {
      min-height: 100vh;
      padding: 0 clamp(1rem, 4vw, 3.5rem);
      background:
        radial-gradient(ellipse at 86% 9%, rgb(205 228 218 / 50%), transparent 28rem),
        #f7f8f6;
    }

    .topbar {
      display: flex;
      max-width: 1160px;
      height: 82px;
      align-items: center;
      justify-content: space-between;
      margin: 0 auto;
      border-bottom: 1px solid #e8ece8;
    }

    .brand {
      display: inline-flex;
      align-items: center;
      gap: 0.7rem;
      font-weight: 750;
      text-decoration: none;
    }

    .brand__mark {
      display: grid;
      width: 2.45rem;
      height: 2.45rem;
      place-items: center;
      border-radius: 12px;
      background: #2f6864;
      color: white;
      font-size: 0.9rem;
      letter-spacing: -0.05em;
    }

    .topbar__label,
    .page-footer {
      color: #74817f;
      font-size: 0.85rem;
    }

    .booking-main {
      display: grid;
      width: min(100%, 820px);
      gap: 1.25rem;
      margin: 0 auto;
      padding: 3rem 0 4rem;
    }

    .booking-heading {
      padding: 0.5rem 0 0.75rem;
    }

    .eyebrow {
      margin: 0 0 0.5rem;
      color: #39716a;
      font-size: 0.78rem;
      font-weight: 750;
      letter-spacing: 0.13em;
      text-transform: uppercase;
    }

    h1 {
      margin: 0;
      font-size: clamp(2.2rem, 7vw, 3.5rem);
      letter-spacing: -0.055em;
      line-height: 1.08;
    }

    .booking-heading > p:last-child,
    .section-heading p {
      margin: 0.55rem 0 0;
      color: #687674;
      line-height: 1.55;
    }

    .booking-card,
    .confirmation-card,
    .loading-card {
      display: grid;
      gap: 1.4rem;
      padding: clamp(1.2rem, 4vw, 2rem);
      border: 1px solid #e4e9e5;
      border-radius: 18px;
      background: rgb(255 255 255 / 94%);
      box-shadow: 0 12px 35px rgb(34 56 50 / 5%);
    }

    .section-heading {
      display: flex;
      align-items: flex-start;
      gap: 0.85rem;
    }

    .section-heading h2 {
      margin: 0;
      font-size: 1.2rem;
      letter-spacing: -0.02em;
    }

    .section-heading p {
      margin-top: 0.25rem;
      font-size: 0.9rem;
    }

    .step-number {
      display: grid;
      flex: 0 0 2rem;
      height: 2rem;
      place-items: center;
      border-radius: 50%;
      background: #e8f2ed;
      color: #2c655d;
      font-size: 0.85rem;
      font-weight: 800;
    }

    .selection-grid,
    .guest-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      column-gap: 1rem;
    }

    .service-summary {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      padding: 0.9rem 1rem;
      border-radius: 12px;
      background: #f3f7f4;
    }

    .service-summary div {
      display: grid;
      gap: 0.2rem;
    }

    .service-summary span,
    .timezone-note,
    .expiry-note,
    .development-hint {
      color: #6b7976;
      font-size: 0.85rem;
    }

    .slots {
      display: grid;
      gap: 0.75rem;
    }

    .slots h3 {
      margin: 0;
      font-size: 0.95rem;
    }

    .slots__list {
      display: flex;
      flex-wrap: wrap;
      gap: 0.6rem;
    }

    .slot {
      min-width: 5.6rem;
      min-height: 42px;
      padding: 0.5rem 0.8rem;
      border: 1px solid #d5e0dc;
      border-radius: 10px;
      background: white;
      color: #315a55;
      cursor: pointer;
      font-weight: 650;
      transition: background 120ms ease, color 120ms ease, border-color 120ms ease;
    }

    .slot:hover,
    .slot--selected {
      border-color: #2f6864;
      background: #2f6864;
      color: white;
    }

    .timezone-note {
      margin: 0;
      overflow-wrap: anywhere;
    }

    .guest-grid__action {
      grid-column: 1 / -1;
    }

    .guest-grid__action ah-button {
      display: block;
      max-width: 370px;
    }

    .verify-form {
      display: grid;
      grid-template-columns: minmax(180px, 1fr) auto;
      align-items: start;
      gap: 1rem;
    }

    .development-hint {
      margin: -0.7rem 0 0;
    }

    .confirmation-card {
      justify-items: start;
      gap: 1rem;
      padding-block: 2.5rem;
    }

    .confirmation-card__check {
      display: grid;
      width: 3rem;
      height: 3rem;
      place-items: center;
      border-radius: 50%;
      background: #e5f3e9;
      color: #2b704e;
      font-size: 1.5rem;
      font-weight: 800;
    }

    .confirmation-card__copy {
      margin: 0;
      color: #687674;
    }

    .appointment-summary {
      display: grid;
      width: 100%;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 1rem;
      padding: 1.2rem;
      border-radius: 12px;
      background: #f3f7f4;
    }

    .appointment-summary div {
      display: grid;
      min-width: 0;
      gap: 0.25rem;
    }

    .appointment-summary span {
      color: #71807d;
      font-size: 0.78rem;
    }

    .appointment-summary strong {
      overflow-wrap: anywhere;
      font-size: 0.9rem;
    }

    .back-link {
      color: #2b625b;
      font-size: 0.9rem;
      font-weight: 650;
      text-decoration: none;
    }

    .back-link:hover {
      text-decoration: underline;
    }

    .page-footer {
      padding: 1rem 0 2.5rem;
      text-align: center;
    }

    @media (max-width: 620px) {
      .booking-main {
        padding-top: 2rem;
      }

      .selection-grid,
      .guest-grid,
      .verify-form,
      .appointment-summary {
        grid-template-columns: minmax(0, 1fr);
      }

      .guest-grid__action {
        grid-column: auto;
      }

      .guest-grid__action ah-button,
      .verify-form ah-button {
        width: 100%;
      }
    }
  `,
})
export class PublicBookingComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PublicBookingApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly publicSlug = this.route.snapshot.paramMap.get('publicSlug') ?? '';
  readonly today = this.getLocalDateString();
  readonly selectionForm = new FormGroup({
    locationId: new FormControl<number | string | null>(null, Validators.required),
    serviceId: new FormControl<number | string | null>(null, Validators.required),
    staffUserId: new FormControl<number | string | null>(null, Validators.required),
    date: new FormControl(this.today, { nonNullable: true, validators: Validators.required }),
  });
  readonly customerForm = new FormGroup({
    customerName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(120)],
    }),
    customerEmail: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(254)],
    }),
    customerPhone: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(30)],
    }),
    note: new FormControl('', {
      nonNullable: true,
      validators: Validators.maxLength(500),
    }),
  });
  readonly verificationCode = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(/^\d{8}$/)],
  });
  readonly verificationForm = new FormGroup({
    code: this.verificationCode,
  });

  options: PublicBookingOption[] = [];
  loadingOptions = true;
  loadingAvailability = false;
  requestingCode = false;
  confirming = false;
  errorMessage = '';
  codeError = '';
  availability: AvailabilityResponse | null = null;
  selectedStartTime: string | null = null;
  verificationId: string | null = null;
  verificationExpiresAt: Date | null = null;
  confirmedAppointment: AppointmentResponse | null = null;
  pageNotice: { kind: 'error' | 'warning'; title: string; message: string } | null = null;
  private availabilityRequestId = 0;

  get organizationName(): string {
    return this.options[0]?.organizationName ?? 'Book an appointment';
  }

  get locationOptions(): AhSelectOption[] {
    return this.uniqueOptions(this.options, (option) => option.locationId, (option) => option.locationName);
  }

  get serviceOptions(): AhSelectOption[] {
    const locationId = this.selectionForm.controls.locationId.value;
    return this.uniqueOptions(
      this.options.filter((option) => option.locationId === locationId),
      (option) => option.serviceId,
      (option) => option.serviceName,
    );
  }

  get staffOptions(): AhSelectOption[] {
    const { locationId, serviceId } = this.selectionForm.getRawValue();
    return this.uniqueOptions(
      this.options.filter(
        (option) => option.locationId === locationId && option.serviceId === serviceId,
      ),
      (option) => option.staffUserId,
      (option) => option.staffDisplayName,
    );
  }

  get selectedOption(): PublicBookingOption | null {
    const { locationId, serviceId, staffUserId } = this.selectionForm.getRawValue();
    return (
      this.options.find(
        (option) =>
          option.locationId === locationId &&
          option.serviceId === serviceId &&
          option.staffUserId === staffUserId,
      ) ?? null
    );
  }

  ngOnInit(): void {
    this.selectionForm.controls.locationId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.selectionForm.controls.serviceId.setValue(null);
        this.selectionForm.controls.staffUserId.setValue(null);
        this.resetAvailability();
      });

    this.selectionForm.controls.serviceId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.selectionForm.controls.staffUserId.setValue(null);
        this.resetAvailability();
      });

    this.selectionForm.controls.staffUserId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.resetAvailability());

    this.selectionForm.controls.date.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.resetAvailability());

    this.api
      .getOptions(this.publicSlug)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => {
          this.options = options;
          this.loadingOptions = false;
          if (options.length) {
            this.selectionForm.controls.locationId.setValue(options[0].locationId, {
              emitEvent: false,
            });
            this.selectionForm.controls.serviceId.setValue(options[0].serviceId, {
              emitEvent: false,
            });
            this.selectionForm.controls.staffUserId.setValue(options[0].staffUserId, {
              emitEvent: false,
            });
          }
          this.changeDetector.markForCheck();
        },
        error: (error: HttpErrorResponse) => {
          this.loadingOptions = false;
          this.errorMessage = this.getErrorMessage(error, 'Could not load this booking page.');
          this.changeDetector.markForCheck();
        },
      });
  }

  loadAvailability(): void {
    const option = this.selectedOption;
    const date = this.selectionForm.controls.date.value;
    if (!option || !date || this.selectionForm.invalid) {
      this.selectionForm.markAllAsTouched();
      return;
    }

    this.clearNotice();
    this.resetAvailability();
    this.loadingAvailability = true;
    const requestId = this.availabilityRequestId;
    this.api
      .getAvailability(
        this.publicSlug,
        option.staffUserId,
        option.locationId,
        option.serviceId,
        date,
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (availability) => {
          if (requestId !== this.availabilityRequestId) {
            return;
          }
          this.availability = availability;
          this.loadingAvailability = false;
          this.changeDetector.markForCheck();
        },
        error: (error: HttpErrorResponse) => {
          if (requestId !== this.availabilityRequestId) {
            return;
          }
          this.loadingAvailability = false;
          this.showNotice('error', 'Could not load available times', this.getErrorMessage(error));
          this.changeDetector.markForCheck();
        },
      });
  }

  selectSlot(slot: AvailabilitySlot): void {
    this.selectedStartTime = slot.startsAt;
    this.verificationId = null;
    this.verificationExpiresAt = null;
    this.verificationCode.reset('');
    this.customerForm.reset({
      customerName: '',
      customerEmail: '',
      customerPhone: '',
      note: '',
    });
    this.clearNotice();
  }

  requestCode(): void {
    if (this.customerForm.invalid || !this.selectedOption || !this.selectedStartTime) {
      this.customerForm.markAllAsTouched();
      return;
    }

    const option = this.selectedOption;
    const request = this.customerForm.getRawValue();
    this.clearNotice();
    this.requestingCode = true;

    this.api
      .requestVerification(this.publicSlug, {
        staffUserId: option.staffUserId,
        locationId: option.locationId,
        serviceId: option.serviceId,
        date: this.selectionForm.controls.date.value,
        startsAt: this.selectedStartTime,
        customerName: request.customerName.trim(),
        customerPhone: request.customerPhone.trim(),
        customerEmail: request.customerEmail.trim(),
        note: request.note.trim() || null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (verification) => {
          this.requestingCode = false;
          this.verificationId = verification.verificationId;
          this.verificationExpiresAt = new Date(verification.expiresAtUtc);
          this.changeDetector.markForCheck();
        },
        error: (error: HttpErrorResponse) => {
          this.requestingCode = false;
          this.showNotice(
            error.status === 503 ? 'warning' : 'error',
            error.status === 503 ? 'Email verification unavailable' : 'Could not send code',
            this.getErrorMessage(error),
          );
          this.changeDetector.markForCheck();
        },
      });
  }

  confirmBooking(): void {
    if (this.verificationCode.invalid || !this.verificationId) {
      this.verificationCode.markAsTouched();
      this.codeError = 'Enter the eight-digit code.';
      return;
    }

    this.codeError = '';
    this.clearNotice();
    this.confirming = true;
    this.api
      .confirmVerification(this.publicSlug, this.verificationId, this.verificationCode.value)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (appointment) => {
          this.confirming = false;
          this.confirmedAppointment = appointment;
          this.changeDetector.markForCheck();
        },
        error: (error: HttpErrorResponse) => {
          this.confirming = false;
          if (error.status === 400) {
            this.codeError = this.getErrorMessage(
              error,
              'The code is incorrect or has expired. Check it and try again.',
            );
            this.changeDetector.markForCheck();
            return;
          }
          this.showNotice(
            error.status === 409 ? 'warning' : 'error',
            error.status === 409 ? 'This time is no longer available' : 'Could not confirm appointment',
            this.getErrorMessage(error),
          );
          this.changeDetector.markForCheck();
        },
      });
  }

  formatTime(value: string): string {
    return value.slice(0, 5);
  }

  private uniqueOptions(
    source: readonly PublicBookingOption[],
    getValue: (option: PublicBookingOption) => number | string,
    getLabel: (option: PublicBookingOption) => string,
  ): AhSelectOption[] {
    const seen = new Set<number | string>();
    return source.flatMap((option) => {
      const value = getValue(option);
      if (seen.has(value)) {
        return [];
      }
      seen.add(value);
      return [{ value, label: getLabel(option) }];
    });
  }

  private resetAvailability(): void {
    this.availabilityRequestId += 1;
    this.loadingAvailability = false;
    this.availability = null;
    this.selectedStartTime = null;
    this.verificationId = null;
    this.verificationExpiresAt = null;
    this.confirmedAppointment = null;
  }

  private getLocalDateString(): string {
    const date = new Date();
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private clearNotice(): void {
    this.pageNotice = null;
    this.errorMessage = '';
    this.codeError = '';
  }

  private showNotice(kind: 'error' | 'warning', title: string, message: string): void {
    this.pageNotice = { kind, title, message };
  }

  private getErrorMessage(error: HttpErrorResponse, fallback = 'Please try again.'): string {
    switch (error.status) {
      case 0:
        return 'Cannot reach the booking service. Check your connection and try again.';
      case 400:
        return (
          this.getProblemDetail(error) ||
          'Some of the booking details are invalid. Review them and try again.'
        );
      case 404:
        return 'This booking page or appointment option could not be found.';
      case 409:
        return 'That appointment time is no longer available. Choose another time.';
      case 429:
        return 'Too many requests. Wait a little while before trying again.';
      case 503:
        return 'Email verification is not configured yet. Please try again later.';
      default:
        return this.getProblemDetail(error) || fallback;
    }
  }

  private getProblemDetail(error: HttpErrorResponse): string {
    return typeof error.error === 'object' &&
      error.error !== null &&
      'detail' in error.error &&
      typeof error.error.detail === 'string'
      ? error.error.detail
      : '';
  }
}
