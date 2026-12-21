import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ContaApi } from './conta.api';
import { AuthService } from '../login/auth.service';
import { PerfilResponse } from '../core/api.models';

@Component({
  imports: [FormsModule, RouterLink],
  templateUrl: './minha-conta.html',
  styleUrl: './conta.css'
})
export class MinhaConta {
  private readonly api = inject(ContaApi);
  private readonly auth = inject(AuthService);
  private readonly destroy = inject(DestroyRef);
  readonly rotaPainel = this.auth.isBarbeiro() ? '/dashboard' : '/agendamento';
  readonly tituloPainel = this.auth.isBarbeiro() ? 'Voltar ao painel' : 'Voltar a agendamentos';
  carregando = signal(true);
  dados = signal<PerfilResponse | null>(null);
  falhaCarga = signal('');
  mensagem = signal('');
  erro = signal('');
  acao = signal<'perfil' | 'email' | 'senha' | null>(null);
  senhaAlterada = signal(false);
  nome = '';
  telefone = '';
  novoEmail = '';
  senhaEmail = '';
  senhaAtual = '';
  novaSenha = '';
  confirmarSenha = '';

  ngOnInit() { this.carregar(); }

  carregar() {
    this.falhaCarga.set('');
    this.carregando.set(true);
    this.api.obter().pipe(takeUntilDestroyed(this.destroy), finalize(() => this.carregando.set(false))).subscribe({
      next: perfil => this.atualizarDados(perfil),
      error: err => {
        if (err.status === 401) this.auth.logout();
        this.falhaCarga.set(err.status === 401 ? 'Sua sessão expirou. Entre novamente.' : 'Não foi possível carregar os dados da sua conta.');
      }
    });
  }

  salvarDados() {
    if (this.acao()) return;
    this.limpar();
    const telefone = this.telefone.trim();
    if (!this.nome.trim() || !/^\d{10,11}$/.test(telefone.replace(/\D/g, ''))) {
      this.erro.set('Informe seu nome e um telefone válido com DDD.');
      return;
    }
    this.executar('perfil', this.api.salvar(this.nome.trim(), telefone), perfil => {
      this.atualizarDados(perfil);
      this.mensagem.set('Nome e telefone atualizados.');
    });
  }

  trocarEmail() {
    if (this.acao()) return;
    this.limpar();
    if (!this.novoEmail.trim() || !this.senhaEmail) return;
    this.executar('email', this.api.solicitarEmail(this.senhaEmail, this.novoEmail.trim()), () => {
      this.senhaEmail = '';
      this.novoEmail = '';
      this.mensagem.set('Confira a caixa de entrada do novo e-mail. Seu e-mail atual só muda após a confirmação.');
    });
  }

  trocarSenha() {
    if (this.acao()) return;
    this.limpar();
    if (!this.senhaAtual || this.novaSenha.length < 12 || this.novaSenha.length > 128) {
      this.erro.set('Use uma nova senha de 12 a 128 caracteres.');
      return;
    }
    if (this.novaSenha !== this.confirmarSenha) {
      this.erro.set('As novas senhas não coincidem.');
      return;
    }
    this.executar('senha', this.api.trocarSenha(this.senhaAtual, this.novaSenha), () => {
      this.senhaAtual = this.novaSenha = this.confirmarSenha = '';
      this.auth.logout();
      this.dados.set(null);
      this.senhaAlterada.set(true);
    });
  }

  private atualizarDados(perfil: PerfilResponse) {
    this.dados.set(perfil);
    this.nome = perfil.nome;
    this.telefone = perfil.telefone;
    this.auth.sincronizarPerfil(perfil);
  }

  private limpar() { this.mensagem.set(''); this.erro.set(''); }

  private executar<T>(campo: 'perfil' | 'email' | 'senha', chamada: import('rxjs').Observable<T>, salvar: (r: T) => void) {
    this.acao.set(campo);
    chamada.pipe(takeUntilDestroyed(this.destroy), finalize(() => this.acao.set(null))).subscribe({
      next: salvar,
      error: err => {
        if (err.status === 401) {
          this.auth.logout();
          this.dados.set(null);
          this.falhaCarga.set('Sua sessão expirou. Entre novamente.');
          return;
        }
        this.erro.set(err.status === 503 ? 'O envio de e-mail está indisponível no momento.' :
          err.status === 429 ? 'Você fez muitas tentativas. Aguarde antes de tentar novamente.' :
          err.error?.mensagem || err.error?.title || 'Não foi possível salvar a alteração.');
      }
    });
  }
}
