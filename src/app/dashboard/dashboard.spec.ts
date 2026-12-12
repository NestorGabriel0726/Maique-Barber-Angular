import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { DashboardComponent } from './dashboard';
import { AuthService } from '../login/auth.service';
import { AgendaService } from '../core/agenda.service';

describe('DashboardComponent', () => {
  let component: DashboardComponent;
  let fixture: ComponentFixture<DashboardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            getUsuarioLogado: () => ({ nome: 'Maique Barber', email: 'maique@barber.com', telefone: '(71) 99999-0000', papel: 'Barbeiro' }),
            isLogado: () => true,
            isBarbeiro: () => true,
            logout: () => undefined
          }
        },
        {
          provide: AgendaService,
          useValue: {
            agendaBarbeiro: () => of([]),
            atualizarStatus: () => of(void 0)
          }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
