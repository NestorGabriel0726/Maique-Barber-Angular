using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Services;

public sealed class DisponibilidadeService(AgendaRepository agenda, ServicoRepository servicos, TimeProvider clock, EquipeService equipe)
{
    private const int GradeMinutos = 30;

    public async Task<DisponibilidadeResponse> Disponibilidade(string dataIso, Guid servicoId, Guid? profissionalId = null)
    {
        if (!DateOnly.TryParse(dataIso, out var data))
            throw new ApiException(StatusCodes.Status400BadRequest, "Data inválida.");

        var servico = await servicos.BuscarAtivo(servicoId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Serviço não encontrado.");

        var (barbeiroId, _) = await equipe.ResolverAgendaPublica(profissionalId);
        var diaSemana = (int)data.DayOfWeek;
        var janelas = await agenda.ListarExpediente(diaSemana, barbeiroId);

        if (janelas.Count == 0)
            return new DisponibilidadeResponse(dataIso, Array.Empty<string>());

        var diaInicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, TimeOnly.MinValue);
        var diaFimUtc = TimeZoneHelper.LocalDateTimeToUtc(data.AddDays(1), TimeOnly.MinValue);

        var ocupados = await agenda.ListarOcupados(diaInicioUtc, diaFimUtc, barbeiroId);
        var bloqueios = await agenda.ListarBloqueios(diaInicioUtc, diaFimUtc, barbeiroId);

        var agoraUtc = clock.GetUtcNow();
        var livres = new List<string>();

        foreach (var janela in janelas)
        {
            for (var ticks = janela.InicioLocal.Ticks; ticks < janela.FimLocal.Ticks; ticks += TimeSpan.TicksPerMinute * GradeMinutos)
            {
                var t = new TimeOnly(ticks);
                var inicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, t);
                var fimUtc = inicioUtc.AddMinutes(servico.DuracaoMinutos);
                var fimLocal = TimeZoneHelper.ToBahia(fimUtc);

                if (TimeOnly.FromDateTime(fimLocal.DateTime) > janela.FimLocal
                    || fimLocal.Date > data.ToDateTime(TimeOnly.MinValue).Date)
                    continue;

                if (inicioUtc <= agoraUtc)
                    continue;

                var conflitaAgendamento = ocupados.Any(o => o.InicioUtc < fimUtc && inicioUtc < o.FimUtc);
                var conflitaBloqueio = bloqueios.Any(b => b.InicioUtc < fimUtc && inicioUtc < b.FimUtc);
                if (!conflitaAgendamento && !conflitaBloqueio)
                    livres.Add(t.ToString("HH:mm"));
            }
        }

        return new DisponibilidadeResponse(dataIso, livres);
    }
}
