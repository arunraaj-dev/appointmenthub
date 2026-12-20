import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { authGuard } from './auth.guard';

@Component({ standalone: true, template: '' })
class EmptyRouteComponent {}

describe('authGuard', () => {
  let authenticated: boolean;
  let router: Router;

  beforeEach(() => {
    authenticated = false;
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'app/appointments', canActivate: [authGuard], component: EmptyRouteComponent },
          { path: 'login', component: EmptyRouteComponent },
        ]),
        {
          provide: AuthService,
          useValue: { isAuthenticated: () => authenticated },
        },
      ],
    });
    router = TestBed.inject(Router);
  });

  it('redirects unauthenticated users to sign-in with their requested URL', async () => {
    await router.navigateByUrl('/app/appointments');

    expect(router.url).toBe('/login?returnUrl=%2Fapp%2Fappointments');
  });

  it('allows authenticated users to continue to the protected route', async () => {
    authenticated = true;

    await router.navigateByUrl('/app/appointments');

    expect(router.url).toBe('/app/appointments');
  });
});
