namespace MaiqueBarber.Api.Data.Repositories;

/// <summary>
/// Gancho de sincronização para testes de corrida (produção: no-op).
/// Permite ordenar quem adquire o FOR UPDATE sem Thread.Sleep.
/// </summary>
public interface IAgendamentoLockGate
{
    Task BeforeAcquireAsync(string operacao, Guid agendamentoId, CancellationToken cancellationToken = default);
    Task AfterAcquireAsync(string operacao, Guid agendamentoId, CancellationToken cancellationToken = default);
}

public sealed class NoopAgendamentoLockGate : IAgendamentoLockGate
{
    public Task BeforeAcquireAsync(string operacao, Guid agendamentoId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task AfterAcquireAsync(string operacao, Guid agendamentoId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
