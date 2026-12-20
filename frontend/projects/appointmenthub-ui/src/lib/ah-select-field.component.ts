import { Component, forwardRef, Input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectChange, MatSelectModule } from '@angular/material/select';

export interface AhSelectOption {
  label: string;
  value: string | number;
  description?: string;
}

@Component({
  selector: 'ah-select-field',
  standalone: true,
  imports: [MatFormFieldModule, MatSelectModule],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => AhSelectFieldComponent),
      multi: true,
    },
  ],
  template: `
    <mat-form-field appearance="outline" class="ah-field">
      <mat-label>{{ label }}</mat-label>
      <mat-select
        [value]="value"
        [disabled]="disabled"
        [required]="required"
        (selectionChange)="onSelectionChange($event)"
        (blur)="onTouched()"
      >
        @for (option of options; track option.value) {
          <mat-option [value]="option.value">
            <span>{{ option.label }}</span>
            @if (option.description) {
              <span class="ah-select-option__description">{{ option.description }}</span>
            }
          </mat-option>
        }
      </mat-select>
      @if (hint) {
        <mat-hint>{{ hint }}</mat-hint>
      }
      @if (error) {
        <mat-error>{{ error }}</mat-error>
      }
    </mat-form-field>
  `,
  styles: `
    .ah-field {
      width: 100%;
    }

    .ah-select-option__description {
      display: block;
      color: var(--mat-sys-on-surface-variant);
      font-size: 0.75rem;
    }
  `,
})
export class AhSelectFieldComponent implements ControlValueAccessor {
  @Input({ required: true }) label = '';
  @Input() hint = '';
  @Input() error = '';
  @Input() options: readonly AhSelectOption[] = [];
  @Input() required = false;

  value: string | number | null = null;
  disabled = false;
  onChange: (value: string | number | null) => void = () => undefined;
  onTouched: () => void = () => undefined;

  writeValue(value: unknown): void {
    this.value =
      typeof value === 'string' || typeof value === 'number' ? value : null;
  }

  registerOnChange(fn: (value: string | number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  onSelectionChange(event: MatSelectChange): void {
    const selected: unknown = event.value;
    this.value =
      typeof selected === 'string' || typeof selected === 'number' ? selected : null;
    this.onChange(this.value);
  }
}
