namespace MaiqueBarber.Api.Data;

public enum PapelUsuario
{
    Cliente = 0,
    Barbeiro = 1
}

public enum StatusAgendamento
{
    Pendente = 0,
    Concluido = 1,
    Cancelado = 2
}

public sealed class Usuario
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string Telefone { get; set; } = "";
    public string SenhaHash { get; set; } = "";
    public PapelUsuario Papel { get; set; } = PapelUsuario.Cliente;
    public bool MembroEquipe { get; set; }
    public bool AceitaReservas { get; set; }
    public Guid VersaoSessao { get; set; }
    public uint Xmin { get; set; }
    public string? RecuperacaoHash { get; set; }
    public DateTimeOffset? RecuperacaoExpiraEm { get; set; }
    public DateTimeOffset? RecuperacaoSolicitadaEm { get; set; }
    public string? ConfirmacaoEmailHash { get; set; }
    public DateTimeOffset? ConfirmacaoEmailExpiraEm { get; set; }
    public DateTimeOffset? ConfirmacaoEmailSolicitadaEm { get; set; }
    public string? EmailPendente { get; set; }
    public string? ConviteHash { get; set; }
    public DateTimeOffset? ConviteExpiraEm { get; set; }
    public DateTimeOffset CriadoEm { get; set; }
    public ICollection<Agendamento> Agendamentos { get; set; } = new List<Agendamento>();
}

public sealed class Servico
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }
    public string? Descricao { get; set; }
    public bool Ativo { get; set; } = true;
}

/// <summary>Janela de expediente em horário local America/Bahia.</summary>
public sealed class Expediente
{
    // Nulo mantém a agenda do titular e a compatibilidade com os dados antigos.
    public Guid? BarbeiroId { get; set; }
    public Guid Id { get; set; }
    /// <summary>0=Domingo ... 6=Sábado (DateTime.DayOfWeek).</summary>
    public int DiaSemana { get; set; }
    public TimeOnly InicioLocal { get; set; }
    public TimeOnly FimLocal { get; set; }
    public bool Ativo { get; set; } = true;
}

public sealed class Bloqueio
{
    // Nulo mantém a agenda do titular e a compatibilidade com os dados antigos.
    public Guid? BarbeiroId { get; set; }
    public Guid Id { get; set; }
    public DateTimeOffset InicioUtc { get; set; }
    public DateTimeOffset FimUtc { get; set; }
    public string? Motivo { get; set; }
}

public sealed class Agendamento
{
    // Nulo mantém a agenda do titular e a compatibilidade com os dados antigos.
    public Guid? BarbeiroId { get; set; }
    public Guid Id { get; set; }
    public Usuario? Barbeiro { get; set; }
    public Guid ClienteId { get; set; }
    public Usuario Cliente { get; set; } = null!;
    public Guid ServicoId { get; set; }
    public Servico Servico { get; set; } = null!;
    public string ServicoNomeReservado { get; set; } = "";
    public decimal PrecoReservado { get; set; }
    public int DuracaoMinutosReservada { get; set; }
    public DateTimeOffset InicioUtc { get; set; }
    public DateTimeOffset FimUtc { get; set; }
    public StatusAgendamento Status { get; set; } = StatusAgendamento.Pendente;
    public string? Observacao { get; set; }
    public string TelefoneContato { get; set; } = "";
    public DateTimeOffset CriadoEm { get; set; }
    public DateTimeOffset AtualizadoEm { get; set; }
    /// <summary>Token de concorrência para concluir vs cancelar.</summary>
    public uint Xmin { get; set; }
}
