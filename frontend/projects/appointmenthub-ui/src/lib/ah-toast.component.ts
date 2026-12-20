import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

@Component({
  selector: 'ah-toast',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (message()) {
      <div class="toast" role="alert" aria-live="assertive">
        <span class="toast__icon" aria-hidden="true">!</span>
        <div class="toast__content">
          <strong>{{ title() }}</strong>
          <p>{{ message() }}</p>
        </div>
        <button
          type="button"
          class="toast__close"
          aria-label="Dismiss error"
          (click)="dismissed.emit()"
        >
          ×
        </button>
      </div>
    }
  `,
  styles: `
    :host {
      position: fixed;
      z-index: 10000;
      top: max(1rem, env(safe-area-inset-top));
      right: max(1rem, env(safe-area-inset-right));
      display: block;
      width: min(440px, calc(100vw - 2rem));
      pointer-events: none;
    }

    .toast {
      position: relative;
      display: flex;
      align-items: flex-start;
      gap: 0.75rem;
      padding: 1rem 2.8rem 1rem 1rem;
      border: 1px solid #efc9c4;
      border-radius: 14px;
      background: #fff3f1;
      color: #863f36;
      box-shadow: 0 12px 32px rgb(34 45 39 / 18%);
      font-size: 0.9rem;
      line-height: 1.5;
      pointer-events: auto;
      animation: ah-toast-enter 180ms ease-out;
    }

    .toast__icon {
      display: grid;
      width: 1.35rem;
      height: 1.35rem;
      flex: 0 0 1.35rem;
      place-items: center;
      border-radius: 50%;
      background: #863f36;
      color: white;
      font-size: 0.85rem;
      font-weight: 800;
    }

    .toast__content {
      min-width: 0;
    }

    .toast__content strong {
      display: block;
      margin-bottom: 0.15rem;
    }

    .toast__content p {
      margin: 0;
      overflow-wrap: anywhere;
    }

    .toast__close {
      position: absolute;
      top: 0.55rem;
      right: 0.6rem;
      display: grid;
      width: 2rem;
      height: 2rem;
      place-items: center;
      border: 0;
      border-radius: 8px;
      background: transparent;
      color: inherit;
      font: inherit;
      font-size: 1.25rem;
      cursor: pointer;
    }

    .toast__close:hover {
      background: rgb(134 63 54 / 9%);
    }

    @keyframes ah-toast-enter {
      from {
        opacity: 0;
        transform: translateY(-8px);
      }
      to {
        opacity: 1;
        transform: translateY(0);
      }
    }

    @media (prefers-reduced-motion: reduce) {
      .toast {
        animation: none;
      }
    }
  `,
})
export class AhToastComponent {
  readonly title = input('Something went wrong');
  readonly message = input.required<string>();
  readonly dismissed = output<void>();
}
