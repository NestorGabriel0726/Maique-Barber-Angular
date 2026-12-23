import { NgTemplateOutlet } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CatalogoService } from '../core/catalogo.service';
import { ServicoPublicoResponse } from '../core/api.models';

@Component({
  selector: 'app-servicos-painel',
  imports: [ReactiveFormsModule, NgTemplateOutlet],
  templateUrl: './servicos-painel.html',
  styleUrl: './servicos-painel.css',
})
export class ServicosPainel {
  private readonly catalogo = inject(CatalogoService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

  readonly servicos = signal<ServicoPublicoResponse[]>([]);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erro = signal('');
  readonly aviso = signal('');
  readonly editando = signal<string | null>(null);
  readonly criando = signal(false);
  readonly exclusaoPendente = signal<ServicoPublicoResponse | null>(null);
  readonly form = new FormGroup({
    nome: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
    preco: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(99999999.99)]),
    descricao: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(240)] }),
    duracaoMinutos: new FormControl<number | null>(null, [Validators.required, Validators.min(1), Validators.max(1440)]),
  });

  private carregado = false;

  aoAbrir(aberto: boolean) {
    if (aberto && !this.carregado) this.carregar();
  }

  carregar() {
    if (this.carregando() || this.salvando()) return;
    this.erro.set('');
    this.carregando.set(true);
    this.catalogo.listar().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (lista) => {
        this.servicos.set(lista);
        this.carregado = true;
        this.carregando.set(false);
      },
      error: () => {
        this.erro.set('Não foi possível carregar os serviços.');
        this.carregando.set(false);
      },
    });
  }

  editar(servico: ServicoPublicoResponse) {
    this.erro.set('');
    this.aviso.set('');
    this.form.reset({ nome: servico.nome, preco: servico.preco, duracaoMinutos: servico.duracaoMinutos, descricao: '' });
    this.editando.set(servico.id);
  }

  novo() {
    if (this.salvando() || this.carregando()) return;
    this.erro.set('');
    this.aviso.set('');
    this.form.reset();
    this.criando.set(true);
  }

  pedirExclusao(servico: ServicoPublicoResponse) {
    this.erro.set('');
    this.aviso.set('');
    this.exclusaoPendente.set(servico);
  }

  cancelarExclusao() {
    this.exclusaoPendente.set(null);
    this.erro.set('');
  }

  confirmarExclusao() {
    const servico = this.exclusaoPendente();
    if (!servico || this.salvando()) return;
    this.erro.set('');
    this.salvando.set(true);
    this.catalogo.excluir(servico.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.servicos.update(lista => lista.filter(s => s.id !== servico.id));
        this.exclusaoPendente.set(null);
        this.aviso.set('Serviço retirado do catálogo. As reservas existentes foram preservadas.');
        this.salvando.set(false);
      },
      error: err => {
        this.erro.set(err?.error?.mensagem || 'Não foi possível excluir o serviço.');
        this.salvando.set(false);
      },
    });
  }

  cancelar() {
    this.criando.set(false);
    this.editando.set(null);
    this.erro.set('');
  }

  salvar() {
    const id = this.editando();
    if ((!id && !this.criando()) || this.salvando()) return;
    const { nome, preco, duracaoMinutos, descricao } = this.form.getRawValue();
    const nomeLimpo = nome.trim();
    if (this.form.invalid || !nomeLimpo || preco == null || duracaoMinutos == null ||
        !/^\d+(?:\.\d{1,2})?$/.test(String(preco)) || !Number.isInteger(duracaoMinutos)) {
      this.erro.set('Informe um nome, um preço com até duas casas decimais e uma duração inteira.');
      return;
    }

    this.erro.set('');
    this.salvando.set(true);
    const dados = { nome: nomeLimpo, preco, duracaoMinutos };
    if (this.criando()) {
      this.catalogo.criar({ ...dados, descricao: descricao.trim() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: servico => {
          this.servicos.update(lista => this.ordenar([...lista, servico]));
          this.criando.set(false);
          this.aviso.set('Serviço adicionado ao catálogo.');
          this.salvando.set(false);
        },
        error: err => this.falhaSalvar(err),
      });
    } else if (id) {
      this.catalogo.atualizar(id, dados).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          this.servicos.update(lista => this.ordenar(lista.map(s => s.id === id ? { ...s, ...dados } : s)));
          this.editando.set(null);
          this.aviso.set('Serviço atualizado.');
          this.salvando.set(false);
        },
        error: err => this.falhaSalvar(err),
      });
    }
  }

  private ordenar(lista: ServicoPublicoResponse[]) {
    return lista.sort((a, b) => a.preco - b.preco || a.id.localeCompare(b.id));
  }

  private falhaSalvar(err: { error?: { mensagem?: string } }) {
    this.erro.set(err?.error?.mensagem || 'Não foi possível salvar. Recarregue o catálogo se o problema persistir.');
    this.salvando.set(false);
  }

  formatarPreco(preco: number) {
    return this.moeda.format(preco);
  }
}
