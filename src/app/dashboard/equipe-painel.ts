import { Component, inject, signal, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { Convite, EquipeApi, MembroEquipe } from '../core/equipe.api';

@Component({
  selector: 'app-equipe-painel',
  imports: [FormsModule, DatePipe],
  templateUrl: './equipe-painel.html',
  styleUrl: './equipe-painel.css'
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
