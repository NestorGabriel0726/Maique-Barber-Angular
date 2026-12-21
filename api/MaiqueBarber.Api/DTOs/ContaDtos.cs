using System.ComponentModel.DataAnnotations;

namespace MaiqueBarber.Api.DTOs;

public sealed class AlterarSenhaRequest
{
    [Required, StringLength(128)] public string SenhaAtual { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string NovaSenha { get; init; } = "";
}

public sealed class SolicitarEmailRequest
{
    [Required, StringLength(128)] public string SenhaAtual { get; init; } = "";
    [Required, EmailAddress, StringLength(180)] public string NovoEmail { get; init; } = "";
}

public sealed class RecuperarSenhaRequest
{
    [Required, EmailAddress, StringLength(180)] public string Email { get; init; } = "";
}

public class CodigoContaRequest
{
    [Required, StringLength(64, MinimumLength = 64), RegularExpression("^[0-9A-F]{64}$")]
    public string Codigo { get; init; } = "";
}

public sealed class RedefinirSenhaRequest : CodigoContaRequest
{
    [Required, StringLength(128, MinimumLength = 12)] public string NovaSenha { get; init; } = "";
}
