import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AhButtonComponent, AhNoticeComponent, AhTextFieldComponent } from 'appointmenthub-ui';
import { RegisterOrganizationRequest } from '../api/models';
import { OrganizationsService } from '../api/services/organizations.service';
import { apiErrorMessage } from '../shared/api-error-message';

@Component({
  selector: 'app-register',
  imports: [
    AhButtonComponent,
    AhNoticeComponent,
    AhTextFieldComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  template: `
    <main class="register-page">
      <header>
        <a class="brand" routerLink="/" aria-label="AppointmentHub home">
          <span class="brand-mark">ah</span><span>AppointmentHub</span>
        </a>
        <a routerLink="/login">Already have an account? Sign in</a>
      </header>
      <section class="register-content">
        <p class="eyebrow">Get started</p>
        <h1>Create your workspace</h1>
        <p class="intro">Set up your organization, owner account and first location in one step.</p>
        @if (errorMessage) {
          <ah-notice kind="error" title="Workspace could not be created">{{
            errorMessage
          }}</ah-notice>
        }
        <form class="card" [formGroup]="form" (ngSubmit)="submit()">
          <section>
            <h2>Business details</h2>
            <div class="grid">
              <ah-text-field
                label="Organization name"
                formControlName="organizationName"
                [required]="true"
                [error]="showError('organizationName')"
              />
              <ah-text-field
                label="Display name"
                formControlName="displayName"
                [required]="true"
                [error]="showError('displayName')"
              />
              <ah-text-field
                label="Business type"
                formControlName="businessType"
                hint="For example, wellness or salon"
                [required]="true"
                [error]="showError('businessType')"
              />
              <ah-text-field
                label="Business contact email"
                type="email"
                formControlName="contactEmail"
                [required]="true"
                [error]="showError('contactEmail')"
              />
              <ah-text-field
                label="Business phone (optional)"
                type="tel"
                formControlName="contactPhone"
                [error]="showError('contactPhone')"
              />
            </div>
          </section>
          <section>
            <h2>Owner account</h2>
            <div class="grid">
              <ah-text-field
                label="Owner email"
                type="email"
                autocomplete="email"
                formControlName="email"
                [required]="true"
                [error]="showError('email')"
              />
              <ah-text-field
                label="Create password"
                type="password"
                autocomplete="new-password"
                formControlName="password"
                hint="Use at least 12 characters."
                [required]="true"
                [error]="showError('password')"
              />
            </div>
          </section>
          <section>
            <h2>First location</h2>
            <div class="grid">
              <ah-text-field
                label="Location name"
                formControlName="locationName"
                [required]="true"
                [error]="showError('locationName')"
              />
              <ah-text-field
                label="Time zone ID"
                formControlName="timeZoneId"
                hint="Use an IANA time zone such as America/Chicago."
                [required]="true"
                [error]="showError('timeZoneId')"
              />
              <ah-text-field
                label="Address line 1"
                formControlName="addressLine1"
                [required]="true"
                [error]="showError('addressLine1')"
              />
              <ah-text-field
                label="Address line 2 (optional)"
                formControlName="addressLine2"
                [error]="showError('addressLine2')"
              />
              <ah-text-field
                label="City"
                formControlName="city"
                [required]="true"
                [error]="showError('city')"
              />
              <ah-text-field
                label="State / region (optional)"
                formControlName="region"
                [error]="showError('region')"
              />
              <ah-text-field
                label="Postal code (optional)"
                formControlName="postalCode"
                [error]="showError('postalCode')"
              />
              <ah-text-field
                label="Country code"
                formControlName="countryCode"
                hint="Two-letter ISO country code."
                [required]="true"
                [error]="showError('countryCode')"
              />
            </div>
          </section>
          <div class="form-actions">
            <ah-button type="submit" [loading]="submitting" [disabled]="submitting">
              Create workspace
            </ah-button>
            <span class="muted">You’ll sign in after registration.</span>
          </div>
        </form>
      </section>
    </main>
  `,
  styles: `
    .register-page {
      min-height: 100vh;
      padding: 1.4rem clamp(1rem, 4vw, 3rem) 4rem;
      background: #f7f8f6;
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      max-width: 1100px;
      margin: auto;
    }
    header > a:last-child {
      color: #245550;
      font-size: 0.9rem;
      font-weight: 650;
    }
    .brand {
      display: inline-flex;
      align-items: center;
      gap: 0.7rem;
      font-weight: 750;
      text-decoration: none;
    }
    .brand-mark {
      display: grid;
      width: 2.4rem;
      height: 2.4rem;
      place-items: center;
      border-radius: 12px;
      background: #2f6864;
      color: #fff;
      font-weight: 850;
    }
    .register-content {
      display: grid;
      gap: 1rem;
      width: min(100%, 850px);
      margin: 3rem auto;
    }
    .eyebrow {
      margin: 0;
      color: #39716a;
      font-size: 0.76rem;
      font-weight: 750;
      letter-spacing: 0.12em;
      text-transform: uppercase;
    }
    h1 {
      margin: 0;
      font-size: clamp(2rem, 5vw, 2.8rem);
      letter-spacing: -0.055em;
    }
    .intro,
    .muted {
      color: #687674;
      line-height: 1.55;
    }
    .intro {
      margin: 0;
    }
    .card {
      display: grid;
      gap: 1.8rem;
      padding: clamp(1rem, 4vw, 2rem);
      border: 1px solid #e4e9e5;
      border-radius: 18px;
      background: #fff;
      box-shadow: 0 12px 35px rgb(34 56 50 / 5%);
    }
    section h2 {
      margin: 0 0 1rem;
      font-size: 1.1rem;
      letter-spacing: -0.02em;
    }
    .grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 0.8rem 1rem;
    }
    .form-actions {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 1rem;
    }
    .muted {
      margin: 0;
      font-size: 0.85rem;
    }
    @media (max-width: 600px) {
      .grid {
        grid-template-columns: 1fr;
      }
      header {
        align-items: flex-start;
      }
    }
  `,
})
export class RegisterComponent {
  private readonly organizations = inject(OrganizationsService);
  private readonly router = inject(Router);

  readonly form = new FormGroup({
    organizationName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(160)],
    }),
    displayName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(120)],
    }),
    businessType: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(80)],
    }),
    contactEmail: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(254)],
    }),
    contactPhone: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(32)],
    }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(254)],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(12), Validators.maxLength(128)],
    }),
    locationName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(120)],
    }),
    timeZoneId: new FormControl(Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)],
    }),
    addressLine1: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
    addressLine2: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(200)],
    }),
    city: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)],
    }),
    region: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    postalCode: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    countryCode: new FormControl('US', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z]{2}$/)],
    }),
  });

  submitting = false;
  errorMessage = '';

  showError(name: keyof typeof this.form.controls): string {
    const control = this.form.controls[name];
    if (!control.touched || control.valid) return '';
    if (control.hasError('required')) return 'This field is required.';
    if (control.hasError('email')) return 'Enter a valid email address.';
    if (control.hasError('minlength')) return 'Use at least 12 characters.';
    if (control.hasError('maxlength')) return 'This value is too long.';
    if (control.hasError('pattern')) return 'Enter a two-letter country code.';
    return 'Check this value.';
  }

  submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.submitting) return;
    const value = this.form.getRawValue();
    const request: RegisterOrganizationRequest = {
      organizationName: value.organizationName.trim(),
      displayName: value.displayName.trim(),
      businessType: value.businessType.trim(),
      contactEmail: value.contactEmail.trim(),
      contactPhone: value.contactPhone.trim() || null,
      email: value.email.trim(),
      password: value.password,
      locationName: value.locationName.trim(),
      timeZoneId: value.timeZoneId.trim(),
      addressLine1: value.addressLine1.trim(),
      addressLine2: value.addressLine2.trim() || null,
      city: value.city.trim(),
      region: value.region.trim() || null,
      postalCode: value.postalCode.trim() || null,
      countryCode: value.countryCode.trim().toUpperCase(),
    };

    this.submitting = true;
    this.errorMessage = '';
    this.organizations.organizationsRegister({ body: request }).subscribe({
      next: () => void this.router.navigate(['/login'], { queryParams: { registered: '1' } }),
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(error, 'Check the information and try again.');
        this.submitting = false;
      },
      complete: () => (this.submitting = false),
    });
  }
}
