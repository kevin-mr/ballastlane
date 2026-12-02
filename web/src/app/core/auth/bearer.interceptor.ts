import { DOCUMENT } from '@angular/common';
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

const apiOrigins = new Set([
  new URL(environment.authApiBaseUrl).origin,
  new URL(environment.leaveApiBaseUrl).origin,
]);

export const bearerInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthService).accessToken();
  const baseUrl = inject(DOCUMENT).baseURI;

  if (!token || !URL.canParse(request.url, baseUrl)) {
    return next(request);
  }

  const url = new URL(request.url, baseUrl);
  if ((url.protocol !== 'http:' && url.protocol !== 'https:') || !apiOrigins.has(url.origin)) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: 'Bearer ' + token } }));
};
