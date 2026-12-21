import { Component, OnInit, Inject, PLATFORM_ID, ChangeDetectorRef } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../login/auth.service';
import { ModalDirective } from '../core/modal.directive';
import { hojeNaBarbearia, rotuloDataCivil } from '../core/data-civil';
import { AgendaService } from '../core/agenda.service';
import { Subscription } from 'rxjs';
import { EquipeApi, Profissional } from '../core/equipe.api';
import { AgendamentoResponse, ServicoResponse } from '../core/api.models';

@Component({
  selector: 'app-agendamento',
  standalone: true,
  imports: [CommonModule, FormsModule, ModalDirective],
  templateUrl: './agendamento.html',
  styleUrl: './agendamento.css'
})
export class AgendamentoComponent implements OnInit {
  readonly rotuloDataCivil = rotuloDataCivil;
  isLightMode = false;
  mostrarModalConfirmacao = false;
  carregando = false;
  carregandoHorarios = false;
  erro = '';
  editandoPerfil = false;

  servicos: ServicoResponse[] = [];
  profissionais: Profissional[] = [];
  profissionalId = '';
  private consultaHorarios?: Subscription;
  clienteNome = '';
  clienteTelefone = '';
  clienteObservacao = '';
  servicoSelecionado: ServicoResponse | null = null;
  dataSelecionada = '';
  horarioSelecionado = '';
  horariosDisponiveis: string[] = [];

  meses = ['Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho', 'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro'];
  private readonly dataInicial = hojeNaBarbearia();
  anoExibido = Number(this.dataInicial.slice(0, 4));
  mesExibido = Number(this.dataInicial.slice(5, 7)) - 1;
  diasDoMes: { dia: number; dataString: string; isOutroMes: boolean; isPassado: boolean }[] = [];

  historicoAgendamentos: AgendamentoResponse[] = [];
  ultimoAgendamentoCriado: AgendamentoResponse | null = null;

  constructor(
    @Inject(PLATFORM_ID) private platformId: Object,
    private cdr: ChangeDetectorRef,
    private router: Router,
    private authService: AuthService,
    private agendaService: AgendaService,
    private equipe: EquipeApi
  ) {}

