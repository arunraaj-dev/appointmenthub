import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AuthenticationService } from '../api/services/authentication.service';
import { AUTH_SESSION_STORAGE_KEY, AuthService } from './auth.service';

describe('AuthService', () => {
  let loginApi: { authenticationLogin: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    window.sessionStorage.clear();
    loginApi = {
      authenticationLogin: vi.fn(() => of(createSession())),
    };
    TestBed.configureTestingModule({
      providers: [{ provide: AuthenticationService, useValue: loginApi }],
    });
  });

  it('restores a valid session after a browser refresh', () => {
    const session = createSession();
    window.sessionStorage.setItem(AUTH_SESSION_STORAGE_KEY, JSON.stringify(session));

    const auth = TestBed.inject(AuthService);

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.accessToken).toBe(session.accessToken);
  });

  it('persists a successful login in tab-scoped storage', () => {
    const auth = TestBed.inject(AuthService);

    auth.login({ email: 'owner@example.test', password: 'valid-demo-password' }).subscribe();

    expect(window.sessionStorage.getItem(AUTH_SESSION_STORAGE_KEY)).toContain('test-access-token');
    expect(auth.isAuthenticated()).toBe(true);
  });

  it('discards an expired session instead of restoring it', () => {
    const session = createSession();
    session.expiresAtUtc = new Date(Date.now() - 60_000).toISOString();
    window.sessionStorage.setItem(AUTH_SESSION_STORAGE_KEY, JSON.stringify(session));

    const auth = TestBed.inject(AuthService);

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.accessToken).toBeNull();
    expect(window.sessionStorage.getItem(AUTH_SESSION_STORAGE_KEY)).toBeNull();
  });

  it('clears tab storage when signing out', () => {
    window.sessionStorage.setItem(AUTH_SESSION_STORAGE_KEY, JSON.stringify(createSession()));
    const auth = TestBed.inject(AuthService);

    auth.logout();

    expect(auth.isAuthenticated()).toBe(false);
    expect(window.sessionStorage.getItem(AUTH_SESSION_STORAGE_KEY)).toBeNull();
  });
});

function createSession() {
  return {
    accessToken: 'test-access-token',
    expiresAtUtc: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
    organizationId: 5,
    roleCode: 'Owner',
    tokenType: 'Bearer',
    userId: 8,
  };
}
