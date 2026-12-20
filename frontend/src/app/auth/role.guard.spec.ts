import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { roleGuard } from './role.guard';

@Component({ standalone: true, template: '' })
class EmptyRouteComponent {}

describe('roleGuard', () => {
  let activeRole: string;
  let router: Router;

  beforeEach(() => {
    activeRole = 'Staff';
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: 'app/services',
            canActivate: [roleGuard],
            data: { roles: ['Owner', 'Admin'] },
            component: EmptyRouteComponent,
          },
          { path: 'app/overview', component: EmptyRouteComponent },
        ]),
        { provide: AuthService, useValue: { session: () => ({ roleCode: activeRole }) } },
      ],
    });
    router = TestBed.inject(Router);
  });

  it('redirects Staff away from Owner/Admin-only routes', async () => {
    await router.navigateByUrl('/app/services');

    expect(router.url).toBe('/app/overview');
  });

  it('allows Owners and Admins to enter management routes', async () => {
    activeRole = 'Admin';

    await router.navigateByUrl('/app/services');

    expect(router.url).toBe('/app/services');
  });
});
