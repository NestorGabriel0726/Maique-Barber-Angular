using System.Globalization;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Services;

public sealed class HorariosService(AgendaRepository agenda, TimeProvider clock)
{
    private static readonly CultureInfo Formato = CultureInfo.InvariantCulture;

    public async Task<IReadOnlyList<DiaExpediente>> ListarExpediente(Guid? barbeiroId = null)
    {
        var periodos = await agenda.ListarExpedienteSemanal(barbeiroId);
        return Enumerable.Range(0, 7).Select(d => new DiaExpediente(d,
            periodos.Where(p => p.DiaSemana == d)
                .Select(p => new PeriodoExpediente(p.InicioLocal.ToString("HH:mm", Formato),
                                                  p.FimLocal.ToString("HH:mm", Formato))).ToList())).ToList();
    }

    public async Task<HorariosResponse> ListarHorarios(Guid? barbeiroId = null)
    {
        var expediente = await ListarExpediente(barbeiroId);
        var folgas = (await agenda.ListarBloqueiosVigentes(clock.GetUtcNow(), barbeiroId))
            .Where(EhFolga).Select(ParaFolga).ToList();
        return new HorariosResponse(expediente, folgas);
    }

    public async Task AtualizarExpediente(int dia, AtualizarExpedienteRequest request, Guid? barbeiroId = null)
    {
        if (dia is < 0 or > 6)
            throw Erro(400, "Selecione um dia da semana válido.");

        var periodos = request.Periodos!.Select(p => LerPeriodo(dia, p, barbeiroId))
            .OrderBy(p => p.InicioLocal).ToList();

        for (var i = 1; i < periodos.Count; i++)
            if (periodos[i].InicioLocal < periodos[i - 1].FimLocal)
                throw Erro(400, "Os períodos do expediente não podem se sobrepor.");

        await Executar(async () =>
        {
            var reservas = await agenda.ListarIntervalosVigentes(clock.GetUtcNow(), barbeiroId);
            foreach (var reserva in reservas)
            {
                var inicio = TimeZoneHelper.ToBahia(reserva.InicioUtc);
                if ((int)inicio.DayOfWeek != dia) continue;

                var fim = TimeZoneHelper.ToBahia(reserva.FimUtc);
                if (inicio.Date == fim.Date && periodos.Any(p =>
                    p.InicioLocal <= TimeOnly.FromDateTime(inicio.DateTime)
                    && p.FimLocal >= TimeOnly.FromDateTime(fim.DateTime)))
                    continue;

                throw ConflitoComReserva(reserva.InicioUtc);
            }

            await agenda.SubstituirExpediente(dia, periodos, barbeiroId);
        });
    }

    public async Task<FolgaResponse> CriarFolga(CriarFolgaRequest request, Guid? barbeiroId = null)
    {
        var hoje = DateOnly.FromDateTime(TimeZoneHelper.ToBahia(clock.GetUtcNow()).DateTime);
        if (!DateOnly.TryParseExact(request.Data, "yyyy-MM-dd", Formato, DateTimeStyles.None, out var data)
            || data < hoje || data == DateOnly.MaxValue)
            throw Erro(400, "Informe uma data válida que não esteja no passado.");

        var folga = new Bloqueio
        {
            Id = Guid.NewGuid(),
            BarbeiroId = barbeiroId,
            InicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, TimeOnly.MinValue),
            FimUtc = TimeZoneHelper.LocalDateTimeToUtc(data.AddDays(1), TimeOnly.MinValue),
            Motivo = string.IsNullOrWhiteSpace(request.Motivo) ? null : request.Motivo.Trim()
        };

        await Executar(async () =>
        {
            // A reserva também lê bloqueios na sua transação serializável. Se cruzarem,
            // uma das gravações falha em vez de bloquear uma reserva recém-confirmada.
            var reservado = await agenda.PrimeiroIntervaloSobreposto(folga.InicioUtc, folga.FimUtc, barbeiroId);
            if (reservado is not null)
                throw ConflitoComReserva(reservado.InicioUtc);

            if (await agenda.ExisteBloqueio(folga.InicioUtc, folga.FimUtc, barbeiroId))
                throw Erro(409, "Já existe um bloqueio para esta data.");

            await agenda.InserirBloqueio(folga);
        });

        return ParaFolga(folga);
    }

    public async Task RemoverFolga(Guid id, Guid? barbeiroId = null) => await Executar(async () =>
    {
        var folga = await agenda.BuscarBloqueio(id, barbeiroId);
        if (folga is null || !EhFolga(folga) || folga.FimUtc <= clock.GetUtcNow())
            throw Erro(404, "Folga não encontrada.");

        await agenda.RemoverBloqueio(folga);
    });

    private static Expediente LerPeriodo(int dia, PeriodoExpediente? p, Guid? barbeiroId)
    {
        if (p is null || !TimeOnly.TryParseExact(p.Inicio, "HH:mm", Formato, DateTimeStyles.None, out var inicio)
            || !TimeOnly.TryParseExact(p.Fim, "HH:mm", Formato, DateTimeStyles.None, out var fim)
            || inicio >= fim)
            throw Erro(400, "Informe início e fim válidos. O fim deve ser posterior ao início.");

        return new Expediente { BarbeiroId = barbeiroId, Id = Guid.NewGuid(), DiaSemana = dia, InicioLocal = inicio, FimLocal = fim };
    }

    private static bool EhFolga(Bloqueio b)
    {
        var inicio = TimeZoneHelper.ToBahia(b.InicioUtc);
        var fim = TimeZoneHelper.ToBahia(b.FimUtc);
        return inicio.TimeOfDay == TimeSpan.Zero && fim.TimeOfDay == TimeSpan.Zero
            && DateOnly.FromDateTime(fim.DateTime).DayNumber - DateOnly.FromDateTime(inicio.DateTime).DayNumber == 1;
    }

    private static FolgaResponse ParaFolga(Bloqueio b) =>
        new(b.Id, TimeZoneHelper.ToBahia(b.InicioUtc).ToString("yyyy-MM-dd", Formato), b.Motivo);

    private async Task Executar(Func<Task> acao)
    {
        try { await agenda.ExecutarEmTransacao(acao); }
        catch (ConflitoPersistenciaException)
        {
            throw Erro(409, "A agenda mudou durante a edição. Atualize a página e tente novamente.");
        }
    }

    private static ApiException ConflitoComReserva(DateTimeOffset inicioUtc) =>
        Erro(409, $"Há uma reserva em {TimeZoneHelper.ToBahia(inicioUtc).ToString("dd/MM/yyyy 'às' HH:mm", Formato)}. Nenhum horário foi alterado.");

    private static ApiException Erro(int status, string mensagem) => new(status, mensagem);
}
