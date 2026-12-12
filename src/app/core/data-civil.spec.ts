import { hojeNaBarbearia, rotuloDataCivil } from './data-civil';

describe('Datas civis da barbearia', () => {
  it('mantém o dia de Salvador após a meia-noite UTC', () => {
    expect(hojeNaBarbearia(new Date('2026-12-13T00:30:00Z'))).toBe('2026-12-12');
    expect(hojeNaBarbearia(new Date('2026-12-13T03:00:00Z'))).toBe('2026-12-13');
  });

  it('anuncia a data completa sem deslocar o dia civil', () => {
    expect(rotuloDataCivil('2026-12-12')).toBe('sábado, 12 de dezembro de 2026');
  });
});
