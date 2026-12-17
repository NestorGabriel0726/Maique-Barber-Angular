import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable, finalize } from 'rxjs';
import { DIAS_DA_SEMANA, Horarios, HorariosService, PeriodoExpediente } from '../core/horarios.service';
import { hojeNaBarbearia } from '../core/data-civil';

@Component({
  selector: 'app-horarios-painel',
  imports: [FormsModule],
  templateUrl: './horarios-painel.html',
  styleUrl: './horarios-painel.css',
})
export class HorariosPainel {
  private readonly api = inject(HorariosService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dias = DIAS_DA_SEMANA;
  readonly hoje = hojeNaBarbearia();
  readonly horarios = signal<Horarios | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly aviso = signal('');
  readonly erro = signal('');
  dia = 2;
  periodos: PeriodoExpediente[] = [];
  dataFolga = '';
  motivoFolga = '';

  aoAbrir(aberto: boolean) {
    if (aberto && !this.horarios()) this.carregar();
  }

  carregar() {
    if (this.carregando() || this.salvando()) return;
    this.erro.set('');
    this.carregando.set(true);
    this.api.listar().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.carregando.set(false)),
    ).subscribe({
      next: dados => {
        this.horarios.set(dados);
        this.escolherDia(this.dia);
      },
      error: () => this.erro.set('Não foi possível carregar os horários.'),
    });
  }

  escolherDia(dia: number) {
    this.dia = dia;
    this.periodos = (this.horarios()?.expediente.find(d => d.diaSemana === dia)?.periodos ?? [])
      .map(periodo => ({ ...periodo }));
  }

  adicionarPeriodo() {
    if (this.periodos.length < 6) this.periodos.push({ inicio: '', fim: '' });
  }

  salvarExpediente() {
    const dia = this.dia;
    const periodos = this.periodos.map(p => ({ ...p })).sort((a, b) => a.inicio.localeCompare(b.inicio));
    this.editar(this.api.salvarExpediente(dia, periodos), () => {
      this.horarios.update(atual => atual && ({
        ...atual, expediente: atual.expediente.map(d => d.diaSemana === dia ? { diaSemana: dia, periodos } : d),
      }));
      this.escolherDia(dia);
    }, 'Expediente atualizado.');
  }

  salvarFolga() {
    this.editar(this.api.adicionarFolga(this.dataFolga, this.motivoFolga), folga => {
      this.horarios.update(atual => atual && ({
        ...atual, folgas: [...atual.folgas, folga].sort((a, b) => a.data.localeCompare(b.data)),
      }));
      this.dataFolga = '';
      this.motivoFolga = '';
    }, 'Folga adicionada.');
  }

  removerFolga(id: string) {
    this.editar(this.api.removerFolga(id), () => {
      this.horarios.update(atual => atual && ({ ...atual, folgas: atual.folgas.filter(f => f.id !== id) }));
    }, 'Folga removida.');
  }

  dataBr(data: string) {
    return data.split('-').reverse().join('/');
  }

  private editar<T>(pedido: Observable<T>, sucesso: (dados: T) => void, aviso: string) {
    if (this.salvando()) return;
    this.erro.set('');
    this.aviso.set('');
    this.salvando.set(true);
    pedido.pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.salvando.set(false)),
    ).subscribe({
      next: dados => { sucesso(dados); this.aviso.set(aviso); },
      error: err => this.erro.set(err?.error?.mensagem || 'Não foi possível atualizar os horários.'),
    });
  }
}
