import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from '../login/auth.service';

export const SEM_AUTENTICACAO = new HttpContextToken(() => false);

const rotaPrivada = /^\/(?:conta|agendamentos|barbeiro|clientes|disponibilidade)(?:[/?#]|$)/;
const telaPrivada = /^\/(?:dashboard|agendamento|minha-conta)(?:[/?#]|$)/;

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const prefixo = `${environment.apiUrl}/api`;
  if (req.context.get(SEM_AUTENTICACAO) || !req.url.startsWith(prefixo + '/')) return next(req);
  const auth = inject(AuthService);
  const token = auth.getToken();
  if (!token) return next(req);
  const aoPainel = rotaPrivada.test(req.url.slice(prefixo.length));
  const router = aoPainel ? inject(Router) : null;

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((err: unknown) => {
      // Não deixe uma resposta antiga derrubar uma sessão iniciada depois dela.
      if (aoPainel && err instanceof HttpErrorResponse && err.status === 401 && auth.getToken() === token) {
        auth.logout();
        if (router && telaPrivada.test(router.url))
          void router.navigate(['/login'], { replaceUrl: true, queryParams: { sessaoExpirada: 1 } });
      }
      return throwError(() => err);
    })
  );
};
