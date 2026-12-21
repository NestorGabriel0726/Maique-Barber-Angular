using System.Threading.Channels;

namespace MaiqueBarber.Api.Services;

public interface IFilaRecuperacao
{
    bool TentarEnfileirar(string destino, string assunto, string mensagem);
}

// A solicitação pública não espera a API de e-mail, evitando expor a existência da conta pelo tempo de envio.
public sealed class FilaRecuperacao(IServiceScopeFactory scopes, ILogger<FilaRecuperacao> logger)
    : BackgroundService, IFilaRecuperacao
{
    private readonly Channel<Mensagem> fila = Channel.CreateBounded<Mensagem>(
        new BoundedChannelOptions(64) { SingleReader = true });

    public bool TentarEnfileirar(string destino, string assunto, string mensagem) =>
        fila.Writer.TryWrite(new(destino, assunto, mensagem));

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        await foreach (var m in fila.Reader.ReadAllAsync(token))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IContaEmail>().Enviar(m.Destino, m.Assunto, m.Texto);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
            {
                logger.LogWarning("Falhou o envio de uma mensagem de recuperação.");
            }
        }
    }

    private sealed record Mensagem(string Destino, string Assunto, string Texto);
}
