import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { CatalogoService } from '../core/catalogo.service';
import { ServicosPainel } from './servicos-painel';

describe('ServicosPainel', () => {
  const inicial = { id: 'a', nome: 'Corte', preco: 30, duracaoMinutos: 30 };
  const novo = { id: 'b', nome: 'Barba', preco: 20, duracaoMinutos: 15, descricao: 'Acabamento' };

  function montar(falha = false) {
    const api = {
      listar: vi.fn(() => of([inicial])),
      criar: vi.fn(() => of(novo)),
      excluir: vi.fn(() => falha ? throwError(() => new Error('falha')) : of(undefined)),
      atualizar: vi.fn(() => of(undefined)),
    };
    TestBed.configureTestingModule({ imports: [ServicosPainel], providers: [{ provide: CatalogoService, useValue: api }] });
    const fixture = TestBed.createComponent(ServicosPainel);
    fixture.componentInstance.aoAbrir(true);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const clicar = (texto: string) => {
      const btn = [...el.querySelectorAll<HTMLButtonElement>('button')].find(b => b.textContent?.trim() === texto);
      expect(btn).toBeDefined();
      btn!.click();
      fixture.detectChanges();
    };
    return { fixture, api, el, clicar };
  }

  it('adiciona pelo formulário e atualiza a lista; confirmação explícita exclui apenas o escolhido', () => {
    const { fixture, api, el, clicar } = montar();
    clicar('Adicionar serviço');
    fixture.componentInstance.form.setValue({ nome: novo.nome, preco: novo.preco, duracaoMinutos: novo.duracaoMinutos, descricao: novo.descricao });
    fixture.detectChanges();
    clicar('Salvar');
    expect(api.criar).toHaveBeenCalledWith({ nome: novo.nome, preco: novo.preco, duracaoMinutos: novo.duracaoMinutos, descricao: novo.descricao });
    expect(el.textContent).toContain('Barba');
    el.querySelector<HTMLButtonElement>('[aria-label="Excluir Barba"]')!.click();
    fixture.detectChanges();
    expect(api.excluir).not.toHaveBeenCalled();
    clicar('Cancelar');
    expect(el.textContent).toContain('Barba');
    el.querySelector<HTMLButtonElement>('[aria-label="Excluir Barba"]')!.click();
    fixture.detectChanges();
    clicar('Confirmar exclusão');
    expect(api.excluir).toHaveBeenCalledWith('b');
    expect(el.querySelector('.lista-servicos')?.textContent).not.toContain('Barba');
    expect(el.textContent).toContain('reservas existentes foram preservadas');
  });

  it('mantém o serviço na lista se a exclusão falhar', () => {
    const { api, el, clicar } = montar(true);
    clicar('Excluir');
    clicar('Confirmar exclusão');
    expect(api.excluir).toHaveBeenCalledWith('a');
    expect(el.querySelector('.lista-servicos')?.textContent).toContain('Corte');
    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Não foi possível excluir');
  });
});
