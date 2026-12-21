import { Component, inject, signal, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { Convite, EquipeApi, MembroEquipe } from '../core/equipe.api';

@Component({
  selector: 'app-equipe-painel',
  imports: [FormsModule, DatePipe],
  template: `
    @if (podeAdministrar()) {
      <section aria-labelledby="equipe-titulo">
        <h2 id="equipe-titulo">Equipe</h2>
        <p>Você pode liberar até dois barbeiros além de você. Pausar um perfil não cancela as reservas existentes.</p>
        <form (ngSubmit)="criar()">
          <label>Nome do barbeiro <input name="nome" [(ngModel)]="nome" required maxlength="120" /></label>
          <label>E-mail <input name="email" [(ngModel)]="email" type="email" required maxlength="180" /></label>
          <button type="submit" [disabled]="ocupado() || !nome.trim() || !email.trim()">Gerar link de convite</button>
        </form>
        @if (link()) {
          <p role="status">Envie este link em particular ao barbeiro. É de uso único e expira em {{ expiraEm() | date:'dd/MM HH:mm' }}.</p>
          <label>Link de ativação <input readonly [value]="link()" (focus)="$any($event.target).select()" /></label>
          <button type="button" (click)="copiar()">Copiar link</button>
        }
        @for (membro of membros(); track membro.id) {
          <div class="membro">
            <div><strong>{{ membro.nome }}</strong>
              <span>{{ membro.convitePendente ? 'Aguardando ativação' : membro.ativo ? 'Recebendo agendamentos' : 'Pausado para novas reservas' }}</span>
            </div>
            <button type="button" [disabled]="ocupado()"
              (click)="membro.convitePendente ? renovar(membro.id) : mudar(membro)">
              {{ membro.convitePendente ? 'Gerar novo link' : membro.ativo ? 'Pausar reservas' : 'Liberar reservas' }}
            </button>
          </div>
        }
      </section>
    }
    @if (mensagem()) { <p role="status">{{ mensagem() }}</p> }
  `,
  styles: [`
    :host{display:block;margin-block:1.25rem}
    section{border:1px solid currentColor;border-radius:.5rem;padding:1rem;display:grid;gap:.75rem}
    form,.membro{display:flex;flex-wrap:wrap;align-items:end;gap:.75rem}
    .membro{justify-content:space-between;border-top:1px solid currentColor;padding-top:.75rem}
    label,.membro div{display:grid;gap:.25rem;min-width:0}
    input,button{font:inherit;padding:.5rem .65rem;border-radius:.25rem}
  `]
})
export class EquipePainel {
  private readonly api = inject(EquipeApi);
  private readonly router = inject(Router);
  titular = output<boolean>();
  podeAdministrar = signal(false);
  ocupado = signal(false);
  mensagem = signal('');
  membros = signal<MembroEquipe[]>([]);
  link = signal('');
  expiraEm = signal('');
  nome = '';
  email = '';

  ngOnInit() { this.carregar(); }
  private carregar() {
    this.api.painel().subscribe({
      next: res => { this.podeAdministrar.set(res.podeAdministrar); this.titular.emit(res.podeAdministrar); this.membros.set(res.membros); },
      error: () => this.mensagem.set('Não foi possível verificar o acesso à equipe.')
    });
  }
  criar() {
    if (this.ocupado() || !this.nome.trim() || !this.email.trim()) return;
    this.executar(this.api.criar(this.nome.trim(), this.email.trim()), convite => {
      this.mostrar(convite); this.nome = ''; this.email = '';
    });
  }
  renovar(id: string) { this.executar(this.api.renovar(id), c => this.mostrar(c)); }
  mudar(m: MembroEquipe) { this.executar(this.api.atualizar(m.id, !m.ativo), () => {}); }
  async copiar() {
    try { await navigator.clipboard.writeText(this.link()); this.mensagem.set('Link copiado.'); }
    catch { this.mensagem.set('Selecione e copie o link manualmente.'); }
  }
  private mostrar(c: Convite) {
    const rota = this.router.serializeUrl(this.router.createUrlTree(['/ativar-convite'], { fragment: c.codigo }));
    // Usa a base do Angular e nunca um domínio informado pela pessoa convidada.
    this.link.set(new URL(rota.replace(/^\//, ''), document.baseURI).href);
    this.expiraEm.set(c.expiraEm);
  }
  private executar<T>(acao: Observable<T>, sucesso: (res: T) => void) {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    this.mensagem.set('');
    this.link.set('');
    acao.pipe(finalize(() => this.ocupado.set(false))).subscribe({
      next: r => { sucesso(r); this.carregar(); },
      error: err => this.mensagem.set(err?.error?.title || 'Não foi possível salvar a alteração.')
    });
  }
}
