import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { EquipeApi } from '../core/equipe.api';

@Component({
  imports: [FormsModule, RouterLink],
  template: `
    <main>
      <h1>Ativar perfil de barbeiro</h1>
      @if (ativado()) {
        <p role="status">Perfil ativado. Entre com seu e-mail e a senha que acabou de criar.</p>
        <a routerLink="/login">Entrar no painel</a>
      } @else if (codigo) {
        <form (ngSubmit)="salvar()">
          <label for="senha-convite">Crie uma senha com pelo menos 16 caracteres</label>
          <input id="senha-convite" name="senha" type="password" autocomplete="new-password" [(ngModel)]="senha" minlength="16" maxlength="128" required />
          <button type="submit" [disabled]="enviando() || senha.length < 16">Ativar perfil</button>
        </form>
      } @else {
        <p>Abra o link completo que o Maique enviou.</p>
      }
      @if (erro()) { <p role="alert">{{ erro() }}</p> }
    </main>
  `,
  styles: [`main{max-width:30rem;margin:4rem auto;padding:1.25rem}form{display:grid;gap:1rem}input,button{font:inherit;padding:.65rem}`]
})
export class AtivarConvite {
  private readonly api = inject(EquipeApi);
  codigo = inject(ActivatedRoute).snapshot.fragment ?? '';
  senha = '';
  enviando = signal(false);
  ativado = signal(false);
  erro = signal('');
  salvar() {
    if (this.enviando() || this.senha.length < 16) return;
    this.enviando.set(true);
    this.erro.set('');
    this.api.aceitar(this.codigo, this.senha).pipe(finalize(() => this.enviando.set(false))).subscribe({
      next: () => {
        this.senha = ''; this.codigo = '';
        history.replaceState(history.state, '', location.pathname);
        this.ativado.set(true);
      },
      error: err => this.erro.set(err?.error?.title || 'Não foi possível ativar o perfil.')
    });
  }
}
