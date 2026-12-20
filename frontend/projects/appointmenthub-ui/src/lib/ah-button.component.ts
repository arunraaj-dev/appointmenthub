import { Component, Input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

@Component({
  selector: 'ah-button',
  standalone: true,
  imports: [MatButtonModule, MatProgressSpinnerModule],
  template: `
    <button
      mat-flat-button
      class="ah-button"
      [class.ah-button--outlined]="appearance === 'outlined'"
      [type]="type"
      [disabled]="disabled || loading"
    >
      <span class="ah-button__content" [class.ah-button__content--loading]="loading">
        <ng-content />
      </span>
      @if (loading) {
        <mat-spinner diameter="18" aria-label="Loading"></mat-spinner>
      }
    </button>
  `,
  styles: `
    .ah-button {
      min-height: 48px;
      border-radius: 12px;
      font-weight: 650;
    }

    .ah-button--outlined {
      background: transparent;
      border: 1px solid var(--mat-sys-outline-variant);
      box-shadow: none;
      color: var(--mat-sys-on-surface);
    }

    .ah-button__content {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
    }

    .ah-button__content--loading {
      margin-inline-end: 0.5rem;
    }
  `,
})
export class AhButtonComponent {
  @Input() type: 'button' | 'submit' = 'button';
  @Input() appearance: 'filled' | 'outlined' = 'filled';
  @Input() disabled = false;
  @Input() loading = false;
}
