using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MaiqueBarber.Api.Services;

public sealed class BarberService(
    BarberDbContext db,
    TokenService tokens,
    TimeProvider clock,
    IAgendamentoLockGate lockGate)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private const int GradeMinutos = 30;
    private static readonly TimeSpan AntecedenciaCancelamentoCliente = TimeSpan.FromHours(2);

    public async Task<TokenResponse> Registrar(RegistroRequest request)
    {
        var email = NormalizarEmail(request.Email);
        var telefone = NormalizarTelefone(request.Telefone);
        if (await db.Usuarios.AnyAsync(u => u.Email == email))
            throw new ApiException(StatusCodes.Status409Conflict, "Este e-mail já está cadastrado.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome.Trim(),
            Email = email,
            Telefone = telefone,
            Papel = PapelUsuario.Cliente, // cadastro público nunca cria barbeiro
            CriadoEm = clock.GetUtcNow()
        };
        usuario.SenhaHash = Hasher.HashPassword(usuario, request.Senha);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return EmitirToken(usuario);
    }

    public async Task<TokenResponse> Login(LoginRequest request)
    {
        var email = NormalizarEmail(request.Email);
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Email == email);
        if (usuario is null)
            throw new ApiException(StatusCodes.Status401Unauthorized, "E-mail ou senha inválidos.");

        var check = Hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.Senha);
        if (check == PasswordVerificationResult.Failed)
            throw new ApiException(StatusCodes.Status401Unauthorized, "E-mail ou senha inválidos.");

        if (check == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.SenhaHash = Hasher.HashPassword(usuario, request.Senha);
            await db.SaveChangesAsync();
        }

        return EmitirToken(usuario);
    }

    public async Task<PerfilResponse> ObterPerfil(Guid usuarioId)
    {
        var u = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Id == usuarioId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        return new PerfilResponse(u.Id, u.Nome, u.Email, u.Telefone, u.Papel.ToString());
    }

    public async Task<PerfilResponse> AtualizarPerfil(Guid usuarioId, AtualizarPerfilRequest request)
    {
        var u = await db.Usuarios.SingleOrDefaultAsync(x => x.Id == usuarioId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        u.Nome = request.Nome.Trim();
        u.Telefone = NormalizarTelefone(request.Telefone);
        await db.SaveChangesAsync();
        return new PerfilResponse(u.Id, u.Nome, u.Email, u.Telefone, u.Papel.ToString());
    }

    public async Task<IReadOnlyList<ServicoResponse>> ListarServicos() =>
        await db.Servicos.AsNoTracking()
            .Where(s => s.Ativo)
            .OrderBy(s => s.Preco)
            .Select(s => new ServicoResponse(s.Id, s.Nome, s.Preco, s.DuracaoMinutos))
            .ToListAsync();

    public async Task<DisponibilidadeResponse> Disponibilidade(string dataIso, Guid servicoId)
    {
        if (!DateOnly.TryParse(dataIso, out var data))
            throw new ApiException(StatusCodes.Status400BadRequest, "Data inválida.");

        var servico = await db.Servicos.AsNoTracking().SingleOrDefaultAsync(s => s.Id == servicoId && s.Ativo)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Serviço não encontrado.");

        var diaSemana = (int)data.DayOfWeek;
        var janelas = await db.Expedientes.AsNoTracking()
            .Where(e => e.Ativo && e.DiaSemana == diaSemana)
            .OrderBy(e => e.InicioLocal)
            .ToListAsync();

        if (janelas.Count == 0)
            return new DisponibilidadeResponse(dataIso, Array.Empty<string>());

        var diaInicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, TimeOnly.MinValue);
        var diaFimUtc = TimeZoneHelper.LocalDateTimeToUtc(data.AddDays(1), TimeOnly.MinValue);

        var ocupados = await db.Agendamentos.AsNoTracking()
            .Where(a => a.Status != StatusAgendamento.Cancelado
                        && a.InicioUtc < diaFimUtc
                        && a.FimUtc > diaInicioUtc)
            .Select(a => new { a.InicioUtc, a.FimUtc })
            .ToListAsync();

        var bloqueios = await db.Bloqueios.AsNoTracking()
            .Where(b => b.InicioUtc < diaFimUtc && b.FimUtc > diaInicioUtc)
            .Select(b => new { b.InicioUtc, b.FimUtc })
            .ToListAsync();

        var agoraUtc = clock.GetUtcNow();
        var livres = new List<string>();

        foreach (var janela in janelas)
        {
            for (var t = janela.InicioLocal; t < janela.FimLocal; t = t.AddMinutes(GradeMinutos))
            {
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

    public async Task<AgendamentoResponse> CriarAgendamento(Guid clienteId, CriarAgendamentoRequest request)
    {
        if (!DateOnly.TryParse(request.Data, out var data) || !TimeOnly.TryParse(request.Horario, out var horario))
            throw new ApiException(StatusCodes.Status400BadRequest, "Data ou horário inválidos.");

        var servico = await db.Servicos.AsNoTracking().SingleOrDefaultAsync(s => s.Id == request.ServicoId && s.Ativo)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Serviço não encontrado.");

        var cliente = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == clienteId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Cliente não encontrado.");

        if (cliente.Papel != PapelUsuario.Cliente)
            throw new ApiException(StatusCodes.Status403Forbidden, "Apenas clientes podem criar reservas.");

        var inicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, horario);
        var fimUtc = inicioUtc.AddMinutes(servico.DuracaoMinutos);

        if (inicioUtc <= clock.GetUtcNow())
            throw new ApiException(StatusCodes.Status400BadRequest, "Não é possível agendar no passado.");

        if (!await CabeNoExpediente(data, horario, servico.DuracaoMinutos))
            throw new ApiException(StatusCodes.Status400BadRequest, "Horário fora do expediente ou da duração do serviço.");

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var overlap = await db.Agendamentos.AnyAsync(a =>
                a.Status != StatusAgendamento.Cancelado
                && a.InicioUtc < fimUtc
                && inicioUtc < a.FimUtc);

            if (overlap)
                throw new ApiException(StatusCodes.Status409Conflict, "Horário indisponível para a duração deste serviço.");

            var bloqueio = await db.Bloqueios.AnyAsync(b => b.InicioUtc < fimUtc && inicioUtc < b.FimUtc);
            if (bloqueio)
                throw new ApiException(StatusCodes.Status409Conflict, "Horário bloqueado na agenda.");

            var agora = clock.GetUtcNow();
            var ag = new Agendamento
            {
                Id = Guid.NewGuid(),
                ClienteId = clienteId,
                ServicoId = servico.Id,
                InicioUtc = inicioUtc,
                FimUtc = fimUtc,
                Status = StatusAgendamento.Pendente,
                Observacao = string.IsNullOrWhiteSpace(request.Observacao) ? null : request.Observacao.Trim(),
                TelefoneContato = NormalizarTelefone(request.TelefoneContato),
                CriadoEm = agora,
                AtualizadoEm = agora
            };
            db.Agendamentos.Add(ag);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return await MontarResposta(ag.Id);
        }
        catch (ApiException)
        {
            throw;
        }
        catch (Exception ex) when (ex is DbUpdateException || IsConcurrencyConflict(ex))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "Horário indisponível para a duração deste serviço.");
        }
    }

    public async Task<IReadOnlyList<AgendamentoResponse>> HistoricoCliente(Guid clienteId)
    {
        var ids = await db.Agendamentos.AsNoTracking()
            .Where(a => a.ClienteId == clienteId)
            .OrderByDescending(a => a.InicioUtc)
            .Select(a => a.Id)
            .ToListAsync();

        var lista = new List<AgendamentoResponse>();
        foreach (var id in ids)
            lista.Add(await MontarResposta(id));
        return lista;
    }

    public async Task CancelarAgendamento(Guid usuarioId, PapelUsuario papel, Guid agendamentoId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var ag = await CarregarAgendamentoParaAtualizacao(agendamentoId, "cancelar");
            if (ag is null || !TemAcesso(ag, usuarioId, papel))
                throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");

            if (ag.Status == StatusAgendamento.Cancelado)
            {
                await tx.CommitAsync();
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
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (ApiException)
        {
            throw;
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || IsConcurrencyConflict(ex))
        {
            db.ChangeTracker.Clear();
            try { await tx.RollbackAsync(); } catch { /* já encerrada */ }

            var atual = await db.Agendamentos.AsNoTracking().SingleOrDefaultAsync(a => a.Id == agendamentoId);
            if (atual is null || !TemAcesso(atual, usuarioId, papel))
                throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");
            if (atual.Status == StatusAgendamento.Cancelado)
                return;
            throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser cancelado.");
        }
    }

    public async Task<IReadOnlyList<AgendamentoResponse>> AgendaBarbeiro(Guid barbeiroId, string dataIso)
    {
        var barbeiro = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == barbeiroId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        if (barbeiro.Papel != PapelUsuario.Barbeiro)
            throw new ApiException(StatusCodes.Status403Forbidden, "Apenas o barbeiro pode consultar a agenda.");

        if (!DateOnly.TryParse(dataIso, out var data))
            throw new ApiException(StatusCodes.Status400BadRequest, "Data inválida.");

        var inicio = TimeZoneHelper.LocalDateTimeToUtc(data, TimeOnly.MinValue);
        var fim = TimeZoneHelper.LocalDateTimeToUtc(data.AddDays(1), TimeOnly.MinValue);

        var ids = await db.Agendamentos.AsNoTracking()
            .Where(a => a.InicioUtc >= inicio && a.InicioUtc < fim)
            .OrderBy(a => a.InicioUtc)
            .Select(a => a.Id)
            .ToListAsync();

        var lista = new List<AgendamentoResponse>();
        foreach (var id in ids)
            lista.Add(await MontarResposta(id));
        return lista;
    }

    public async Task AtualizarStatusBarbeiro(Guid barbeiroId, Guid agendamentoId, AtualizarStatusRequest request)
    {
        var barbeiro = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == barbeiroId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        if (barbeiro.Papel != PapelUsuario.Barbeiro)
            throw new ApiException(StatusCodes.Status403Forbidden, "Apenas o barbeiro pode alterar o status.");

        var novo = request.Status == "Concluido" ? StatusAgendamento.Concluido : StatusAgendamento.Cancelado;

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var ag = await CarregarAgendamentoParaAtualizacao(agendamentoId, "concluir")
                ?? throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");

            if (ag.Status == StatusAgendamento.Concluido)
                throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser alterado.");

            if (ag.Status == StatusAgendamento.Cancelado && novo == StatusAgendamento.Cancelado)
            {
                await tx.CommitAsync();
                return;
            }

            if (ag.Status == StatusAgendamento.Cancelado && novo == StatusAgendamento.Concluido)
                throw new ApiException(StatusCodes.Status409Conflict, "Reserva cancelada não pode ser concluída.");

            if (ag.Status != StatusAgendamento.Pendente)
                throw new ApiException(StatusCodes.Status409Conflict, "Somente reservas pendentes podem mudar de status.");

            ag.Status = novo;
            ag.AtualizadoEm = clock.GetUtcNow();
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (ApiException)
        {
            throw;
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || IsConcurrencyConflict(ex))
        {
            db.ChangeTracker.Clear();
            try { await tx.RollbackAsync(); } catch { /* já encerrada */ }

            var atual = await db.Agendamentos.AsNoTracking().SingleOrDefaultAsync(a => a.Id == agendamentoId)
                ?? throw new ApiException(StatusCodes.Status404NotFound, "Agendamento não encontrado.");
            if (atual.Status == StatusAgendamento.Concluido && novo == StatusAgendamento.Concluido)
                throw new ApiException(StatusCodes.Status409Conflict, "Atendimento concluído não pode ser alterado.");
            if (atual.Status == StatusAgendamento.Cancelado && novo == StatusAgendamento.Concluido)
                throw new ApiException(StatusCodes.Status409Conflict, "Reserva cancelada não pode ser concluída.");
            throw new ApiException(StatusCodes.Status409Conflict, "O agendamento foi alterado por outra operação. Tente novamente.");
        }
    }

    /// <summary>Bloqueia a linha (FOR UPDATE) para serializar concluir vs cancelar na mesma reserva.</summary>
    private async Task<Agendamento?> CarregarAgendamentoParaAtualizacao(Guid agendamentoId, string operacao)
    {
        await lockGate.BeforeAcquireAsync(operacao, agendamentoId);

        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await db.Database.OpenConnectionAsync();

        await using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            cmd.CommandText = """SELECT 1 FROM agendamentos WHERE "Id" = @id FOR UPDATE""";
            var p = cmd.CreateParameter();
            p.ParameterName = "id";
            p.Value = agendamentoId;
            cmd.Parameters.Add(p);
            await cmd.ExecuteScalarAsync();
        }

        await lockGate.AfterAcquireAsync(operacao, agendamentoId);
        return await db.Agendamentos.SingleOrDefaultAsync(a => a.Id == agendamentoId);
    }

    public static bool IsConcurrencyConflict(Exception ex)
    {
        for (var cur = ex; cur is not null; cur = cur.InnerException)
        {
            var msg = cur.Message;
            if (msg.Contains("could not serialize", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("40001", StringComparison.Ordinal)
                || msg.Contains("deadlock", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private async Task<bool> CabeNoExpediente(DateOnly data, TimeOnly inicioLocal, int duracaoMin)
    {
        var dia = (int)data.DayOfWeek;
        var janelas = await db.Expedientes.AsNoTracking()
            .Where(e => e.Ativo && e.DiaSemana == dia)
            .ToListAsync();

        var inicioUtc = TimeZoneHelper.LocalDateTimeToUtc(data, inicioLocal);
        var fimUtc = inicioUtc.AddMinutes(duracaoMin);
        var fimLocalDt = TimeZoneHelper.ToBahia(fimUtc);
        if (DateOnly.FromDateTime(fimLocalDt.DateTime) != data)
            return false;

        var fimLocal = TimeOnly.FromDateTime(fimLocalDt.DateTime);
        return janelas.Any(j => inicioLocal >= j.InicioLocal && fimLocal <= j.FimLocal);
    }

    private static bool TemAcesso(Agendamento ag, Guid usuarioId, PapelUsuario papel) =>
        papel == PapelUsuario.Barbeiro || ag.ClienteId == usuarioId;

    private async Task<AgendamentoResponse> MontarResposta(Guid id)
    {
        var ag = await db.Agendamentos.AsNoTracking()
            .Include(a => a.Servico)
            .Include(a => a.Cliente)
            .SingleAsync(a => a.Id == id);

        var (data, horario) = TimeZoneHelper.FormatLocal(ag.InicioUtc);
        return new AgendamentoResponse(
            ag.Id,
            ag.Servico.Nome,
            ag.Servico.Preco,
            ag.Servico.DuracaoMinutos,
            data,
            horario,
            StatusLabel(ag.Status),
            ag.TelefoneContato,
            ag.Observacao,
            ag.Cliente.Nome,
            ag.ClienteId);
    }

    private static string StatusLabel(StatusAgendamento s) => s switch
    {
        StatusAgendamento.Pendente => "Pendente",
        StatusAgendamento.Concluido => "Concluído",
        StatusAgendamento.Cancelado => "Cancelado",
        _ => s.ToString()
    };

    private TokenResponse EmitirToken(Usuario u) =>
        new(tokens.Criar(u), u.Nome, u.Email, u.Telefone, u.Papel.ToString());

    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    private static string NormalizarTelefone(string telefone)
    {
        var digits = new string(telefone.Where(char.IsDigit).ToArray());
        if (digits.Length < 10 || digits.Length > 11)
            throw new ApiException(StatusCodes.Status400BadRequest, "Informe um telefone válido com DDD.");
        return digits.Length == 11
            ? $"({digits[..2]}) {digits[2..7]}-{digits[7..]}"
            : $"({digits[..2]}) {digits[2..6]}-{digits[6..]}";
    }
}
