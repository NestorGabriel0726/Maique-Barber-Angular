import { HttpContextToken, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from '../login/auth.service';

export const SEM_AUTENTICACAO = new HttpContextToken(() => false);

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.context.get(SEM_AUTENTICACAO)) return next(req);
  const auth = inject(AuthService);
  const token = auth.getToken();
  if (!token) {
    return next(req);
  }
  return next(req.clone({
    setHeaders: { Authorization: `Bearer ${token}` }
  }));
};
