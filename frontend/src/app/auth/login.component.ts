import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AhButtonComponent, AhNoticeComponent, AhTextFieldComponent } from 'appointmenthub-ui';
import { LoginRequest } from '../api/models';
import { apiErrorMessage } from '../shared/api-error-message';
import { AuthService } from './auth.service';

@Component({
  selector: 'app-login',
  imports: [
    AhButtonComponent,
    AhNoticeComponent,
    AhTextFieldComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  template: `
    <main class="auth-page">
      <a class="brand" routerLink="/" aria-label="AppointmentHub home">
        <span class="brand-mark">ah</span><span>AppointmentHub</span>
      </a>
      <section class="auth-card">
        <p class="eyebrow">Your workspace</p>
        <h1>Welcome back</h1>
        <p class="muted">Sign in to manage your appointments, locations and team.</p>

        @if (notice) {
          <ah-notice [kind]="notice.kind" [title]="notice.title">{{ notice.message }}</ah-notice>
        }
        @if (errorMessage) {
          <ah-notice kind="error" title="We couldn't sign you in">{{ errorMessage }}</ah-notice>
        }

        <form [formGroup]="form" (ngSubmit)="submit()">
          <ah-text-field
            label="Email address"
            type="email"
            autocomplete="username"
            formControlName="email"
            [required]="true"
            [error]="showError('email')"
          />
          <ah-text-field
            label="Password"
            type="password"
            autocomplete="current-password"
            formControlName="password"
            [required]="true"
            [error]="showError('password')"
          />
          <details>
            <summary>Sign in to a specific organization</summary>
            <ah-text-field
              label="Organization ID (optional)"
              type="number"
              inputMode="numeric"
              formControlName="organizationId"
              hint="Only needed when your account belongs to more than one organization."
              [error]="showError('organizationId')"
            />
          </details>
          <ah-button type="submit" [loading]="submitting" [disabled]="submitting">
            Sign in
          </ah-button>
        </form>

        <p class="auth-footer">
          New to AppointmentHub?
          <a routerLink="/register">Create a workspace</a>
        </p>
      </section>
      <p class="page-footer">Appointments made easier.</p>
    </main>
  `,
  styles: `
    .auth-page {
      min-height: 100vh;
      display: grid;
      grid-template-rows: auto 1fr auto;
      padding: clamp(1.25rem, 5vw, 3.5rem);
      background:
        radial-gradient(ellipse at 82% 17%, rgb(198 225 214 / 46%), transparent 32rem), #f7f8f6;
    }
    .brand {
      display: inline-flex;
      width: fit-content;
      align-items: center;
      gap: 0.75rem;
      font-weight: 750;
      text-decoration: none;
    }
    .brand-mark {
      display: grid;
      width: 2.5rem;
      height: 2.5rem;
      place-items: center;
      border-radius: 12px;
      background: #2f6864;
      color: white;
      font-size: 0.9rem;
      font-weight: 850;
    }
    .auth-card {
      display: grid;
      align-self: center;
      gap: 1rem;
      width: min(100%, 440px);
      margin: 3rem auto;
      padding: clamp(1.4rem, 5vw, 2.5rem);
      border: 1px solid #e4e9e5;
      border-radius: 18px;
      background: rgb(255 255 255 / 96%);
      box-shadow: 0 16px 42px rgb(34 56 50 / 6%);
    }
    h1 {
      margin: 0;
      font-size: clamp(2rem, 6vw, 2.5rem);
      letter-spacing: -0.055em;
    }
    .eyebrow {
      margin: 0;
      color: #39716a;
      font-size: 0.76rem;
      font-weight: 750;
      letter-spacing: 0.12em;
      text-transform: uppercase;
    }
    .muted,
    .page-footer {
      margin: 0;
      color: #687674;
      line-height: 1.55;
    }
    form {
      display: grid;
      gap: 0.5rem;
    }
    details {
      margin: 0.25rem 0 0.75rem;
      color: #465752;
      font-size: 0.85rem;
    }
    summary {
      cursor: pointer;
      margin-bottom: 0.8rem;
    }
    .auth-footer {
      margin: 0.5rem 0 0;
      color: #687674;
      font-size: 0.9rem;
      text-align: center;
    }
    .auth-footer a {
      color: #245550;
      font-weight: 700;
    }
    .page-footer {
      text-align: center;
      font-size: 0.8rem;
    }
    @media (max-width: 520px) {
      .auth-card {
        margin-block: 1.5rem;
      }
    }
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(254)],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(128)],
    }),
    organizationId: new FormControl('', {
      nonNullable: true,
      validators: [Validators.pattern(/^[1-9]\d*$/)],
    }),
  });

  submitting = false;
  errorMessage = '';
  readonly notice = this.route.snapshot.queryParamMap.has('registered')
    ? {
        kind: 'success' as const,
        title: 'Workspace created',
        message: 'Sign in with the owner email and password you just registered.',
      }
    : this.route.snapshot.queryParamMap.has('invitationAccepted')
      ? {
          kind: 'success' as const,
          title: 'Invitation accepted',
          message: 'Sign in to open your team workspace.',
        }
      : null;

  showError(name: 'email' | 'password' | 'organizationId'): string {
    const control = this.form.controls[name];
    if (!control.touched || control.valid) return '';
    if (control.hasError('required')) return 'This field is required.';
    if (control.hasError('email')) return 'Enter a valid email address.';
    if (control.hasError('pattern')) return 'Enter a positive organization ID.';
    if (control.hasError('maxlength')) return 'This value is too long.';
    return 'Check this value.';
  }

  submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.submitting) return;

    const value = this.form.getRawValue();
    const request: LoginRequest = { email: value.email.trim(), password: value.password };
    if (value.organizationId) request.organizationId = Number(value.organizationId);

    this.submitting = true;
    this.errorMessage = '';
    this.auth.login(request).subscribe({
      next: () => {
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        const safeReturnUrl =
          returnUrl?.startsWith('/') && !returnUrl.startsWith('//') ? returnUrl : '/app';
        void this.router.navigateByUrl(safeReturnUrl);
      },
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(
          error,
          'Check your email and password, then try again.',
        );
        this.submitting = false;
      },
      complete: () => {
        this.submitting = false;
      },
    });
  }
}
