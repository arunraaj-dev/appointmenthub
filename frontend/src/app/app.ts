import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AhToastComponent } from '../../projects/appointmenthub-ui/src/public-api';
import { ToastService } from './shared/toast.service';

@Component({
  imports: [RouterOutlet, AhToastComponent],
  selector: 'app-root',
  template: `
    <router-outlet />
    <ah-toast
      [title]="toast.current()?.title ?? 'Something went wrong'"
      [message]="toast.current()?.message ?? ''"
      (dismissed)="toast.dismiss()"
    />
  `,
})
export class App {
  readonly toast = inject(ToastService);
}
