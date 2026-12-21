import { Location } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../login/auth.service';
import { ContaApi } from './conta.api';

type AcaoConta = 'recuperar' | 'redefinir' | 'confirmar';

@Component({
  imports: [FormsModule, RouterLink],
  templateUrl: './acesso-conta.html',
  styleUrl: './conta.css'
})
export class AcessoConta {
  private readonly rota = inject(ActivatedRoute).snapshot;
  private readonly api = inject(ContaApi);
  private readonly auth = inject(AuthService);
  private readonly location = inject(Location);
  private readonly destroy = inject(DestroyRef);
  readonly acao: AcaoConta = this.rota.data['acaoConta'] || 'recuperar';
  readonly titulo = this.acao === 'confirmar' ? 'Confirmar novo e-mail' :
    this.acao === 'redefinir' ? 'Redefinir senha' : 'Recuperar senha';
  private codigo = this.rota.fragment || '';
  email = '';
  novaSenha = '';
  confirmarSenha = '';
  readonly temCodigo = signal(this.codigo.length > 0 && this.codigo.length <= 256);
  readonly enviando = signal(false);
  readonly mensagem = signal('');
  readonly erro = signal('');

  enviar() {
    if (this.enviando() || this.mensagem() || (this.acao !== 'recuperar' && !this.temCodigo())) return;
    this.erro.set('');
    if (this.acao === 'recuperar' && !this.email.trim()) return;
    if (this.acao === 'redefinir' && (this.novaSenha.length < 12 || this.novaSenha.length > 128)) {
      this.erro.set('Use uma nova senha de 12 a 128 caracteres.');
      return;
    }
    if (this.acao === 'redefinir' && this.novaSenha !== this.confirmarSenha) {
      this.erro.set('As novas senhas não coincidem.');
      return;
    }
    const chamada = this.acao === 'recuperar' ? this.api.recuperarSenha(this.email.trim()) :
      this.acao === 'confirmar' ? this.api.confirmarEmail(this.codigo) : this.api.redefinirSenha(this.codigo, this.novaSenha);
    this.enviando.set(true);
    chamada.pipe(takeUntilDestroyed(this.destroy), finalize(() => this.enviando.set(false))).subscribe({
      next: () => {
        this.email = this.novaSenha = this.confirmarSenha = '';
        if (this.acao === 'recuperar') {
          this.mensagem.set('Se houver uma conta para esse endereço, você receberá um link para redefinir a senha. Confira também o spam.');
        } else {
          this.codigo = '';
          this.temCodigo.set(false);
          this.location.replaceState(this.acao === 'confirmar' ? '/confirmar-email' : '/redefinir-senha');
          this.auth.logout();
          this.mensagem.set(this.acao === 'confirmar' ?
            'E-mail confirmado. Entre com seu novo e-mail.' : 'Senha redefinida. Entre com sua nova senha.');
        }
      },
      error: err => {
        this.erro.set(err.status === 503 ? 'O envio de e-mail está indisponível no momento.' :
          err.status === 429 ? 'Você fez muitas tentativas. Aguarde antes de tentar novamente.' :
          this.acao === 'recuperar' || err.status >= 500 ? 'Não foi possível concluir. Tente novamente em instantes.' :
          'Não foi possível confirmar o link. Verifique se é o mais recente e se ainda está válido.');
      }
    });
  }
}
