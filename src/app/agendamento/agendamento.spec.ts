import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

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

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
