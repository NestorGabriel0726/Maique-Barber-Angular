import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { AgendamentoResponse, DisponibilidadeResponse, ServicoResponse } from './api.models';

@Injectable({ providedIn: 'root' })
export class AgendaService {
  constructor(private readonly http: HttpClient) {}

  listarServicos(): Observable<ServicoResponse[]> {
    return this.http.get<ServicoResponse[]>(`${environment.apiUrl}/api/servicos`);
  }

  disponibilidade(data: string, servicoId: string, barbeiroId?: string): Observable<DisponibilidadeResponse> {
    return this.http.get<DisponibilidadeResponse>(`${environment.apiUrl}/api/disponibilidade`, {
      params: { data, servicoId, ...(barbeiroId ? { barbeiroId } : {}) }
    });
  }

  historicoCliente(): Observable<AgendamentoResponse[]> {
    return this.http.get<AgendamentoResponse[]>(`${environment.apiUrl}/api/agendamentos`);
  }

  criarAgendamento(payload: {
    servicoId: string;
    barbeiroId?: string;
    data: string;
    horario: string;
    telefoneContato: string;
    observacao?: string;
  }): Observable<AgendamentoResponse> {
    return this.http.post<AgendamentoResponse>(`${environment.apiUrl}/api/agendamentos`, payload);
  }

  cancelarAgendamento(id: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/api/agendamentos/${id}`);
  }

  agendaBarbeiro(data: string): Observable<AgendamentoResponse[]> {
    return this.http.get<AgendamentoResponse[]>(`${environment.apiUrl}/api/barbeiro/agenda`, {
      params: { data }
    });
  }

  atualizarStatus(id: string, status: 'Concluido' | 'Cancelado'): Observable<void> {
    return this.http.patch<void>(`${environment.apiUrl}/api/barbeiro/agendamentos/${id}/status`, { status });
  }
}
