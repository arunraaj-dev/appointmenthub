import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AhButtonComponent, AhNoticeComponent, AhTextFieldComponent } from 'appointmenthub-ui';
import { StaffService } from '../api/services/staff.service';
import { apiErrorMessage } from '../shared/api-error-message';

@Component({
  selector: 'app-accept-invitation',
  imports: [
    AhButtonComponent,
    AhNoticeComponent,
    AhTextFieldComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  template: `
    <main class="invite-page">
      <a class="brand" routerLink="/"><span class="brand-mark">ah</span>AppointmentHub</a>
      <section class="invite-card">
        <p class="eyebrow">Team invitation</p>
        <h1>Join your team</h1>
        <p class="muted">Accept the invitation and create a password for your account.</p>
        @if (!form.controls.token.value) {
          <ah-notice kind="warning" title="Invitation token required">
            Open the invitation link again or paste the token from your invitation.
          </ah-notice>
        }
        @if (errorMessage) {
          <ah-notice kind="error" title="Invitation could not be accepted">{{
            errorMessage
          }}</ah-notice>
        }
        <form [formGroup]="form" (ngSubmit)="submit()">
          <ah-text-field
            label="Invitation token"
            formControlName="token"
            [required]="true"
            [error]="showError('token')"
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
          <ah-button type="submit" [loading]="submitting" [disabled]="submitting"
            >Accept invitation</ah-button
          >
        </form>
        <p class="auth-footer"><a routerLink="/login">Back to sign in</a></p>
      </section>
    </main>
  `,
  styles: `
    .invite-page {
      min-height: 100vh;
      padding: 1.5rem clamp(1rem, 5vw, 4rem);
      background: #f7f8f6;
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
    .invite-card {
      display: grid;
      gap: 1rem;
      width: min(100%, 440px);
      margin: 10vh auto;
      padding: clamp(1.3rem, 5vw, 2.3rem);
      border: 1px solid #e4e9e5;
      border-radius: 18px;
      background: #fff;
      box-shadow: 0 12px 35px rgb(34 56 50 / 5%);
    }
    h1 {
      margin: 0;
      font-size: 2rem;
      letter-spacing: -0.05em;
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
    .auth-footer {
      margin: 0;
      color: #687674;
      line-height: 1.55;
    }
    form {
      display: grid;
      gap: 0.5rem;
    }
    .auth-footer {
      text-align: center;
    }
    .auth-footer a {
      color: #245550;
      font-weight: 700;
    }
  `,
})
export class AcceptInvitationComponent {
  private readonly staff = inject(StaffService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly form = new FormGroup({
    token: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(12), Validators.maxLength(128)],
    }),
  });
  submitting = false;
  errorMessage = '';

  showError(name: keyof typeof this.form.controls): string {
    const control = this.form.controls[name];
    if (!control.touched || control.valid) return '';
    if (control.hasError('required')) return 'This field is required.';
    if (control.hasError('minlength')) return 'Use at least 12 characters.';
    if (control.hasError('maxlength')) return 'This value is too long.';
    return 'Check this value.';
  }

  constructor() {
    const token = this.route.snapshot.queryParamMap.get('token') ?? '';
    if (token) {
      this.form.controls.token.setValue(token);
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { token: null },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    }
  }

  submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.submitting) return;
    const { token, password } = this.form.getRawValue();
    this.submitting = true;
    this.errorMessage = '';
    this.staff.staffAccept({ body: { token, password } }).subscribe({
      next: () =>
        void this.router.navigate(['/login'], { queryParams: { invitationAccepted: '1' } }),
      error: (error: unknown) => {
        this.errorMessage = apiErrorMessage(
          error,
          'The invitation may have expired. Request a new invitation and try again.',
        );
        this.submitting = false;
      },
      complete: () => (this.submitting = false),
    });
  }
}
