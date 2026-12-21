using System.ComponentModel.DataAnnotations;
namespace MaiqueBarber.Api.DTOs;

public sealed record ProfissionalResponse(Guid Id, string Nome);
public sealed record MembroEquipeResponse(Guid Id, string Nome, string Email, bool Ativo, bool ConvitePendente);
public sealed record EquipeResponse(bool PodeAdministrar, IReadOnlyList<MembroEquipeResponse> Membros);
public sealed record ConviteEquipeResponse(Guid Id, string Codigo, DateTimeOffset ExpiraEm);

public sealed class CriarMembroRequest
{
    [Required, StringLength(120)] public string Nome { get; init; } = "";
    [Required, EmailAddress, StringLength(180)] public string Email { get; init; } = "";
}

public sealed class AtivarConviteRequest
{
    [Required, StringLength(64, MinimumLength = 64)]
    [RegularExpression("^[0-9A-F]{64}$")]
    public string Codigo { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 16)]
    public string Senha { get; init; } = "";
}

public sealed class AtualizarMembroRequest
{
    [Required] public bool? Ativo { get; init; }
}
