using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Services;

public sealed class AgendamentoService(AgendaRepository agenda, UsuarioRepository usuarios, ServicoRepository servicos, TimeProvider clock, EquipeService equipe)
{
    private static readonly TimeSpan AntecedenciaCancelamentoCliente = TimeSpan.FromHours(2);

    public async Task<AgendamentoResponse> CriarAgendamento(Guid clienteId, CriarAgendamentoRequest request)
    {
        if (!DateOnly.TryParse(request.Data, out var data) || !TimeOnly.TryParse(request.Horario, out var horario))
            throw new ApiException(StatusCodes.Status400BadRequest, "Data ou horário inválidos.");

        var cliente = await usuarios.Buscar(clienteId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Cliente não encontrado.");

        if (cliente.Papel != PapelUsuario.Cliente)
            throw new ApiException(StatusCodes.Status403Forbidden, "Apenas clientes podem criar reservas.");

        var inicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, horario);

        if (inicioUtc <= clock.GetUtcNow())
            throw new ApiException(StatusCodes.Status400BadRequest, "Não é possível agendar no passado.");

        var id = Guid.NewGuid();
        try
        {
            await agenda.ExecutarEmTransacao(async () =>
            {
                var (barbeiroId, _) = await equipe.ResolverAgendaPublica(request.BarbeiroId);

                // A mesma versão do serviço define duração, conflito e valores gravados.
                var servico = await servicos.BuscarAtivo(request.ServicoId)
                    ?? throw new ApiException(StatusCodes.Status404NotFound, "Serviço não encontrado.");
                var fimUtc = inicioUtc.AddMinutes(servico.DuracaoMinutos);

                if (!await CabeNoExpediente(data, horario, servico.DuracaoMinutos, barbeiroId))
                    throw new ApiException(StatusCodes.Status400BadRequest, "Horário fora do expediente ou da duração do serviço.");

                if (await agenda.ExisteSobreposicao(inicioUtc, fimUtc, barbeiroId))
                    throw new ApiException(StatusCodes.Status409Conflict, "Horário indisponível para a duração deste serviço.");

                if (await agenda.ExisteBloqueio(inicioUtc, fimUtc, barbeiroId))
                    throw new ApiException(StatusCodes.Status409Conflict, "Horário bloqueado na agenda.");

                var agora = clock.GetUtcNow();
                await agenda.Inserir(new Agendamento
                {
                    Id = id,
                    ClienteId = clienteId,
                    BarbeiroId = barbeiroId,
                    ServicoId = servico.Id,
                    ServicoNomeReservado = servico.Nome,
                    PrecoReservado = servico.Preco,
                    DuracaoMinutosReservada = servico.DuracaoMinutos,
                    InicioUtc = inicioUtc,
                    FimUtc = fimUtc,
                    Status = StatusAgendamento.Pendente,
                    Observacao = string.IsNullOrWhiteSpace(request.Observacao) ? null : request.Observacao.Trim(),
                    TelefoneContato = Contato.NormalizarTelefone(request.TelefoneContato),
                    CriadoEm = agora,
                    AtualizadoEm = agora
                });
            }, converterFalhaDeGravacaoEmConflito: true);
        }
        catch (ConflitoPersistenciaException)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "Horário indisponível para a duração deste serviço.");
        }

        return MontarResposta(await agenda.BuscarComDetalhes(id));
    }

    public async Task<IReadOnlyList<AgendamentoResponse>> HistoricoCliente(Guid clienteId) =>
        (await agenda.ListarDoCliente(clienteId)).Select(MontarResposta).ToList();

    public async Task CancelarAgendamento(Guid usuarioId, PapelUsuario papel, Guid agendamentoId)
    {
        var chaveAgenda = papel == PapelUsuario.Barbeiro ? await equipe.AgendaDoBarbeiro(usuarioId) : null;
        try
        {
            await agenda.ExecutarEmTransacao(async () =>
            {
                var ag = await agenda.CarregarParaAtualizar(agendamentoId, "cancelar");
                if (ag is null || !TemAcesso(ag, usuarioId, papel, chaveAgenda))
                    throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");

                if (ag.Status == StatusAgendamento.Cancelado)
                {
                    return;
                }

                if (ag.Status == StatusAgendamento.Concluido)
                    throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser cancelado.");

                // Pendente
                if (papel == PapelUsuario.Cliente)
                {
                    var restante = ag.InicioUtc - clock.GetUtcNow();
                    if (restante < AntecedenciaCancelamentoCliente)
                        throw new ApiException(StatusCodes.Status403Forbidden, "Cancelamento pelo cliente só é permitido com pelo menos 2 horas de antecedência.");
                }
                else if (papel != PapelUsuario.Barbeiro)
                {
                    throw new ApiException(StatusCodes.Status403Forbidden, "Sem permissão para cancelar.");
                }

                ag.Status = StatusAgendamento.Cancelado;
                ag.AtualizadoEm = clock.GetUtcNow();
                await agenda.Salvar();
            });
        }
        catch (ConflitoPersistenciaException)
        {
            var atual = await agenda.Buscar(agendamentoId);
            if (atual is null || !TemAcesso(atual, usuarioId, papel, chaveAgenda))
                throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");
            if (atual.Status == StatusAgendamento.Cancelado)
                return;
            throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser cancelado.");
        }
    }

    public async Task<IReadOnlyList<AgendamentoResponse>> AgendaBarbeiro(Guid barbeiroId, string dataIso)
    {
        var barbeiro = await usuarios.Buscar(barbeiroId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        if (barbeiro.Papel != PapelUsuario.Barbeiro)
            throw new ApiException(StatusCodes.Status403Forbidden, "Apenas o barbeiro pode consultar a agenda.");

        if (!DateOnly.TryParse(dataIso, out var data))
            throw new ApiException(StatusCodes.Status400BadRequest, "Data inválida.");

        var inicio = TimeZoneHelper.LocalDateTimeToUtc(data, TimeOnly.MinValue);
        var fim = TimeZoneHelper.LocalDateTimeToUtc(data.AddDays(1), TimeOnly.MinValue);

        return (await agenda.ListarDoDia(inicio, fim, await equipe.AgendaDoBarbeiro(barbeiroId))).Select(MontarResposta).ToList();
    }

    public async Task AtualizarStatusBarbeiro(Guid barbeiroId, Guid agendamentoId, AtualizarStatusRequest request)
    {
        var barbeiro = await usuarios.Buscar(barbeiroId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        if (barbeiro.Papel != PapelUsuario.Barbeiro)
            throw new ApiException(StatusCodes.Status403Forbidden, "Apenas o barbeiro pode alterar o status.");

        var chaveAgenda = await equipe.AgendaDoBarbeiro(barbeiroId);
        var novo = request.Status == "Concluido" ? StatusAgendamento.Concluido : StatusAgendamento.Cancelado;

        try
        {
            await agenda.ExecutarEmTransacao(async () =>
            {
                var ag = await agenda.CarregarParaAtualizar(agendamentoId, "concluir")
                    ?? throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");

                if (ag.BarbeiroId != chaveAgenda)
                    throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");

                if (ag.Status == StatusAgendamento.Concluido)
                    throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser alterado.");

                if (ag.Status == StatusAgendamento.Cancelado && novo == StatusAgendamento.Cancelado)
                {
                    return;
                }

                if (ag.Status == StatusAgendamento.Cancelado && novo == StatusAgendamento.Concluido)
                    throw new ApiException(StatusCodes.Status409Conflict, "Reserva cancelada não pode ser concluída.");

                if (ag.Status != StatusAgendamento.Pendente)
                    throw new ApiException(StatusCodes.Status409Conflict, "Somente reservas pendentes podem mudar de status.");

                ag.Status = novo;
                ag.AtualizadoEm = clock.GetUtcNow();
                await agenda.Salvar();
            });
        }
        catch (ConflitoPersistenciaException)
        {
            var atual = await agenda.Buscar(agendamentoId)
                ?? throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");
            if (atual.BarbeiroId != chaveAgenda)
                throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");
            if (atual.Status == StatusAgendamento.Concluido && novo == StatusAgendamento.Concluido)
                throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser alterado.");
            if (atual.Status == StatusAgendamento.Cancelado && novo == StatusAgendamento.Concluido)
                throw new ApiException(StatusCodes.Status409Conflict, "Reserva cancelada não pode ser concluída.");
            throw new ApiException(StatusCodes.Status409Conflict, "O agendamento foi alterado por outra operação. Tente novamente.");
        }
    }

    private async Task<bool> CabeNoExpediente(DateOnly data, TimeOnly inicioLocal, int duracaoMin, Guid? barbeiroId)
    {
        var dia = (int)data.DayOfWeek;
        var janelas = await agenda.ListarExpediente(dia, barbeiroId);

        var inicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, inicioLocal);
        var fimUtc = inicioUtc.AddMinutes(duracaoMin);
        var fimLocalDt = TimeZoneHelper.ToBahia(fimUtc);
        if (DateOnly.FromDateTime(fimLocalDt.DateTime) != data)
            return false;

        var fimLocal = TimeOnly.FromDateTime(fimLocalDt.DateTime);
        return janelas.Any(j => inicioLocal >= j.InicioLocal && fimLocal <= j.FimLocal);
    }

    private static bool TemAcesso(Agendamento ag, Guid usuarioId, PapelUsuario papel, Guid? agendaId) =>
        papel == PapelUsuario.Barbeiro ? ag.BarbeiroId == agendaId : ag.ClienteId == usuarioId;

    private static AgendamentoResponse MontarResposta(Agendamento ag)
    {
        var (data, horario) = TimeZoneHelper.FormatLocal(ag.InicioUtc);
        return new AgendamentoResponse(
            ag.Id,
            ag.ServicoNomeReservado,
            ag.PrecoReservado,
            ag.DuracaoMinutosReservada,
            data,
            horario,
            StatusLabel(ag.Status),
            ag.TelefoneContato,
            ag.Observacao,
            ag.Cliente.Nome,
            ag.ClienteId,
            ag.Barbeiro?.Nome);
    }

    private static string StatusLabel(StatusAgendamento s) => s switch
    {
        StatusAgendamento.Pendente => "Pendente",
        StatusAgendamento.Concluido => "Concluído",
        StatusAgendamento.Cancelado => "Cancelado",
        _ => s.ToString()
    };
}
