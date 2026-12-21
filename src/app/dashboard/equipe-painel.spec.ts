import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { EquipeApi } from '../core/equipe.api';
import { EquipePainel } from './equipe-painel';

describe('EquipePainel', () => {
  function montar(painel: () => ReturnType<EquipeApi['painel']>) {
    TestBed.configureTestingModule({
      imports: [EquipePainel],
      providers: [provideRouter([]), { provide: EquipeApi, useValue: { painel } }]
    });
    const fixture = TestBed.createComponent(EquipePainel);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('usa o painel expansível e apresenta os controles de convite para o titular', () => {
    const elemento = montar(() => of({
      podeAdministrar: true,
      membros: [{ id: '01', nome: 'Ana', email: 'ana@example.test', ativo: false, convitePendente: true }]
    }));
    const card = elemento.querySelector<HTMLDetailsElement>('details.painel-equipe');
    expect(card?.querySelector('summary')?.textContent).toContain('Equipe');
    expect(card?.open).toBe(false);
    expect(card?.querySelector('input[type="email"]')?.closest('label')?.textContent).toContain('E-mail');
    expect(card?.querySelector<HTMLButtonElement>('button[type="submit"]')?.disabled).toBe(true);
    expect(card?.querySelector('li')?.textContent).toContain('Aguardando ativação');
  });

  it('não renderiza o card quando a API informa que o usuário não é titular', () => {
    const elemento = montar(() => of({ podeAdministrar: false, membros: [] }));
    expect(elemento.querySelector('details')).toBeNull();
  });

  it('mantém a falha na consulta acessível', () => {
    const elemento = montar(() => throwError(() => new Error('Falha de rede')));
    expect(elemento.querySelector('[role="alert"]')?.textContent).toContain('Não foi possível verificar');
  });
});
