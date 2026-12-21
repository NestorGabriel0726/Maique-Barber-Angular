import { Component, OnInit, Inject, PLATFORM_ID, ChangeDetectorRef } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../login/auth.service';
import { ModalDirective } from '../core/modal.directive';
import { hojeNaBarbearia } from '../core/data-civil';
import { AgendaService } from '../core/agenda.service';
import { AgendamentoResponse } from '../core/api.models';
import { ServicosPainel } from './servicos-painel';
import { EquipePainel } from './equipe-painel';
import { HorariosPainel } from './horarios-painel';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, ModalDirective, ServicosPainel, HorariosPainel, EquipePainel],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class DashboardComponent implements OnInit {
  isLightMode = false;
  podeAdministrar = false;
  barbeiroNome = 'Maique';
  dataFiltro = hojeNaBarbearia();
  cancelamentoPendente: AgendamentoResponse | null = null;
  atualizandoStatus = false;
  agendamentos: AgendamentoResponse[] = [];
  carregando = false;
  erro = '';

  totalConcluidos = 0;
  cortesPendentes = 0;
  cortesConcluidos = 0;

  constructor(
    @Inject(PLATFORM_ID) private platformId: Object,
    private cdr: ChangeDetectorRef,
    private router: Router,
    private authService: AuthService,
    private agendaService: AgendaService
  ) {}

  ngOnInit() {
    this.verificarTemaAtual();
    const user = this.authService.getUsuarioLogado();
    if (user) this.barbeiroNome = user.nome.split(' ')[0] || user.nome;
    this.carregarAgenda();
  }

  verificarTemaAtual() {
    if (isPlatformBrowser(this.platformId)) {
      this.isLightMode = document.body.classList.contains('light-mode');
    }
  }

  toggleTheme() {
    this.isLightMode = !this.isLightMode;
    if (isPlatformBrowser(this.platformId)) {
      document.body.classList.toggle('light-mode', this.isLightMode);
    }
    this.cdr.detectChanges();
  }

  carregarAgenda() {
    this.carregando = true;
    this.erro = '';
    this.agendaService.agendaBarbeiro(this.dataFiltro).subscribe({
      next: (lista) => {
        this.agendamentos = lista;
        this.recalcularMetricas();
        this.carregando = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.carregando = false;
        this.erro = err?.error?.mensagem || 'Não foi possível carregar a agenda.';
        this.cdr.detectChanges();
      }
    });
  }

  recalcularMetricas() {
    this.totalConcluidos = 0;
    this.cortesPendentes = 0;
    this.cortesConcluidos = 0;
    for (const ag of this.agendamentos) {
      if (ag.status === 'Concluído') {
        this.totalConcluidos += ag.preco;
        this.cortesConcluidos++;
      } else if (ag.status === 'Pendente') {
        this.cortesPendentes++;
      }
    }
  }

  confirmarCancelamento(resultado: string) {
    const reserva = this.cancelamentoPendente;
    this.cancelamentoPendente = null;
    if (resultado === 'cancelar-reserva' && reserva) this.atualizarStatus(reserva.id, 'Cancelado');
  }

  atualizarStatus(id: string, status: 'Concluido' | 'Cancelado') {
    if (this.atualizandoStatus) return;
    this.atualizandoStatus = true;
    this.agendaService.atualizarStatus(id, status).subscribe({
      next: () => {
        this.atualizandoStatus = false;
        this.carregarAgenda();
      },
      error: (err) => {
        this.atualizandoStatus = false;
        this.erro = err?.error?.mensagem || 'Não foi possível atualizar o status.';
        this.cdr.detectChanges();
      }
    });
  }

  logout() {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
