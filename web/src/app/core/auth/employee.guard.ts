import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from './auth.service';

export const employeeGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.accessToken()) {
    return router.createUrlTree(['/login']);
  }

  return auth.profile().pipe(
    map((profile) => profile.role === 'Employee' ? true : router.createUrlTree(['/profile'])),
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401) {
        auth.logout();
        return of(router.createUrlTree(['/login']));
      }

      return of(router.createUrlTree(['/profile']));
    }),
  );
};
