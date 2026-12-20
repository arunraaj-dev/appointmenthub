import { Injectable, signal } from '@angular/core';

export interface ToastMessage {
  title: string;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly current = signal<ToastMessage | null>(null);

  showError(message: string, title = 'Something went wrong'): void {
    this.current.set({ title, message });
  }

  dismiss(): void {
    this.current.set(null);
  }
}
