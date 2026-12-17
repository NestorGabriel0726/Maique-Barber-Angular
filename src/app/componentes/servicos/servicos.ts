import { afterNextRender, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CatalogoService } from '../../core/catalogo.service';
import { ServicoPublicoResponse } from '../../core/api.models';

@Component({
  selector: 'app-servicos',
  standalone: true,
  templateUrl: './servicos.html',
  styleUrl: './servicos.css',
})
export class Servicos {
  private readonly catalogo = inject(CatalogoService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
  readonly servicos = signal<ServicoPublicoResponse[]>([]);
  readonly estado = signal<'carregando' | 'pronto' | 'erro'>('carregando');

  constructor() {
    // A página estática não precisa de um banco acessível durante a compilação.
    afterNextRender(() => this.carregar());
  }

  carregar() {
    this.estado.set('carregando');
    this.catalogo.listar().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (lista) => {
        this.servicos.set(lista);
        this.estado.set('pronto');
      },
      error: () => this.estado.set('erro'),
    });
  }

  formatarPreco(preco: number) {
    return this.moeda.format(preco);
  }
}
