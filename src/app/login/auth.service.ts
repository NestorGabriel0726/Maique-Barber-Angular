import { Injectable, Inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { PapelUsuario, PerfilResponse, TokenResponse } from '../core/api.models';
import { DEMO_CREDENCIAIS, DemoDataService } from '../core/demo-data.service';

const TOKEN_KEY = 'maique_barber_token';
const USER_KEY = 'maique_barber_usuario';
const DEMO_FLAG_KEY = 'maique_barber_demo_sessao';

export interface SessaoUsuario {
  nome: string;
  email: string;
  telefone: string;
  papel: PapelUsuario;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly isBrowser: boolean;

  constructor(
    @Inject(PLATFORM_ID) platformId: Object,
    private readonly http: HttpClient,
    private readonly demoData: DemoDataService
  ) {
    this.isBrowser = isPlatformBrowser(platformId);
  }

  get isDemoMode(): boolean {
    return !!environment.demoMode;
  }

  isLogado(): boolean {
    return !!this.getToken();
  }

  getToken(): string | null {
    if (!this.isBrowser) return null;
    return localStorage.getItem(TOKEN_KEY);
  }

  getUsuarioLogado(): SessaoUsuario | null {
    if (!this.isBrowser) return null;
    const raw = localStorage.getItem(USER_KEY);
    return raw ? JSON.parse(raw) as SessaoUsuario : null;
  }

  isBarbeiro(): boolean {
    return this.getUsuarioLogado()?.papel === 'Barbeiro';
  }

  isCliente(): boolean {
    return this.getUsuarioLogado()?.papel === 'Cliente';
  }

  login(email: string, senha: string): Observable<TokenResponse> {
    if (this.isDemoMode) {
      return this.loginDemo(email, senha);
    }
    return this.http.post<TokenResponse>(`${environment.apiUrl}/api/auth/login`, { email, senha }).pipe(
      tap(res => this.persistirSessao(res, false))
    );
  }

  cadastrar(payload: { nome: string; email: string; telefone: string; senha: string }): Observable<TokenResponse> {
    if (this.isDemoMode) {
      return throwError(() => new HttpErrorResponse({
        status: 403,
        error: { mensagem: 'Cadastro desativado na prévia. Use as credenciais fictícias exibidas na tela.' }
      }));
    }
    return this.http.post<TokenResponse>(`${environment.apiUrl}/api/auth/register`, payload).pipe(
      tap(res => this.persistirSessao(res, false))
    );
  }

  obterPerfil(): Observable<PerfilResponse> {
    if (this.isDemoMode) {
      const u = this.getUsuarioLogado();
      if (!u) {
        return throwError(() => new HttpErrorResponse({ status: 401, error: { mensagem: 'Sessão demo inexistente.' } }));
      }
      const id = u.papel === 'Barbeiro' ? DEMO_CREDENCIAIS.barbeiro.id : DEMO_CREDENCIAIS.cliente.id;
      return of({ id, nome: u.nome, email: u.email, telefone: u.telefone, papel: u.papel });
    }
    return this.http.get<PerfilResponse>(`${environment.apiUrl}/api/clientes/me`);
  }

  atualizarPerfil(nome: string, telefone: string): Observable<PerfilResponse> {
    if (this.isDemoMode) {
      const atual = this.getUsuarioLogado();
      if (!atual || atual.papel !== 'Cliente') {
        return throwError(() => new HttpErrorResponse({ status: 403, error: { mensagem: 'Perfil indisponível na prévia.' } }));
      }
      const perfil: PerfilResponse = {
        id: DEMO_CREDENCIAIS.cliente.id,
        nome: nome.trim(),
        email: atual.email,
        telefone,
        papel: 'Cliente'
      };
      this.salvarUsuario({ ...atual, nome: perfil.nome, telefone: perfil.telefone });
      return of(perfil);
    }
    return this.http.put<PerfilResponse>(`${environment.apiUrl}/api/clientes/me`, { nome, telefone }).pipe(
      tap(perfil => {
        const atual = this.getUsuarioLogado();
        if (atual) {
          this.salvarUsuario({
            ...atual,
            nome: perfil.nome,
            telefone: perfil.telefone
          });
        }
      })
    );
  }

  fazerLogout(): void {
    if (!this.isBrowser) return;
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    localStorage.removeItem(DEMO_FLAG_KEY);
  }

  logout(): void {
    this.fazerLogout();
  }

  private loginDemo(email: string, senha: string): Observable<TokenResponse> {
    const e = email.trim().toLowerCase();
    const c = DEMO_CREDENCIAIS.cliente;
    const b = DEMO_CREDENCIAIS.barbeiro;

    if (e === c.email && senha === c.senha) {
      const res: TokenResponse = {
        token: 'demo-token-cliente',
        nome: c.nome,
        email: c.email,
        telefone: c.telefone,
        papel: 'Cliente'
      };
      this.persistirSessao(res, true);
      return of(res);
    }

    if (e === b.email && senha === b.senha) {
      const res: TokenResponse = {
        token: 'demo-token-barbeiro',
        nome: b.nome,
        email: b.email,
        telefone: b.telefone,
        papel: 'Barbeiro'
      };
      this.persistirSessao(res, true);
      return of(res);
    }

    return throwError(() => new HttpErrorResponse({
      status: 401,
      error: { mensagem: 'Use apenas as credenciais fictícias da prévia (cliente ou barbeiro).' }
    }));
  }

  private persistirSessao(res: TokenResponse, demo: boolean): void {
    if (!this.isBrowser) return;
    localStorage.setItem(TOKEN_KEY, res.token);
    this.salvarUsuario({
      nome: res.nome,
      email: res.email,
      telefone: res.telefone,
      papel: res.papel
    });
    if (demo) {
      localStorage.setItem(DEMO_FLAG_KEY, '1');
      // Garante dados de exemplo disponíveis ao entrar
      this.demoData.garantirSeedPublico();
    } else {
      localStorage.removeItem(DEMO_FLAG_KEY);
    }
  }

  private salvarUsuario(usuario: SessaoUsuario): void {
    localStorage.setItem(USER_KEY, JSON.stringify(usuario));
  }
}
