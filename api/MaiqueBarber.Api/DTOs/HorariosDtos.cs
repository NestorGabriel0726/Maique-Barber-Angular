using System.ComponentModel.DataAnnotations;

namespace MaiqueBarber.Api.DTOs;

public sealed record PeriodoExpediente(string Inicio, string Fim);
public sealed record DiaExpediente(int DiaSemana, IReadOnlyList<PeriodoExpediente> Periodos);
public sealed record FolgaResponse(Guid Id, string Data, string? Motivo);
public sealed record HorariosResponse(IReadOnlyList<DiaExpediente> Expediente, IReadOnlyList<FolgaResponse> Folgas);

public sealed class AtualizarExpedienteRequest
{
    // Uma lista vazia fecha o dia; a ausência da lista não é uma edição válida.
    [Required, MaxLength(6)]
    public List<PeriodoExpediente?>? Periodos { get; init; }
}

public sealed class CriarFolgaRequest
{
    [Required, StringLength(10)]
    public string Data { get; init; } = "";
    [StringLength(200)]
    public string? Motivo { get; init; }
}
