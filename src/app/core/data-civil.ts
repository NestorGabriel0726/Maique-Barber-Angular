const diaDaBarbearia = new Intl.DateTimeFormat('en-CA', {
  timeZone: 'America/Bahia', year: 'numeric', month: '2-digit', day: '2-digit'
});
const dataCompleta = new Intl.DateTimeFormat('pt-BR', {
  timeZone: 'UTC', dateStyle: 'full'
});

export function hojeNaBarbearia(agora = new Date()): string {
  const partes = diaDaBarbearia.formatToParts(agora);
  const valor = (tipo: 'year' | 'month' | 'day') => partes.find(p => p.type === tipo)?.value;
  return `${valor('year')}-${valor('month')}-${valor('day')}`;
}

export function rotuloDataCivil(data: string): string {
  return dataCompleta.format(new Date(`${data}T00:00:00Z`));
}
