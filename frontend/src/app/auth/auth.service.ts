import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { LoginRequest, LoginResponse } from '../api/models';
import { AuthenticationService } from '../api/services/authentication.service';

export const AUTH_SESSION_STORAGE_KEY = 'appointmenthub.auth.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly client = inject(AuthenticationService);
  private readonly sessionState = signal<LoginResponse | null>(this.restoreSession());

  readonly session = this.sessionState.asReadonly();
  readonly isAuthenticated = computed(() => this.isValidSession(this.sessionState()));

  get accessToken(): string | null {
    const session = this.sessionState();
    return this.isValidSession(session) ? session.accessToken : null;
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.client.authenticationLogin({ body: request }).pipe(
      tap((session) => {
        this.storage()?.setItem(AUTH_SESSION_STORAGE_KEY, JSON.stringify(session));
        this.sessionState.set(session);
      }),
    );
  }

  logout(): void {
    this.sessionState.set(null);
    this.storage()?.removeItem(AUTH_SESSION_STORAGE_KEY);
  }

  private restoreSession(): LoginResponse | null {
    const storage = this.storage();
    const serialized = storage?.getItem(AUTH_SESSION_STORAGE_KEY);
    if (!serialized) return null;

    try {
      const session: unknown = JSON.parse(serialized);
      if (this.isValidSession(session)) return session;
    } catch (error: unknown) {
      if (!(error instanceof SyntaxError)) throw error;
    }

    storage?.removeItem(AUTH_SESSION_STORAGE_KEY);
    return null;
  }

  private isValidSession(value: unknown): value is LoginResponse {
    if (typeof value !== 'object' || value === null || Array.isArray(value)) return false;
    const session = value as Record<string, unknown>;
    const expiry =
      typeof session['expiresAtUtc'] === 'string'
        ? Date.parse(session['expiresAtUtc'])
        : Number.NaN;

    return (
      typeof session['accessToken'] === 'string' &&
      session['accessToken'].length > 0 &&
      typeof session['tokenType'] === 'string' &&
      (typeof session['userId'] === 'number' || typeof session['userId'] === 'string') &&
      Number.isFinite(expiry) &&
      expiry > Date.now() &&
      (typeof session['organizationId'] === 'number' ||
        typeof session['organizationId'] === 'string') &&
      typeof session['roleCode'] === 'string'
    );
  }

  private storage(): Storage | null {
    return typeof window === 'undefined' ? null : window.sessionStorage;
  }
}
