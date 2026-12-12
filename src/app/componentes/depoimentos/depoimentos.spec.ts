import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideRouter } from '@angular/router';

import { Depoimentos } from './depoimentos';

describe('Depoimentos', () => {
  let component: Depoimentos;
  let fixture: ComponentFixture<Depoimentos>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Depoimentos],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(Depoimentos);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
    const link = fixture.nativeElement.querySelector('.mb-fechamento a');
    expect(link.getAttribute('href')).toBe('/agendamento');
  });
});
