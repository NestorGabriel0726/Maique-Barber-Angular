import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { environment } from '../../environments/environment';
import { AuthService } from '../login/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor diante de uma sessão revogada', () => {
  let token: string | null;
  const logout = vi.fn(() => { token = null; });
  const navigate = vi.fn();
  const conta = `${environment.apiUrl}/api/conta`;

  beforeEach(() => {
    vi.clearAllMocks();
    token = 'sessao-antiga';
    TestBed.configureTestingModule({ providers: [
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: { getToken: () => token, logout } },
      { provide: Router, useValue: { url: '/minha-conta', navigate } }
    ] });
  });
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('limpa a sessão revogada sem redirecionar duas vezes', () => {
    const http = TestBed.inject(HttpClient);
    http.get(conta).subscribe({ error: () => {} });
    http.get(conta).subscribe({ error: () => {} });
    for (const req of TestBed.inject(HttpTestingController).match(conta))
      req.flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(logout).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith(['/login'], { replaceUrl: true, queryParams: { sessaoExpirada: 1 } });
  });

  it('não encerra uma sessão nova por causa de uma resposta antiga', () => {
    TestBed.inject(HttpClient).get(conta).subscribe({ error: () => {} });
    const req = TestBed.inject(HttpTestingController).expectOne(conta);
    expect(req.request.headers.get('Authorization')).toBe('Bearer sessao-antiga');
    token = 'sessao-nova';
    req.flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(logout).not.toHaveBeenCalled();
    expect(navigate).not.toHaveBeenCalled();
  });
});
