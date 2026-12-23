import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Servicos } from './servicos';

describe('Servicos', () => {
  let component: Servicos;
  let fixture: ComponentFixture<Servicos>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Servicos],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Servicos);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('renderiza somente serviços devolvidos pelo catálogo público a cada consulta', () => {
    const http = TestBed.inject(HttpTestingController);
    const primeiro = { id: 'a', nome: 'Corte', preco: 30, duracaoMinutos: 30 };
    const novo = { id: 'b', nome: 'Novo serviço', preco: 40, duracaoMinutos: 45 };
    const el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne(req => req.url.endsWith('/api/servicos/catalogo')).flush([primeiro]);
    fixture.detectChanges();
    expect(el.querySelector('.servicos-container')?.textContent).toContain('Corte');
    component.carregar();
    http.expectOne(req => req.url.endsWith('/api/servicos/catalogo')).flush([novo]);
    fixture.detectChanges();
    expect(el.querySelector('.servicos-container')?.textContent).toContain('Novo serviço');
    expect(el.querySelector('.servicos-container')?.textContent).not.toContain('Corte');
    http.verify();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
