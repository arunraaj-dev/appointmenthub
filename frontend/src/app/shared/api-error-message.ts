import { HttpErrorResponse } from '@angular/common/http';

export function apiErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) {
    return fallback;
  }

  if (typeof error.error === 'object' && error.error !== null) {
    const body = error.error as Record<string, unknown>;
    if (typeof body['detail'] === 'string' && body['detail'].trim()) {
      return body['detail'];
    }
    if (typeof body['title'] === 'string' && body['title'].trim()) {
      return body['title'];
    }
  }

  if (error.status === 0) {
    return 'Could not reach the server. Check your connection and try again.';
  }

  return fallback;
}
