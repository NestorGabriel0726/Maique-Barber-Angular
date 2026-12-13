import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Depoimentos } from './depoimentos';

describe('Depoimentos', () => {
  let component: Depoimentos;
  let fixture: ComponentFixture<Depoimentos>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Depoimentos],
    }).compileComponents();

    fixture = TestBed.createComponent(Depoimentos);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
  it('avança ao deslizar para a esquerda e volta ao deslizar para a direita', () => {
    const toque = (x: number, y: number) => ({ pointerType: 'touch', pointerId: 1, clientX: x, clientY: y } as PointerEvent);
    component.iniciarGesto(toque(220, 100));
    component.finalizarGesto(toque(135, 107));
    expect(component.slideAtivo).toBe(1);
    component.iniciarGesto(toque(105, 110));
    component.finalizarGesto(toque(210, 104));
    expect(component.slideAtivo).toBe(0);
  });

  it('preserva rolagem vertical, toques curtos e gestos cancelados', () => {
    const toque = (x: number, y: number) => ({ pointerType: 'touch', pointerId: 1, clientX: x, clientY: y } as PointerEvent);
    component.iniciarGesto(toque(220, 100));
    component.finalizarGesto(toque(150, 230));
    component.iniciarGesto(toque(220, 100));
    component.finalizarGesto(toque(197, 104));
    component.iniciarGesto(toque(220, 100));
    component.cancelarGesto();
    component.finalizarGesto(toque(100, 100));
    expect(component.slideAtivo).toBe(0);
  });
});
