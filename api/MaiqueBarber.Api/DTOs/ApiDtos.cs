using System.ComponentModel.DataAnnotations;

namespace MaiqueBarber.Api.DTOs;

public sealed class RegistroRequest
{
    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(120, ErrorMessage = "O nome deve ter até 120 caracteres.")]
    public string Nome { get; init; } = "";

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(180)]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "Informe o telefone.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "Informe um telefone válido com DDD.")]
    public string Telefone { get; init; } = "";

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(128, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 128 caracteres.")]
    public string Senha { get; init; } = "";
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(128)]
    public string Senha { get; init; } = "";
}

public sealed class AtualizarPerfilRequest
{
    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(120)]
    public string Nome { get; init; } = "";

    [Required(ErrorMessage = "Informe o telefone.")]
    [StringLength(20, MinimumLength = 10)]
    public string Telefone { get; init; } = "";
}

public sealed class CriarAgendamentoRequest
{
    public Guid? BarbeiroId { get; init; }
    [Required]
    public Guid ServicoId { get; init; }

    /// <summary>Data local America/Bahia no formato yyyy-MM-dd.</summary>
    [Required(ErrorMessage = "Informe a data.")]
    [RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Use a data no formato yyyy-MM-dd.")]
    public string Data { get; init; } = "";

    /// <summary>Horário local HH:mm.</summary>
    [Required(ErrorMessage = "Informe o horário.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Use o horário no formato HH:mm.")]
    public string Horario { get; init; } = "";

    [Required(ErrorMessage = "Informe o telefone de contato.")]
    [StringLength(20, MinimumLength = 10)]
    public string TelefoneContato { get; init; } = "";

    [StringLength(500)]
    public string? Observacao { get; init; }
}

public sealed class AtualizarStatusRequest
{
    [Required]
    [RegularExpression("^(Concluido|Cancelado)$", ErrorMessage = "Status deve ser Concluido ou Cancelado.")]
    public string Status { get; init; } = "";
}

public sealed class AtualizarServicoRequest
{
    [Required(ErrorMessage = "Informe o nome do serviço.")]
    [StringLength(120)]
    public string Nome { get; init; } = "";

    [Required(ErrorMessage = "Informe o preço.")]
    [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Informe um preço entre R$ 0,01 e R$ 99.999.999,99.")]
    public decimal? Preco { get; init; }

    [Required(ErrorMessage = "Informe a duração.")]
    [Range(1, 1440, ErrorMessage = "A duração deve estar entre 1 e 1440 minutos.")]
    public int? DuracaoMinutos { get; init; }
}

public sealed record ServicoPublicoResponse(Guid Id, string Nome, decimal Preco, int DuracaoMinutos, string? Descricao);

public sealed record TokenResponse(string Token, string Nome, string Email, string Telefone, string Papel);
public sealed record PerfilResponse(Guid Id, string Nome, string Email, string Telefone, string Papel);
public sealed record ServicoResponse(Guid Id, string Nome, decimal Preco, int DuracaoMinutos);
public sealed record DisponibilidadeResponse(string Data, IReadOnlyList<string> Horarios);
public sealed record AgendamentoResponse(
    Guid Id,
    string ServicoNome,
    decimal Preco,
    int DuracaoMinutos,
    string Data,
    string Horario,
    string Status,
    string TelefoneContato,
    string? Observacao,
    string ClienteNome,
    Guid ClienteId,
    string? BarbeiroNome = null);
