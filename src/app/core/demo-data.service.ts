import { Inject, Injectable, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AgendamentoResponse, ServicoResponse } from './api.models';
import { hojeNaBarbearia } from './data-civil';

const DEMO_HISTORICO_KEY = 'maique_barber_demo_historico_cliente';
const DEMO_AGENDA_KEY = 'maique_barber_demo_agenda_barbeiro';

/** Credenciais fictícias — apenas no build/serve com configuration=demo. */
export const DEMO_CREDENCIAIS = {
  cliente: {
    email: 'cliente.previa@demo.local',
    senha: 'DemoCliente1',
    nome: 'Cliente Prévia',
    telefone: '(71) 98888-1111',
    id: 'demo-cliente-1'
  },
  barbeiro: {
    email: 'barbeiro.previa@demo.local',
    senha: 'DemoBarbeiro1',
    nome: 'Maique Barber',
    telefone: '(71) 99999-0000',
    id: 'demo-barbeiro-1'
  }
} as const;

@Injectable({ providedIn: 'root' })
export class DemoDataService {
  private readonly isBrowser: boolean;

  readonly servicos: ServicoResponse[] = [
    { id: 'demo-svc-1', nome: 'Corte Classic', preco: 25, duracaoMinutos: 30 },
    { id: 'demo-svc-2', nome: 'Corte Navalhado', preco: 30, duracaoMinutos: 40 },
    { id: 'demo-svc-3', nome: 'Corte na Tesoura', preco: 30, duracaoMinutos: 45 },
    { id: 'demo-svc-4', nome: 'Combo Maique Barber', preco: 35, duracaoMinutos: 60 },
    { id: 'demo-svc-5', nome: 'Luzes / Reflexo', preco: 50, duracaoMinutos: 90 },
    { id: 'demo-svc-6', nome: 'Platinado', preco: 70, duracaoMinutos: 120 }
  ];

  constructor(@Inject(PLATFORM_ID) platformId: Object) {
    this.isBrowser = isPlatformBrowser(platformId);
    this.garantirSeed();
  }

  listarServicos(): ServicoResponse[] {
    return [...this.servicos];
  }

  disponibilidade(data: string, servicoId: string): string[] {
    const servico = this.servicos.find(s => s.id === servicoId);
    if (!servico) return [];

    const d = new Date(`${data}T12:00:00`);
    const dia = d.getDay(); // 0 dom … 6 sáb
    if (dia === 0 || dia === 1) return [];

    const ocupados = this.todosAgendamentosAtivos()
      .filter(a => a.data === data)
      .map(a => a.horario);

    const slots: string[] = [];
    for (const bloco of [
      { ini: 9 * 60, fim: 12 * 60 },
      { ini: 13 * 60, fim: 19 * 60 }
    ]) {
      for (let m = bloco.ini; m + servico.duracaoMinutos <= bloco.fim; m += 30) {
        const hh = `${Math.floor(m / 60)}`.padStart(2, '0');
        const mm = `${m % 60}`.padStart(2, '0');
        const hora = `${hh}:${mm}`;
        if (!ocupados.includes(hora) && data >= hojeNaBarbearia()) {
          slots.push(hora);
        }
      }
    }
    return slots;
  }

  historicoCliente(): AgendamentoResponse[] {
    return this.lerLista(DEMO_HISTORICO_KEY).sort((a, b) =>
      `${b.data}${b.horario}`.localeCompare(`${a.data}${a.horario}`)
    );
  }

  agendaBarbeiro(data: string): AgendamentoResponse[] {
    return this.lerLista(DEMO_AGENDA_KEY)
      .filter(a => a.data === data)
      .sort((a, b) => a.horario.localeCompare(b.horario));
  }

