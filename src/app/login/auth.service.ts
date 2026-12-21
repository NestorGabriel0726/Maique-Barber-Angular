import { Injectable, Inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { PapelUsuario, PerfilResponse, TokenResponse } from '../core/api.models';

const TOKEN_KEY = 'maique_barber_token';
const USER_KEY = 'maique_barber_usuario';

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
    private readonly http: HttpClient
  ) {
    this.isBrowser = isPlatformBrowser(platformId);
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
    return this.http.post<TokenResponse>(`${environment.apiUrl}/api/auth/login`, { email, senha }).pipe(
      tap(res => this.persistirSessao(res))
    );
  }

  cadastrar(payload: { nome: string; email: string; telefone: string; senha: string }): Observable<TokenResponse> {
    return this.http.post<TokenResponse>(`${environment.apiUrl}/api/auth/register`, payload).pipe(
      tap(res => this.persistirSessao(res))
    );
  }

  obterPerfil(): Observable<PerfilResponse> {
    return this.http.get<PerfilResponse>(`${environment.apiUrl}/api/clientes/me`);
  }

  atualizarPerfil(nome: string, telefone: string): Observable<PerfilResponse> {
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

  sincronizarPerfil(perfil: PerfilResponse): void {
    const atual = this.getUsuarioLogado();
    if (!atual) return;
    this.salvarUsuario({ ...atual, nome: perfil.nome, telefone: perfil.telefone });
  }

  fazerLogout(): void {
    if (!this.isBrowser) return;
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
  }

  logout(): void {
    this.fazerLogout();
  }

  private persistirSessao(res: TokenResponse): void {
    if (!this.isBrowser) return;
    localStorage.setItem(TOKEN_KEY, res.token);
    this.salvarUsuario({
      nome: res.nome,
      email: res.email,
      telefone: res.telefone,
      papel: res.papel
    });
  }

  private salvarUsuario(usuario: SessaoUsuario): void {
    localStorage.setItem(USER_KEY, JSON.stringify(usuario));
  }
}
