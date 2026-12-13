import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AgendamentoResponse, DisponibilidadeResponse, ServicoResponse } from './api.models';
import { AuthService } from '../login/auth.service';
import { DemoDataService } from './demo-data.service';

@Injectable({ providedIn: 'root' })
export class AgendaService {
  constructor(
    private readonly http: HttpClient,
    private readonly auth: AuthService,
    private readonly demo: DemoDataService
  ) {}

  listarServicos(): Observable<ServicoResponse[]> {
    if (environment.demoMode) {
      return of(this.demo.listarServicos());
    }
    return this.http.get<ServicoResponse[]>(`${environment.apiUrl}/api/servicos`);
  }

  disponibilidade(data: string, servicoId: string): Observable<DisponibilidadeResponse> {
    if (environment.demoMode) {
      return of({ data, horarios: this.demo.disponibilidade(data, servicoId) });
    }
    return this.http.get<DisponibilidadeResponse>(`${environment.apiUrl}/api/disponibilidade`, {
      params: { data, servicoId }
    });
  }

  historicoCliente(): Observable<AgendamentoResponse[]> {
    if (environment.demoMode) {
      return of(this.demo.historicoCliente());
    }
    return this.http.get<AgendamentoResponse[]>(`${environment.apiUrl}/api/agendamentos`);
  }

  criarAgendamento(payload: {
    servicoId: string;
    data: string;
    horario: string;
    telefoneContato: string;
    observacao?: string;
  }): Observable<AgendamentoResponse> {
    if (environment.demoMode) {
      const usuario = this.auth.getUsuarioLogado();
      try {
        const criado = this.demo.criarAgendamento({
          ...payload,
          clienteNome: usuario?.nome || 'Cliente Prévia'
        });
        return of(criado);
      } catch (e: any) {
        return throwError(() => new HttpErrorResponse({
          status: 400,
          error: { mensagem: e?.message || 'Não foi possível criar na prévia.' }
        }));
      }
    }
    return this.http.post<AgendamentoResponse>(`${environment.apiUrl}/api/agendamentos`, payload);
  }

  cancelarAgendamento(id: string): Observable<void> {
    if (environment.demoMode) {
      this.demo.cancelarAgendamento(id);
      return of(void 0);
    }
    return this.http.delete<void>(`${environment.apiUrl}/api/agendamentos/${id}`);
  }

  agendaBarbeiro(data: string): Observable<AgendamentoResponse[]> {
    if (environment.demoMode) {
      return of(this.demo.agendaBarbeiro(data));
    }
    return this.http.get<AgendamentoResponse[]>(`${environment.apiUrl}/api/barbeiro/agenda`, {
      params: { data }
    });
  }

  atualizarStatus(id: string, status: 'Concluido' | 'Cancelado'): Observable<void> {
    if (environment.demoMode) {
      this.demo.atualizarStatus(id, status);
      return of(void 0);
    }
    return this.http.patch<void>(`${environment.apiUrl}/api/barbeiro/agendamentos/${id}/status`, { status });
  }
}
