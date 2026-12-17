import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { SEM_AUTENTICACAO } from './auth.interceptor';

export interface PeriodoExpediente {
  inicio: string;
  fim: string;
}

export interface DiaExpediente {
  diaSemana: number;
  periodos: PeriodoExpediente[];
}

export interface Folga {
  id: string;
  data: string;
  motivo?: string | null;
}

export interface Horarios {
  expediente: DiaExpediente[];
  folgas: Folga[];
}

export const DIAS_DA_SEMANA = ['Domingo', 'Segunda', 'Terça', 'Quarta', 'Quinta', 'Sexta', 'Sábado'];

@Injectable({ providedIn: 'root' })
export class HorariosService {
  private readonly http = inject(HttpClient);
  private readonly adminUrl = `${environment.apiUrl}/api/barbeiro/horarios`;

  expedientePublico() {
    return this.http.get<DiaExpediente[]>(`${environment.apiUrl}/api/expediente`, {
      context: new HttpContext().set(SEM_AUTENTICACAO, true),
    });
  }

  listar() {
    return this.http.get<Horarios>(this.adminUrl);
  }

  salvarExpediente(dia: number, periodos: PeriodoExpediente[]) {
    return this.http.put<void>(`${this.adminUrl}/expediente/${dia}`, { periodos });
  }

  adicionarFolga(data: string, motivo: string) {
    return this.http.post<Folga>(`${this.adminUrl}/folgas`, { data, motivo });
  }

  removerFolga(id: string) {
    return this.http.delete<void>(`${this.adminUrl}/folgas/${id}`);
  }
}
