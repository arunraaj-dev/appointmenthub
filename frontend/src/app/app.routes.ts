import { Routes } from '@angular/router';
import { authGuard } from './auth/auth.guard';
import { roleGuard } from './auth/role.guard';

export const routes: Routes = [
  {
    path: 'book/:publicSlug',
    loadComponent: () =>
      import('./public-booking/public-booking.component').then(
        (module) => module.PublicBookingComponent,
      ),
  },
  {
    path: 'login',
    loadComponent: () => import('./auth/login.component').then((module) => module.LoginComponent),
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./auth/register.component').then((module) => module.RegisterComponent),
  },
  {
    path: 'accept-invitation',
    loadComponent: () =>
      import('./auth/accept-invitation.component').then(
        (module) => module.AcceptInvitationComponent,
      ),
  },
  {
    path: 'app',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./admin/admin-shell.component').then((module) => module.AdminShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'overview' },
      {
        path: 'overview',
        loadComponent: () =>
          import('./admin/dashboard.component').then((module) => module.DashboardComponent),
      },
      {
        path: 'appointments',
        canActivate: [roleGuard],
        data: { roles: ['Owner', 'Admin'] },
        loadComponent: () =>
          import('./admin/appointments.component').then((module) => module.AppointmentsComponent),
      },
      {
        path: 'services',
        canActivate: [roleGuard],
        data: { roles: ['Owner', 'Admin'] },
        loadComponent: () =>
          import('./admin/services.component').then((module) => module.ServicesComponent),
      },
      {
        path: 'locations',
        loadComponent: () =>
          import('./admin/locations.component').then((module) => module.LocationsComponent),
      },
      {
        path: 'team',
        canActivate: [roleGuard],
        data: { roles: ['Owner', 'Admin'] },
        loadComponent: () =>
          import('./admin/team.component').then((module) => module.TeamComponent),
      },
      {
        path: 'schedule',
        canActivate: [roleGuard],
        data: { roles: ['Owner', 'Admin'] },
        loadComponent: () =>
          import('./admin/schedule.component').then((module) => module.ScheduleComponent),
      },
      {
        path: 'online-booking',
        canActivate: [roleGuard],
        data: { roles: ['Owner', 'Admin'] },
        loadComponent: () =>
          import('./admin/public-booking-settings.component').then(
            (module) => module.PublicBookingSettingsComponent,
          ),
      },
    ],
  },
  {
    path: '',
    loadComponent: () => import('./home/home.component').then((module) => module.HomeComponent),
  },
  { path: '**', redirectTo: '' },
];
