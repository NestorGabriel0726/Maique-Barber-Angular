import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from '../login/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  // Prévia isolada: bloqueia qualquer chamada HTTP de dados (não usa API real).
  if (environment.demoMode) {
    return throwError(() => new HttpErrorResponse({
      status: 0,
      statusText: 'Prévia de demonstração: API desligada'
    }));
  }

  const auth = inject(AuthService);
  const token = auth.getToken();
  if (!token) {
    return next(req);
  }
  return next(req.clone({
    setHeaders: { Authorization: `Bearer ${token}` }
  }));
};
