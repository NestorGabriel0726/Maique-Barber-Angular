import { Location } from '@angular/common';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { AcessoConta } from './acesso-conta';
import { MinhaConta } from './minha-conta';
import { AuthService } from '../login/auth.service';
import { authInterceptor } from '../core/auth.interceptor';
import { environment } from '../../environments/environment';

const api = `${environment.apiUrl}/api`;

describe('Minha conta', () => {
  const perfil = { id: 'perfil', nome: 'Nestor', email: 'conta@exemplo.test', telefone: '71999990000', papel: 'Barbeiro' };
  const auth = { isBarbeiro: () => true, getToken: () => 'sessao-teste', sincronizarPerfil: vi.fn(), logout: vi.fn() };

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      imports: [MinhaConta],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(), { provide: AuthService, useValue: auth }]
    });
  });
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('edita os dados da própria conta e exige confirmação antes de trocar o e-mail', async () => {
    const fixture = TestBed.createComponent(MinhaConta);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    const carregar = http.expectOne(`${api}/conta`);
    expect(carregar.request.headers.get('Authorization')).toBe('Bearer sessao-teste');
    carregar.flush(perfil);
    await fixture.whenStable();
    const conta = fixture.componentInstance;
    expect(conta.rotaPainel).toBe('/dashboard');
    conta.nome = ' Novo nome ';
    conta.salvarDados();
    const salvar = http.expectOne({ method: 'PUT', url: `${api}/conta` });
    expect(salvar.request.body).toEqual({ nome: 'Novo nome', telefone: perfil.telefone });
    salvar.flush({ ...perfil, nome: 'Novo nome' });
    expect(auth.sincronizarPerfil).toHaveBeenLastCalledWith({ ...perfil, nome: 'Novo nome' });

    conta.novoEmail = 'novo@exemplo.test';
    conta.senhaEmail = 'senha-atual-teste';
    conta.trocarEmail();
    const solicitar = http.expectOne({ method: 'POST', url: `${api}/conta/email` });
    expect(solicitar.request.body).toEqual({ novoEmail: 'novo@exemplo.test', senhaAtual: 'senha-atual-teste' });
    solicitar.flush(null, { status: 202, statusText: 'Accepted' });
    expect(conta.dados()?.email).toBe(perfil.email);
    expect(conta.mensagem()).toContain('só muda após a confirmação');
    expect(auth.logout).not.toHaveBeenCalled();
  });

  it('fecha a sessão local somente após o servidor confirmar a nova senha', () => {
    const fixture = TestBed.createComponent(MinhaConta);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(`${api}/conta`).flush(perfil);
    const conta = fixture.componentInstance;
    conta.senhaAtual = 'senha-atual-teste';
    conta.novaSenha = 'senha-nova-teste';
    conta.confirmarSenha = 'outra-senha-teste';
    conta.trocarSenha();
    http.expectNone(`${api}/conta/senha`);
    expect(conta.erro()).toContain('não coincidem');

    conta.confirmarSenha = conta.novaSenha;
    conta.trocarSenha();
    const trocar = http.expectOne({ method: 'PUT', url: `${api}/conta/senha` });
    expect(auth.logout).not.toHaveBeenCalled();
    trocar.flush(null, { status: 204, statusText: 'No Content' });
    expect(auth.logout).toHaveBeenCalledOnce();
    expect(conta.senhaAlterada()).toBe(true);
  });
});

describe('Recuperação e confirmação de conta', () => {
  const auth = { getToken: () => 'sessao-teste', logout: vi.fn() };
  const rota = { snapshot: { data: { acaoConta: 'recuperar' }, fragment: '' } };

  beforeEach(() => {
    vi.clearAllMocks();
    rota.snapshot.data.acaoConta = 'recuperar';
    rota.snapshot.fragment = '';
    TestBed.configureTestingModule({
      imports: [AcessoConta],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(), { provide: AuthService, useValue: auth }]
    });
    TestBed.overrideProvider(ActivatedRoute, { useValue: rota });
  });
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('solicita recuperação sem transmitir a sessão e não revela existência de cadastro', () => {
    const fixture = TestBed.createComponent(AcessoConta);
    const http = TestBed.inject(HttpTestingController);
    fixture.componentInstance.email = '  pessoa@exemplo.test  ';
    fixture.componentInstance.enviar();
    const req = http.expectOne({ method: 'POST', url: `${api}/auth/conta/recuperar-senha` });
    expect(req.request.body).toEqual({ email: 'pessoa@exemplo.test' });
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush(null, { status: 202, statusText: 'Accepted' });
    expect(fixture.componentInstance.mensagem()).toContain('Se houver uma conta');
  });

  it('não confirma e-mail ao abrir o link e remove o código após ação explícita', () => {
    rota.snapshot.data.acaoConta = 'confirmar';
    rota.snapshot.fragment = 'CODIGO-FICTICIO';
    const location = TestBed.inject(Location);
    const limparUrl = vi.spyOn(location, 'replaceState');
    const fixture = TestBed.createComponent(AcessoConta);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectNone(`${api}/auth/conta/confirmar-email`);
    fixture.componentInstance.enviar();
    const req = http.expectOne({ method: 'POST', url: `${api}/auth/conta/confirmar-email` });
    expect(req.request.body).toEqual({ codigo: 'CODIGO-FICTICIO' });
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush(null, { status: 204, statusText: 'No Content' });
    expect(limparUrl).toHaveBeenCalledWith('/confirmar-email');
    expect(auth.logout).toHaveBeenCalledOnce();
  });

  it('envia a redefinição apenas com o código e uma senha que coincide com a confirmação', () => {
    rota.snapshot.data.acaoConta = 'redefinir';
    rota.snapshot.fragment = 'CODIGO-FICTICIO';
    const fixture = TestBed.createComponent(AcessoConta);
    const http = TestBed.inject(HttpTestingController);
    http.expectNone(`${api}/auth/conta/redefinir-senha`);
    const tela = fixture.componentInstance;
    tela.novaSenha = 'nova-senha-teste';
    tela.confirmarSenha = 'outra-senha-teste';
    tela.enviar();
    http.expectNone(`${api}/auth/conta/redefinir-senha`);

    tela.confirmarSenha = tela.novaSenha;
    tela.enviar();
    const req = http.expectOne({ method: 'POST', url: `${api}/auth/conta/redefinir-senha` });
    expect(req.request.body).toEqual({ codigo: 'CODIGO-FICTICIO', novaSenha: 'nova-senha-teste' });
    req.flush(null, { status: 204, statusText: 'No Content' });
    expect(tela.mensagem()).toContain('Senha redefinida');
  });
});
