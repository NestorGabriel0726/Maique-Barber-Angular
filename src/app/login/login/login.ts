import { Component, OnInit, Inject, PLATFORM_ID, ChangeDetectorRef, ElementRef, inject } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ModalDirective } from '../../core/modal.directive';
import { DemoBannerComponent } from '../../core/demo-banner.component';
import { DEMO_CREDENCIAIS } from '../../core/demo-data.service';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth.service';

type TelaAtiva = 'login' | 'cadastro';
type TipoModal = 'lgpd' | 'termos' | null;

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, ModalDirective, DemoBannerComponent],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login implements OnInit {
  private readonly host = inject(ElementRef<HTMLElement>).nativeElement;
  readonly demoMode = !!environment.demoMode;
  readonly demoCredenciais = DEMO_CREDENCIAIS;
  estadoTela: TelaAtiva = 'login';
  modalAtivo: TipoModal = null;
  isLightMode = false;
  carregando = false;
  erroGeral = '';
  errosCampo: Record<string, string> = {};

  loginData = { usuario: '', senha: '' };
  cadastroData = {
    nome: '',
    email: '',
    telefone: '',
    senha: '',
    confirmarSenha: '',
    aceitouTermos: false
  };

  constructor(
    @Inject(PLATFORM_ID) private platformId: Object,
    private cdr: ChangeDetectorRef,
    private router: Router,
    private authService: AuthService
  ) {}

  ngOnInit() {
    this.verificarTemaAtual();
    if (this.authService.isLogado()) {
      this.redirecionarPosLogin();
    }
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

  irParaCadastro() {
    this.estadoTela = 'cadastro';
    this.limparErros();
    this.limparFormularioCadastro();
  }

  irParaLogin() {
    this.estadoTela = 'login';
    this.limparErros();
    this.limparFormularioCadastro();
  }

  abrirModal(tipo: TipoModal) {
    this.modalAtivo = tipo;
  }

  fecharModal() {
    this.modalAtivo = null;
  }

  aplicarMascaraTelefone(event: Event) {
    const input = event.target as HTMLInputElement;
    let valor = input.value.replace(/\D/g, '');
    if (valor.length > 11) valor = valor.slice(0, 11);
    if (valor.length > 10) {
      valor = valor.replace(/^(\d{2})(\d{5})(\d{4})$/, '($1) $2-$3');
    } else if (valor.length > 6) {
      valor = valor.replace(/^(\d{2})(\d{4})(\d{0,4})$/, '($1) $2-$3');
    } else if (valor.length > 2) {
      valor = valor.replace(/^(\d{2})(\d{0,5})$/, '($1) $2');
    } else if (valor.length > 0) {
      valor = valor.replace(/^(\d*)$/, '($1');
    }
    this.cadastroData.telefone = valor;
  }

  executarLogin() {
    this.limparErros();
    if (!this.loginData.usuario) this.errosCampo['usuario'] = 'Informe o e-mail.';
    if (!this.loginData.senha) this.errosCampo['senha'] = 'Informe a senha.';
    if (Object.keys(this.errosCampo).length) {
      this.focarPrimeiroErro();
      return;
    }

    this.carregando = true;
    this.authService.login(this.loginData.usuario, this.loginData.senha).subscribe({
      next: () => {
        this.carregando = false;
        this.redirecionarPosLogin();
      },
      error: (err) => {
        this.carregando = false;
        this.erroGeral = this.extrairMensagem(err, 'E-mail ou senha incorretos.');
        this.cdr.detectChanges();
      }
    });
  }

  executarCadastro() {
    this.limparErros();
    if (!this.cadastroData.nome.trim()) this.errosCampo['nome'] = 'Informe o nome completo.';
    if (!this.cadastroData.email.trim()) this.errosCampo['email'] = 'Informe o e-mail.';
    if (this.cadastroData.telefone.replace(/\D/g, '').length < 10) {
      this.errosCampo['telefone'] = 'Informe um telefone válido com DDD.';
    }
    if (this.cadastroData.senha.length < 6) {
      this.errosCampo['senha'] = 'A senha deve ter no mínimo 6 caracteres.';
    }
    if (this.cadastroData.senha !== this.cadastroData.confirmarSenha) {
      this.errosCampo['confirmarSenha'] = 'As senhas não coincidem.';
    }
    if (!this.cadastroData.aceitouTermos) {
      this.errosCampo['termos'] = 'Aceite os termos para continuar.';
    }
    if (Object.keys(this.errosCampo).length) {
      this.focarPrimeiroErro();
      return;
    }

    this.carregando = true;
    this.authService.cadastrar({
      nome: this.cadastroData.nome.trim(),
      email: this.cadastroData.email.trim(),
      telefone: this.cadastroData.telefone,
      senha: this.cadastroData.senha
    }).subscribe({
      next: () => {
        this.carregando = false;
        this.redirecionarPosLogin();
      },
      error: (err) => {
        this.carregando = false;
        this.erroGeral = this.extrairMensagem(err, 'Não foi possível concluir o cadastro.');
        this.cdr.detectChanges();
      }
    });
  }

  retornarAoSite() {
    this.router.navigate(['/']);
  }

  private redirecionarPosLogin() {
    if (this.authService.isBarbeiro()) {
      this.router.navigate(['/dashboard']);
    } else {
      this.router.navigate(['/agendamento']);
    }
  }

  private limparFormularioCadastro() {
    this.cadastroData = {
      nome: '',
      email: '',
      telefone: '',
      senha: '',
      confirmarSenha: '',
      aceitouTermos: false
    };
  }

  private focarPrimeiroErro(): void {
    if (!isPlatformBrowser(this.platformId)) return;
    this.cdr.detectChanges();
    (this.host as HTMLElement).querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  }

  private limparErros() {
    this.erroGeral = '';
    this.errosCampo = {};
  }

  private extrairMensagem(err: any, fallback: string): string {
    return err?.error?.mensagem || err?.error?.title || err?.error?.detail || fallback;
  }
}
