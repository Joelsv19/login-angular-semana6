import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from './auth.service';

export const requiereSesion: CanActivateFn = () => {
  const router = inject(Router);
  return inject(AuthService).validarSesion().pipe(
    map((valida) => valida || router.createUrlTree(['/login'])),
  );
};

export const entrarSinSesion: CanActivateFn = () => {
  const router = inject(Router);
  return inject(AuthService).validarSesion().pipe(
    map((valida) => valida ? router.createUrlTree(['/bienvenida']) : true),
  );
};
