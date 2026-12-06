import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (solicitud, siguiente) => {
  if (!solicitud.url.startsWith('/api/')) {
    return siguiente(solicitud);
  }

  const auth = inject(AuthService);
  const revision = auth.revisionSesion;
  return siguiente(solicitud.clone({ withCredentials: true })).pipe(
    tap({
      error: (error: HttpErrorResponse) => {
        if (error.status === 401 && solicitud.url !== '/api/auth/login') {
          auth.rechazarSesion(revision);
        }
      },
    }),
  );
};
