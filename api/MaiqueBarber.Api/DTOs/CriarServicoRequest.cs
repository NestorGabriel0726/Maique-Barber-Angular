using System.ComponentModel.DataAnnotations;

namespace MaiqueBarber.Api.DTOs;

public sealed class CriarServicoRequest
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

    [StringLength(240)]
    public string? Descricao { get; init; }
}
