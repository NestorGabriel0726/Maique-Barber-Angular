import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { EquipeApi } from '../core/equipe.api';
import { DisponibilidadeResponse } from '../core/api.models';

import { AgendamentoComponent } from './agendamento';
import { AuthService } from '../login/auth.service';
import { AgendaService } from '../core/agenda.service';

describe('AgendamentoComponent', () => {
  let component: AgendamentoComponent;
  let fixture: ComponentFixture<AgendamentoComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AgendamentoComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: EquipeApi, useValue: { profissionais: () => of([]) } },
        {
          provide: AuthService,
          useValue: {
            getUsuarioLogado: () => ({ nome: 'Demo', email: 'd@e.com', telefone: '(71) 99999-9999', papel: 'Cliente' }),
            isLogado: () => true,
            isCliente: () => true,
            atualizarPerfil: () => of({})
          }
        },
        {
          provide: AgendaService,
          useValue: {
            listarServicos: () => of([]),
            historicoCliente: () => of([]),
            disponibilidade: () => of({ data: '', horarios: [] }),
            criarAgendamento: () => of({}),
            cancelarAgendamento: () => of(void 0)
          }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(AgendamentoComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('rotula os dias do mês anterior ao abrir janeiro', () => {
    component.mesExibido = 0;
    component.anoExibido = 2027;
    component.gerarCalendario();
    expect(component.diasDoMes[0].dataString).toBe('2026-12-27');
    expect(component.rotuloDataCivil(component.diasDoMes[0].dataString)).toContain('dezembro de 2026');
  });

  it('descarta horários de uma consulta anterior ao trocar de barbeiro', () => {
    const titular = new Subject<DisponibilidadeResponse>();
    const colega = new Subject<DisponibilidadeResponse>();
    const agenda = TestBed.inject(AgendaService);
    const consultar = vi.spyOn(agenda, 'disponibilidade').mockReturnValueOnce(titular).mockReturnValueOnce(colega);
    component.profissionalId = 'titular';
    component.dataSelecionada = '2027-01-21';
    component.horarioSelecionado = '09:00';
    component.servicoSelecionado = { id: 'servico', nome: 'Corte', duracaoMinutos: 30, preco: 30 };
    component.carregarHorarios();
    const select = document.createElement('select');
    select.add(new Option('Ana', 'ana'));
    select.value = 'ana';
    select.addEventListener('change', evento => component.trocarProfissional(evento));
    select.dispatchEvent(new Event('change'));
    colega.next({ data: '2027-01-21', horarios: ['10:00'] });
    titular.next({ data: '2027-01-21', horarios: ['09:00'] });
    expect(consultar).toHaveBeenLastCalledWith('2027-01-21', 'servico', 'ana');
    expect(component.horariosDisponiveis).toEqual(['10:00']);
    expect(component.horarioSelecionado).toBe('');
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
