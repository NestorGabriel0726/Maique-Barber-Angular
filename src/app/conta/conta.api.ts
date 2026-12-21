import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { PerfilResponse } from '../core/api.models';
import { SEM_AUTENTICACAO } from '../core/auth.interceptor';

@Injectable({ providedIn: 'root' })
export class ContaApi {
  private readonly http = inject(HttpClient);
  private readonly conta = `${environment.apiUrl}/api/conta`;
  private readonly publico = `${environment.apiUrl}/api/auth/conta`;

  obter() { return this.http.get<PerfilResponse>(this.conta); }
  salvar(nome: string, telefone: string) {
    return this.http.put<PerfilResponse>(this.conta, { nome, telefone });
  }
  trocarSenha(senhaAtual: string, novaSenha: string) {
    return this.http.put<void>(`${this.conta}/senha`, { senhaAtual, novaSenha });
  }
  solicitarEmail(senhaAtual: string, novoEmail: string) {
    return this.http.post<void>(`${this.conta}/email`, { senhaAtual, novoEmail });
  }
  recuperarSenha(email: string) {
    return this.postPublico('recuperar-senha', { email });
  }
  redefinirSenha(codigo: string, novaSenha: string) {
    return this.postPublico('redefinir-senha', { codigo, novaSenha });
  }
  confirmarEmail(codigo: string) {
    return this.postPublico('confirmar-email', { codigo });
  }
  private postPublico(acao: 'recuperar-senha' | 'redefinir-senha' | 'confirmar-email', dados: object) {
    return this.http.post<void>(`${this.publico}/${acao}`, dados, {
      context: new HttpContext().set(SEM_AUTENTICACAO, true)
    });
  }
}
