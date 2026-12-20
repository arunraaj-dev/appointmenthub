import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type AhSkeletonVariant = 'cards' | 'content' | 'form' | 'table';

@Component({
  selector: 'ah-skeleton',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="ah-skeleton"
      [class.ah-skeleton--cards]="variant() === 'cards'"
      [class.ah-skeleton--content]="variant() === 'content'"
      [class.ah-skeleton--form]="variant() === 'form'"
      [class.ah-skeleton--table]="variant() === 'table'"
      role="status"
      aria-busy="true"
      [attr.aria-label]="label()"
    >
      <span class="visually-hidden">{{ label() }}</span>
      @switch (variant()) {
        @case ('cards') {
          <div class="card-grid">
            @for (row of rowItems(); track row) {
              <div class="card-skeleton">
                <span class="bone bone--title"></span>
                <span class="bone"></span>
                <span class="bone bone--short"></span>
              </div>
            }
          </div>
        }
        @case ('form') {
          <div class="form-grid">
            @for (row of rowItems(); track row) {
              <div class="form-skeleton">
                <span class="bone bone--label"></span>
                <span class="bone bone--field"></span>
              </div>
            }
          </div>
        }
        @case ('table') {
          <div class="table-skeleton">
            <div class="table-row table-row--header" [style.--columns]="columns()">
              @for (column of columnItems(); track column) {
                <span class="bone bone--label"></span>
              }
            </div>
            @for (row of rowItems(); track row) {
              <div class="table-row" [style.--columns]="columns()">
                @for (column of columnItems(); track column) {
                  <span class="bone"></span>
                }
              </div>
            }
          </div>
        }
        @default {
          <div class="content-skeleton">
            @for (row of rowItems(); track row) {
              <span class="bone bone--content"></span>
            }
          </div>
        }
      }
    </div>
  `,
  styles: `
    :host {
      display: block;
      min-width: 0;
    }
    .ah-skeleton {
      min-width: 0;
    }
    .visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      padding: 0;
      margin: -1px;
      overflow: hidden;
      clip: rect(0, 0, 0, 0);
      white-space: nowrap;
      border: 0;
    }
    .bone {
      display: block;
      height: 12px;
      overflow: hidden;
      border-radius: 999px;
      background: linear-gradient(90deg, #edf1ee 25%, #f8faf8 45%, #edf1ee 65%);
      background-size: 220% 100%;
      animation: ah-skeleton-shimmer 1.35s ease-in-out infinite;
    }
    .bone--title {
      width: 52%;
      height: 16px;
    }
    .bone--label {
      width: 38%;
      height: 10px;
    }
    .bone--field {
      height: 42px;
      border-radius: 9px;
    }
    .bone--short {
      width: 68%;
    }
    .bone--content {
      height: 14px;
    }
    .content-skeleton {
      display: grid;
      gap: 13px;
    }
    .content-skeleton .bone:last-child:nth-child(odd) {
      width: 72%;
    }
    .card-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      gap: 13px;
    }
    .card-skeleton {
      display: grid;
      gap: 13px;
      min-height: 112px;
      padding: 17px;
      border: 1px solid #e2e9e4;
      border-radius: 14px;
      background: #fff;
    }
    .form-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 16px;
    }
    .form-skeleton {
      display: grid;
      gap: 8px;
    }
    .table-skeleton {
      overflow: hidden;
      border: 1px solid #edf1ee;
      border-radius: 11px;
    }
    .table-row {
      display: grid;
      grid-template-columns: repeat(var(--columns, 4), minmax(70px, 1fr));
      align-items: center;
      gap: 14px;
      min-height: 49px;
      padding: 0 12px;
      border-bottom: 1px solid #edf1ee;
    }
    .table-row:last-child {
      border-bottom: 0;
    }
    .table-row--header {
      min-height: 39px;
      background: #f8faf8;
    }
    @keyframes ah-skeleton-shimmer {
      to {
        background-position-x: -220%;
      }
    }
    @media (prefers-reduced-motion: reduce) {
      .bone {
        animation: none;
      }
    }
    @media (max-width: 600px) {
      .form-grid {
        grid-template-columns: 1fr;
      }
      .table-row {
        gap: 8px;
        padding-inline: 8px;
      }
    }
  `,
})
export class AhSkeletonComponent {
  readonly variant = input<AhSkeletonVariant>('content');
  readonly label = input('Loading…');
  readonly rows = input(4);
  readonly columns = input(4);

  readonly rowItems = computed(() =>
    Array.from({ length: Math.max(1, Math.min(12, this.rows())) }, (_, index) => index),
  );
  readonly columnItems = computed(() =>
    Array.from({ length: Math.max(1, Math.min(8, this.columns())) }, (_, index) => index),
  );
}
