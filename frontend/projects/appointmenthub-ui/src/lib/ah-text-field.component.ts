import { Component, forwardRef, Input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';

export type AhTextFieldType = 'text' | 'email' | 'tel' | 'date' | 'number' | 'password';

@Component({
  selector: 'ah-text-field',
  standalone: true,
  imports: [MatFormFieldModule, MatInputModule],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => AhTextFieldComponent),
      multi: true,
    },
  ],
  template: `
    <mat-form-field appearance="outline" class="ah-field">
      <mat-label>{{ label }}</mat-label>
      <input
        matInput
        [attr.id]="id || null"
        [type]="type"
        [value]="value"
        [disabled]="disabled"
        [required]="required"
        [attr.autocomplete]="autocomplete"
        [attr.min]="min"
        [attr.maxlength]="maxLength"
        [attr.inputmode]="inputMode"
        (input)="onInput($event)"
        (blur)="onTouched()"
      />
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
  `,
})
export class AhTextFieldComponent implements ControlValueAccessor {
  @Input({ required: true }) label = '';
  @Input() id = '';
  @Input() type: AhTextFieldType = 'text';
  @Input() hint = '';
  @Input() error = '';
  @Input() autocomplete = '';
  @Input() inputMode = '';
  @Input() min = '';
  @Input() maxLength: number | null = null;
  @Input() required = false;

  value = '';
  disabled = false;
  onChange: (value: string) => void = () => undefined;
  onTouched: () => void = () => undefined;

  writeValue(value: unknown): void {
    this.value = value === null || value === undefined ? '' : String(value);
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  onInput(event: Event): void {
    if (event.target instanceof HTMLInputElement) {
      this.value = event.target.value;
      this.onChange(this.value);
    }
  }
}
