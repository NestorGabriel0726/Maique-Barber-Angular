export type PapelUsuario = 'Cliente' | 'Barbeiro';
export type StatusAgendamento = 'Pendente' | 'Concluído' | 'Cancelado';

export interface TokenResponse {
  token: string;
  nome: string;
  email: string;
  telefone: string;
  papel: PapelUsuario;
}

export interface PerfilResponse {
  id: string;
  nome: string;
  email: string;
  telefone: string;
  papel: PapelUsuario;
}

export interface ServicoResponse {
  id: string;
  nome: string;
  preco: number;
  duracaoMinutos: number;
}

export interface AgendamentoResponse {
  id: string;
  servicoNome: string;
  preco: number;
  duracaoMinutos: number;
  data: string;
  horario: string;
  status: StatusAgendamento;
  telefoneContato: string;
  observacao?: string | null;
  clienteNome: string;
  clienteId: string;
  barbeiroNome?: string | null;
}

export interface DisponibilidadeResponse {
  data: string;
  horarios: string[];
}

export interface ServicoPublicoResponse extends ServicoResponse {
  descricao?: string | null;
}

export type AtualizarServicoRequest = Pick<ServicoResponse, 'nome' | 'preco' | 'duracaoMinutos'>;
