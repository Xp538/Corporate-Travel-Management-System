
// every http request goes through this interceptor
// it attaches authorization header to the request
// it handles 401 Unauthorized response by redirecting to login page

import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { environment } from '../../../environments/environment';

export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const token = authService.token();

  const isApiUrl = req.url.startsWith(environment.apiUrl);

  let authReq = req;
  if (token && isApiUrl) {
    authReq = req.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`
      }
    });
  }

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        // Do not intercept 401 on login request itself
        if (!req.url.includes('/api/Auth/login')) {
          authService.logout('/auth/login');
        }
      }
      return throwError(() => error);
    })
  );
};

