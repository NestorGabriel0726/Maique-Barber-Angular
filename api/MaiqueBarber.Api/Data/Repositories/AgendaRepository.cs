using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MaiqueBarber.Api.Data.Repositories;

public sealed record IntervaloAgenda(DateTimeOffset InicioUtc, DateTimeOffset FimUtc);

public sealed class AgendaRepository(BarberDbContext db, IAgendamentoLockGate lockGate)
{
    public Task<List<Expediente>> ListarExpediente(int diaSemana, Guid? barbeiroId = null) =>
        db.Expedientes.AsNoTracking()
            .Where(e => e.BarbeiroId == barbeiroId && e.Ativo && e.DiaSemana == diaSemana)
            .OrderBy(e => e.InicioLocal)
            .ToListAsync();

    public Task<List<Expediente>> ListarExpedienteSemanal(Guid? barbeiroId = null) =>
        db.Expedientes.AsNoTracking().Where(e => e.BarbeiroId == barbeiroId && e.Ativo)
            .OrderBy(e => e.DiaSemana).ThenBy(e => e.InicioLocal).ToListAsync();

    public async Task SubstituirExpediente(int dia, IReadOnlyList<Expediente> periodos, Guid? barbeiroId = null)
    {
        var existentes = db.Expedientes.Where(e => e.DiaSemana == dia && e.BarbeiroId == barbeiroId);
        if (periodos.Count == 0)
            await existentes.Where(e => e.Ativo).ExecuteUpdateAsync(p => p.SetProperty(e => e.Ativo, false));
        else
            await existentes.ExecuteDeleteAsync();
        db.Expedientes.AddRange(periodos);
        await Salvar();
    }

    public Task<List<IntervaloAgenda>> ListarIntervalosVigentes(DateTimeOffset agora, Guid? barbeiroId = null) =>
        db.Agendamentos.AsNoTracking()
            .Where(a => a.BarbeiroId == barbeiroId && a.Status != StatusAgendamento.Cancelado && a.FimUtc > agora)
            .OrderBy(a => a.InicioUtc).Select(a => new IntervaloAgenda(a.InicioUtc, a.FimUtc)).ToListAsync();

    public Task<IntervaloAgenda?> PrimeiroIntervaloSobreposto(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        ConsultarSobrepostos(inicioUtc, fimUtc, barbeiroId).AsNoTracking()
            .OrderBy(a => a.InicioUtc)
            .Select(a => new IntervaloAgenda(a.InicioUtc, a.FimUtc)).FirstOrDefaultAsync();

    public Task<List<Bloqueio>> ListarBloqueiosVigentes(DateTimeOffset agora, Guid? barbeiroId = null) =>
        db.Bloqueios.AsNoTracking().Where(b => b.BarbeiroId == barbeiroId && b.FimUtc > agora).OrderBy(b => b.InicioUtc).ToListAsync();

    public Task<Bloqueio?> BuscarBloqueio(Guid id, Guid? barbeiroId = null) =>
        db.Bloqueios.SingleOrDefaultAsync(b => b.Id == id && b.BarbeiroId == barbeiroId);

    public async Task InserirBloqueio(Bloqueio bloqueio)
    {
        db.Bloqueios.Add(bloqueio);
        await Salvar();
    }

    public async Task RemoverBloqueio(Bloqueio bloqueio)
    {
        db.Bloqueios.Remove(bloqueio);
        await Salvar();
    }

    private IQueryable<Agendamento> ConsultarSobrepostos(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        db.Agendamentos.Where(a => a.BarbeiroId == barbeiroId && a.Status != StatusAgendamento.Cancelado
                                    && a.InicioUtc < fimUtc && inicioUtc < a.FimUtc);

    private IQueryable<Bloqueio> ConsultarBloqueios(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        db.Bloqueios.Where(b => b.BarbeiroId == barbeiroId && b.InicioUtc < fimUtc && inicioUtc < b.FimUtc);

    public Task<bool> ExisteSobreposicao(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        ConsultarSobrepostos(inicioUtc, fimUtc, barbeiroId).AnyAsync();

    public Task<bool> ExisteBloqueio(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        ConsultarBloqueios(inicioUtc, fimUtc, barbeiroId).AnyAsync();

    public Task<List<IntervaloAgenda>> ListarOcupados(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        ConsultarSobrepostos(inicioUtc, fimUtc, barbeiroId).AsNoTracking()
            .Select(a => new IntervaloAgenda(a.InicioUtc, a.FimUtc)).ToListAsync();

    public Task<List<IntervaloAgenda>> ListarBloqueios(DateTimeOffset inicioUtc, DateTimeOffset fimUtc, Guid? barbeiroId = null) =>
        ConsultarBloqueios(inicioUtc, fimUtc, barbeiroId).AsNoTracking()
            .Select(b => new IntervaloAgenda(b.InicioUtc, b.FimUtc)).ToListAsync();

    private IQueryable<Agendamento> ConsultarComDetalhes() =>
        db.Agendamentos.AsNoTracking().Include(a => a.Cliente).Include(a => a.Barbeiro);

    public Task<Agendamento> BuscarComDetalhes(Guid id) =>
        ConsultarComDetalhes().SingleAsync(a => a.Id == id);

    public Task<Agendamento?> Buscar(Guid id) =>
        db.Agendamentos.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id);

    public Task<List<Agendamento>> ListarDoCliente(Guid clienteId) =>
        ConsultarComDetalhes().Where(a => a.ClienteId == clienteId)
            .OrderByDescending(a => a.InicioUtc).ToListAsync();

    public Task<List<Agendamento>> ListarDoDia(DateTimeOffset inicio, DateTimeOffset fim, Guid? barbeiroId = null) =>
        ConsultarComDetalhes().Where(a => a.BarbeiroId == barbeiroId && a.InicioUtc >= inicio && a.InicioUtc < fim)
            .OrderBy(a => a.InicioUtc).ToListAsync();

    public async Task Inserir(Agendamento agendamento)
    {
        db.Agendamentos.Add(agendamento);
        await Salvar();
    }

    public Task Salvar() => db.SaveChangesAsync();

    /// <summary>Executa leitura, decisão e gravação sob a mesma transação.</summary>
    public async Task ExecutarEmTransacao(Func<Task> acao, bool converterFalhaDeGravacaoEmConflito = false)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await acao();
            await tx.CommitAsync();
        }
        catch (Exception ex) when (ConflitoPersistencia.EhConcorrencia(ex)
                                   || (converterFalhaDeGravacaoEmConflito && ex is DbUpdateException))
        {
            db.ChangeTracker.Clear();
            try { await tx.RollbackAsync(); } catch { /* já encerrada */ }
            throw new ConflitoPersistenciaException(ex);
        }
    }

    /// <summary>Bloqueia a linha até o fim da transação para serializar concluir e cancelar.</summary>
    public async Task<Agendamento?> CarregarParaAtualizar(Guid id, string operacao)
    {
        var tx = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("A atualização exige uma transação de agenda.");

        await lockGate.BeforeAcquireAsync(operacao, id);

        var connection = db.Database.GetDbConnection();
        await using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = tx.GetDbTransaction();
            cmd.CommandText = """SELECT 1 FROM agendamentos WHERE "Id" = @id FOR UPDATE""";
            var p = cmd.CreateParameter();
            p.ParameterName = "id";
            p.Value = id;
            cmd.Parameters.Add(p);
            await cmd.ExecuteScalarAsync();
        }

        await lockGate.AfterAcquireAsync(operacao, id);
        return await db.Agendamentos.SingleOrDefaultAsync(a => a.Id == id);
    }
}