  ngOnInit() {
    this.verificarTemaAtual();
    const usuario = this.authService.getUsuarioLogado();
    if (!usuario) {
      this.router.navigate(['/login']);
      return;
    }
    this.clienteNome = usuario.nome;
    this.clienteTelefone = usuario.telefone || '';
    this.gerarCalendario();
    this.carregarServicos();
    this.equipe.profissionais().subscribe({
      next: lista => { this.profissionais = lista; this.profissionalId = lista[0]?.id ?? ''; this.carregarHorarios(); this.cdr.detectChanges(); },
      error: () => { this.erro = 'Não foi possível carregar os barbeiros.'; this.cdr.detectChanges(); }
    });
    this.carregarHistorico();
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

  formatarTelefone(event: Event) {
    const input = event.target as HTMLInputElement;
    let valor = input.value.replace(/\D/g, '');
    if (valor.length > 11) valor = valor.substring(0, 11);
    if (valor.length > 6) {
      valor = `(${valor.substring(0, 2)}) ${valor.substring(2, 7)}-${valor.substring(7)}`;
    } else if (valor.length > 2) {
      valor = `(${valor.substring(0, 2)}) ${valor.substring(2)}`;
    } else if (valor.length > 0) {
      valor = `(${valor}`;
    }
    this.clienteTelefone = valor;
  }

  carregarServicos() {
    this.agendaService.listarServicos().subscribe({
      next: (lista) => {
        this.servicos = lista;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.erro = this.msg(err, 'Não foi possível carregar os serviços.');
        this.cdr.detectChanges();
      }
    });
  }

  carregarHistorico() {
    this.agendaService.historicoCliente().subscribe({
      next: (lista) => {
        this.historicoAgendamentos = lista;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.erro = this.msg(err, 'Não foi possível carregar seus agendamentos.');
        this.cdr.detectChanges();
      }
    });
  }

  gerarCalendario() {
    this.diasDoMes = [];
    const primeiroDiaMes = new Date(Date.UTC(this.anoExibido, this.mesExibido, 1)).getUTCDay();
    const ultimoDiaMes = new Date(Date.UTC(this.anoExibido, this.mesExibido + 1, 0)).getUTCDate();
    const ultimoDiaMesAnterior = new Date(Date.UTC(this.anoExibido, this.mesExibido, 0)).getUTCDate();
    const hoje = hojeNaBarbearia();

    for (let i = primeiroDiaMes - 1; i >= 0; i--) {
      const diaNum = ultimoDiaMesAnterior - i;
      const dataStr = new Date(Date.UTC(this.anoExibido, this.mesExibido - 1, diaNum)).toISOString().slice(0, 10);
      this.diasDoMes.push({ dia: diaNum, dataString: dataStr, isOutroMes: true, isPassado: true });
    }

    for (let i = 1; i <= ultimoDiaMes; i++) {
      const dataStr = `${this.anoExibido}-${String(this.mesExibido + 1).padStart(2, '0')}-${String(i).padStart(2, '0')}`;
      this.diasDoMes.push({ dia: i, dataString: dataStr, isOutroMes: false, isPassado: dataStr < hoje });
    }
  }

  mudarMes(direcao: number) {
    this.mesExibido += direcao;
    if (this.mesExibido < 0) {
      this.mesExibido = 11;
      this.anoExibido--;
    } else if (this.mesExibido > 11) {
      this.mesExibido = 0;
      this.anoExibido++;
    }
    this.gerarCalendario();
  }

  selecionarData(dataStr: string, isPassado: boolean) {
    if (isPassado) return;
    this.dataSelecionada = dataStr;
    this.horarioSelecionado = '';
    this.carregarHorarios();
  }

  aoSelecionarServicoId(event: Event) {
    const id = (event.target as HTMLSelectElement).value;
    this.servicoSelecionado = this.servicos.find(s => s.id === id) || null;
    this.horarioSelecionado = '';
    if (this.dataSelecionada) this.carregarHorarios();
  }

  trocarProfissional(evento: Event) {
    this.profissionalId = (evento.target as HTMLSelectElement).value;
    this.horarioSelecionado = '';
    this.carregarHorarios();
  }

  carregarHorarios() {
    this.consultaHorarios?.unsubscribe();
    this.horariosDisponiveis = [];
    this.carregandoHorarios = false;
    if (!this.profissionalId || !this.servicoSelecionado || !this.dataSelecionada) {
      this.horariosDisponiveis = [];
      return;
    }
    this.carregandoHorarios = true;
    this.consultaHorarios = this.agendaService.disponibilidade(this.dataSelecionada, this.servicoSelecionado.id, this.profissionalId).subscribe({
      next: (res) => {
        this.horariosDisponiveis = res.horarios;
        this.carregandoHorarios = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.carregandoHorarios = false;
        this.horariosDisponiveis = [];
        this.erro = this.msg(err, 'Não foi possível carregar horários.');
        this.cdr.detectChanges();
      }
    });
  }

  selecionarHorario(horario: string) {
    this.horarioSelecionado = horario;
  }

  salvarPerfil() {
    this.erro = '';
    this.carregando = true;
    this.authService.atualizarPerfil(this.clienteNome.trim(), this.clienteTelefone).subscribe({
      next: (perfil) => {
        this.clienteNome = perfil.nome;
        this.clienteTelefone = perfil.telefone;
        this.editandoPerfil = false;
        this.carregando = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.carregando = false;
        this.erro = this.msg(err, 'Não foi possível atualizar o perfil.');
        this.cdr.detectChanges();
      }
    });
  }

  salvarAgendamento() {
    this.erro = '';
    if (!this.profissionalId || !this.servicoSelecionado || !this.dataSelecionada || !this.horarioSelecionado) {
      this.erro = 'Escolha barbeiro, serviço, dia e horário.';
      return;
    }
    if (this.clienteTelefone.replace(/\D/g, '').length < 10) {
      this.erro = 'Informe um telefone válido com DDD.';
      return;
    }

    this.carregando = true;
    this.agendaService.criarAgendamento({
      barbeiroId: this.profissionalId,
      servicoId: this.servicoSelecionado.id,
      data: this.dataSelecionada,
      horario: this.horarioSelecionado,
      telefoneContato: this.clienteTelefone,
      observacao: this.clienteObservacao.trim() || undefined
    }).subscribe({
      next: (criado) => {
        this.ultimoAgendamentoCriado = criado;
        this.mostrarModalConfirmacao = true;
        this.servicoSelecionado = null;
        this.dataSelecionada = '';
        this.horarioSelecionado = '';
        this.clienteObservacao = '';
        this.horariosDisponiveis = [];
        this.carregando = false;
        this.carregarHistorico();
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.carregando = false;
        this.erro = this.msg(err, 'Não foi possível criar o agendamento.');
        this.carregarHorarios();
        this.cdr.detectChanges();
      }
    });
  }

  cancelarAgendamento(id: string) {
    if (!confirm('Cancelar este agendamento? O histórico será mantido.')) return;
    this.agendaService.cancelarAgendamento(id).subscribe({
      next: () => this.carregarHistorico(),
      error: (err) => {
        this.erro = this.msg(err, 'Não foi possível cancelar.');
        this.cdr.detectChanges();
      }
    });
  }

  repetirServicoAnterior(agendamento: AgendamentoResponse) {
    this.servicoSelecionado = this.servicos.find(s => s.nome === agendamento.servicoNome) || null;
    this.clienteTelefone = agendamento.telefoneContato || this.clienteTelefone;
    this.clienteObservacao = agendamento.observacao || '';
    this.dataSelecionada = '';
    this.horarioSelecionado = '';
    this.horariosDisponiveis = [];
    document.getElementById('form-agendamento')?.scrollIntoView({ behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
  }

  fecharModal(resultado?: string) {
    this.mostrarModalConfirmacao = false;
    this.ultimoAgendamentoCriado = null;
    if (resultado === 'agenda' && isPlatformBrowser(this.platformId)) {
      requestAnimationFrame(() => document.getElementById('meus-agendamentos')?.focus());
    }
  }

  retornarAoSite() {
    this.router.navigate(['/']);
  }

  private msg(err: any, fallback: string): string {
    return err?.error?.mensagem || err?.error?.title || err?.error?.detail || fallback;
  }
}