  criarAgendamento(payload: {
    servicoId: string;
    data: string;
    horario: string;
    telefoneContato: string;
    observacao?: string;
    clienteNome: string;
  }): AgendamentoResponse {
    const servico = this.servicos.find(s => s.id === payload.servicoId);
    if (!servico) throw new Error('Serviço não encontrado na prévia.');

    const criado: AgendamentoResponse = {
      id: `demo-ag-${cryptoRandom()}`,
      servicoNome: servico.nome,
      preco: servico.preco,
      duracaoMinutos: servico.duracaoMinutos,
      data: payload.data,
      horario: payload.horario,
      status: 'Pendente',
      telefoneContato: payload.telefoneContato,
      observacao: payload.observacao ?? null,
      clienteNome: payload.clienteNome,
      clienteId: DEMO_CREDENCIAIS.cliente.id
    };

    const historico = this.lerLista(DEMO_HISTORICO_KEY);
    historico.unshift(criado);
    this.gravarLista(DEMO_HISTORICO_KEY, historico);

    const agenda = this.lerLista(DEMO_AGENDA_KEY);
    agenda.push(criado);
    this.gravarLista(DEMO_AGENDA_KEY, agenda);

    return criado;
  }

  cancelarAgendamento(id: string): void {
    this.atualizarStatusLocal(id, 'Cancelado');
  }

  atualizarStatus(id: string, status: 'Concluido' | 'Cancelado'): void {
    this.atualizarStatusLocal(id, status === 'Concluido' ? 'Concluído' : 'Cancelado');
  }

  /** Expõe o seed para o login demo (idempotente). */
  garantirSeedPublico(): void {
    this.garantirSeed();
  }

  limparSessaoDados(): void {
    if (!this.isBrowser) return;
    localStorage.removeItem(DEMO_HISTORICO_KEY);
    localStorage.removeItem(DEMO_AGENDA_KEY);
    this.garantirSeed();
  }

  private atualizarStatusLocal(id: string, status: AgendamentoResponse['status']): void {
    const patch = (lista: AgendamentoResponse[]) =>
      lista.map(a => (a.id === id ? { ...a, status } : a));

    this.gravarLista(DEMO_HISTORICO_KEY, patch(this.lerLista(DEMO_HISTORICO_KEY)));
    this.gravarLista(DEMO_AGENDA_KEY, patch(this.lerLista(DEMO_AGENDA_KEY)));
  }

  private todosAgendamentosAtivos(): AgendamentoResponse[] {
    const map = new Map<string, AgendamentoResponse>();
    for (const a of [...this.lerLista(DEMO_HISTORICO_KEY), ...this.lerLista(DEMO_AGENDA_KEY)]) {
      map.set(a.id, a);
    }
    return [...map.values()].filter(a => a.status === 'Pendente' || a.status === 'Concluído');
  }

