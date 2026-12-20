import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthService).accessToken;
  const isProtectedApiRequest =
    request.url.startsWith('/api/') &&
    !request.url.startsWith('/api/public/') &&
    !request.url.startsWith('/api/auth/');

  if (!token || !isProtectedApiRequest) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
