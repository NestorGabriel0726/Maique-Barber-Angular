import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { AtualizarServicoRequest, ServicoPublicoResponse } from './api.models';
import { SEM_AUTENTICACAO } from './auth.interceptor';

@Injectable({ providedIn: 'root' })
export class CatalogoService {
  private readonly http = inject(HttpClient);

  listar() {
    return this.http.get<ServicoPublicoResponse[]>(`${environment.apiUrl}/api/servicos/catalogo`, {
      context: new HttpContext().set(SEM_AUTENTICACAO, true),
    });
  }

  atualizar(id: string, dados: AtualizarServicoRequest) {
    return this.http.put<void>(`${environment.apiUrl}/api/barbeiro/servicos/${id}`, dados);
  }

  criar(dados: AtualizarServicoRequest & { descricao?: string }) {
    return this.http.post<ServicoPublicoResponse>(`${environment.apiUrl}/api/barbeiro/servicos`, dados);
  }

  excluir(id: string) {
    return this.http.delete<void>(`${environment.apiUrl}/api/barbeiro/servicos/${id}`);
  }
}
