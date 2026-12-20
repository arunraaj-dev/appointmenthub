import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const roleGuard: CanActivateFn = (route) => {
  const allowedRoles = route.data['roles'];
  if (!Array.isArray(allowedRoles)) return true;

  const auth = inject(AuthService);
  const router = inject(Router);
  const roleCode = auth.session()?.roleCode;

  return typeof roleCode === 'string' && allowedRoles.includes(roleCode)
    ? true
    : router.createUrlTree(['/app/overview']);
};