  private garantirSeed(): void {
    if (!this.isBrowser) return;
    if (!localStorage.getItem(DEMO_HISTORICO_KEY) || !localStorage.getItem(DEMO_AGENDA_KEY)) {
      const hoje = hojeNaBarbearia();
      const amanha = somarDias(hoje, 1);
      const depois = somarDias(hoje, 2);

      const historico: AgendamentoResponse[] = [
        {
          id: 'demo-hist-1',
          servicoNome: 'Corte Classic',
          preco: 25,
          duracaoMinutos: 30,
          data: amanha,
          horario: '10:00',
          status: 'Pendente',
          telefoneContato: DEMO_CREDENCIAIS.cliente.telefone,
          observacao: 'Exemplo de reserva futura',
          clienteNome: DEMO_CREDENCIAIS.cliente.nome,
          clienteId: DEMO_CREDENCIAIS.cliente.id
        },
        {
          id: 'demo-hist-2',
          servicoNome: 'Combo Maique Barber',
          preco: 35,
          duracaoMinutos: 60,
          data: somarDias(hoje, -3),
          horario: '15:00',
          status: 'Concluído',
          telefoneContato: DEMO_CREDENCIAIS.cliente.telefone,
          observacao: null,
          clienteNome: DEMO_CREDENCIAIS.cliente.nome,
          clienteId: DEMO_CREDENCIAIS.cliente.id
        },
        {
          id: 'demo-hist-3',
          servicoNome: 'Corte Navalhado',
          preco: 30,
          duracaoMinutos: 40,
          data: somarDias(hoje, -10),
          horario: '11:30',
          status: 'Cancelado',
          telefoneContato: DEMO_CREDENCIAIS.cliente.telefone,
          observacao: 'Cancelamento de exemplo',
          clienteNome: DEMO_CREDENCIAIS.cliente.nome,
          clienteId: DEMO_CREDENCIAIS.cliente.id
        }
      ];

      const agenda: AgendamentoResponse[] = [
        {
          id: 'demo-ag-hoje-1',
          servicoNome: 'Corte Classic',
          preco: 25,
          duracaoMinutos: 30,
          data: hoje,
          horario: '09:00',
          status: 'Concluído',
          telefoneContato: '(71) 97777-1001',
          observacao: null,
          clienteNome: 'João Exemplo',
          clienteId: 'demo-cli-a'
        },
        {
          id: 'demo-ag-hoje-2',
          servicoNome: 'Combo Maique Barber',
          preco: 35,
          duracaoMinutos: 60,
          data: hoje,
          horario: '10:30',
          status: 'Pendente',
          telefoneContato: '(71) 97777-1002',
          observacao: 'Prefere máquina 2',
          clienteNome: 'Carlos Demo',
          clienteId: 'demo-cli-b'
        },
        {
          id: 'demo-ag-hoje-3',
          servicoNome: 'Corte na Tesoura',
          preco: 30,
          duracaoMinutos: 45,
          data: hoje,
          horario: '14:00',
          status: 'Pendente',
          telefoneContato: DEMO_CREDENCIAIS.cliente.telefone,
          observacao: 'Mesmo cliente da prévia',
          clienteNome: DEMO_CREDENCIAIS.cliente.nome,
          clienteId: DEMO_CREDENCIAIS.cliente.id
        },
        {
          id: 'demo-ag-hoje-4',
          servicoNome: 'Luzes / Reflexo',
          preco: 50,
          duracaoMinutos: 90,
          data: hoje,
          horario: '16:00',
          status: 'Cancelado',
          telefoneContato: '(71) 97777-1004',
          observacao: null,
          clienteNome: 'Pedro Sample',
          clienteId: 'demo-cli-c'
        },
        {
          id: 'demo-ag-amanha-1',
          servicoNome: 'Corte Classic',
          preco: 25,
          duracaoMinutos: 30,
          data: amanha,
          horario: '10:00',
          status: 'Pendente',
          telefoneContato: DEMO_CREDENCIAIS.cliente.telefone,
          observacao: 'Exemplo de reserva futura',
          clienteNome: DEMO_CREDENCIAIS.cliente.nome,
          clienteId: DEMO_CREDENCIAIS.cliente.id
        },
        {
          id: 'demo-ag-depois-1',
          servicoNome: 'Platinado',
          preco: 70,
          duracaoMinutos: 120,
          data: depois,
          horario: '13:00',
          status: 'Pendente',
          telefoneContato: '(71) 97777-2001',
          observacao: null,
          clienteNome: 'Rafael Preview',
          clienteId: 'demo-cli-d'
        }
      ];

      this.gravarLista(DEMO_HISTORICO_KEY, historico);
      this.gravarLista(DEMO_AGENDA_KEY, agenda);
    }
  }

  private lerLista(key: string): AgendamentoResponse[] {
    if (!this.isBrowser) return [];
    try {
      const raw = localStorage.getItem(key);
      return raw ? JSON.parse(raw) as AgendamentoResponse[] : [];
    } catch {
      return [];
    }
  }

  private gravarLista(key: string, lista: AgendamentoResponse[]): void {
    if (!this.isBrowser) return;
    localStorage.setItem(key, JSON.stringify(lista));
  }
}

function somarDias(iso: string, dias: number): string {
  const d = new Date(`${iso}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() + dias);
  return d.toISOString().slice(0, 10);
}

function cryptoRandom(): string {
  if (typeof crypto !== 'undefined' && 'randomUUID' in crypto) {
    return crypto.randomUUID().slice(0, 8);
  }
  return Math.random().toString(36).slice(2, 10);
}
