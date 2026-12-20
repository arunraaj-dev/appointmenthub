import { Component, Input } from '@angular/core';

export type AhNoticeKind = 'info' | 'success' | 'warning' | 'error';

@Component({
  selector: 'ah-notice',
  standalone: true,
  template: `
    <div
      class="ah-notice"
      [class.ah-notice--info]="kind === 'info'"
      [class.ah-notice--success]="kind === 'success'"
      [class.ah-notice--warning]="kind === 'warning'"
      [class.ah-notice--error]="kind === 'error'"
      [attr.role]="kind === 'error' ? 'alert' : 'status'"
    >
      <span class="ah-notice__mark" aria-hidden="true">{{ mark }}</span>
      <div class="ah-notice__body">
        @if (title) {
          <strong>{{ title }}</strong>
        }
        <div><ng-content /></div>
      </div>
    </div>
  `,
  styles: `
    .ah-notice {
      display: flex;
      align-items: flex-start;
      gap: 0.75rem;
      padding: 0.9rem 1rem;
      border: 1px solid;
      border-radius: 12px;
      font-size: 0.9rem;
      line-height: 1.5;
    }

    .ah-notice__mark {
      display: grid;
      flex: 0 0 1.25rem;
      height: 1.25rem;
      place-items: center;
      border-radius: 50%;
      font-size: 0.75rem;
      font-weight: 800;
    }

    .ah-notice__body strong {
      display: block;
      margin-bottom: 0.15rem;
    }

    .ah-notice--info {
      color: #28494d;
      border-color: #cfdfdc;
      background: #f0f7f5;
    }

    .ah-notice--success {
      color: #245641;
      border-color: #c4dfd0;
      background: #eff8f2;
    }

    .ah-notice--warning {
      color: #70501c;
      border-color: #ecd9b1;
      background: #fff8e9;
    }

    .ah-notice--error {
      color: #863f36;
      border-color: #efc9c4;
      background: #fff3f1;
    }
  `,
})
export class AhNoticeComponent {
  @Input() kind: AhNoticeKind = 'info';
  @Input() title = '';

  get mark(): string {
    switch (this.kind) {
      case 'success':
        return '✓';
      case 'warning':
        return '!';
      case 'error':
        return '×';
      default:
        return 'i';
    }
  }
}
