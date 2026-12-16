import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.getSession() || (await auth.validarSesion())) {
    return true;
  }

  return router.createUrlTree(['/login']);
};

export const loginRedirectGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.getSession() || (await auth.validarSesion())) {
    return router.createUrlTree(['/admin']);
  }

  return true;
};
