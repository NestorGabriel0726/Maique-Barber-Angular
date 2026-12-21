import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';

export interface Profissional { id: string; nome: string; }
export interface MembroEquipe extends Profissional { email: string; ativo: boolean; convitePendente: boolean; }
export interface Convite { id: string; codigo: string; expiraEm: string; }

@Injectable({providedIn: 'root'})
export class EquipeApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api`;
  private readonly equipe = `${this.url}/barbeiro/equipe`;
  profissionais() { return this.http.get<Profissional[]>(`${this.url}/profissionais`); }
  painel() { return this.http.get<{ podeAdministrar: boolean; membros: MembroEquipe[] }>(this.equipe); }
  criar(nome: string, email: string) { return this.http.post<Convite>(this.equipe, { nome, email }); }
  renovar(id: string) { return this.http.post<Convite>(`${this.equipe}/${id}/convite`, {}); }
  atualizar(id: string, ativo: boolean) { return this.http.patch<void>(`${this.equipe}/${id}`, { ativo }); }
  aceitar(codigo: string, senha: string) { return this.http.post<void>(`${this.url}/auth/convites/aceitar`, { codigo, senha }); }
}
