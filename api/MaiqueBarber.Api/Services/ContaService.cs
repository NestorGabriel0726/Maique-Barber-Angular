using System.Security.Cryptography;
using System.Text;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MaiqueBarber.Api.Services;

public sealed class ContaService(
    UsuarioRepository usuarios, IContaEmail email, IFilaRecuperacao fila, IConfiguration config, IHostEnvironment host,
    TimeProvider clock, ILogger<ContaService> logger)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private static readonly TimeSpan Duracao = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(2);

    public async Task AlterarSenha(Guid id, AlterarSenhaRequest request)
    {
        var u = await Carregar(id);
        ConfirmarSenhaAtual(u, request.SenhaAtual);
        if (request.NovaSenha == request.SenhaAtual)
            throw new ApiException(400, "Escolha uma senha diferente da atual.");
        u.SenhaHash = Hasher.HashPassword(u, request.NovaSenha);
        Revogar(u);
        await Salvar();
    }

    public async Task SolicitarEmail(Guid id, SolicitarEmailRequest request)
    {
        var origem = OrigemConfirmacao();
        var u = await Carregar(id);
        ConfirmarSenhaAtual(u, request.SenhaAtual);
        var novo = Normalizar(request.NovoEmail);
        if (novo == u.Email)
            throw new ApiException(400, "Informe um e-mail diferente do atual.");
        if (await usuarios.EmailExiste(novo))
            throw new ApiException(409, "Este e-mail já está em uso.");
        var agora = clock.GetUtcNow();
        if (u.ConfirmacaoEmailSolicitadaEm + Intervalo > agora)
            throw new ApiException(429, "Aguarde alguns minutos para solicitar outro link.");
        var codigo = NovoCodigo();
        u.EmailPendente = novo;
        u.ConfirmacaoEmailHash = Hash(codigo);
        u.ConfirmacaoEmailExpiraEm = agora + Duracao;
        u.ConfirmacaoEmailSolicitadaEm = agora;
        await Salvar();
        if (!await Enviar(novo, "Confirme seu novo e-mail no Maique Barber",
            Link(origem, "confirmar-email", codigo)))
            throw new ApiException(503, "Não foi possível enviar a confirmação agora.");
    }

    public async Task ConfirmarEmail(CodigoContaRequest request)
    {
        var u = await usuarios.CarregarPorConfirmacaoEmail(Hash(request.Codigo));
        if (u?.EmailPendente is not { } destino || u.ConfirmacaoEmailExpiraEm is not { } limite
            || limite <= clock.GetUtcNow())
            throw LinkInvalido();
        if (await usuarios.EmailExiste(destino))
            throw new ApiException(409, "Este e-mail já está em uso.");
        u.Email = destino;
        Revogar(u);
        await Salvar();
    }

    public async Task SolicitarRecuperacao(RecuperarSenhaRequest request)
    {
        var origem = OrigemConfirmacao();
        var u = await usuarios.CarregarPorEmail(Normalizar(request.Email));
        var agora = clock.GetUtcNow();
        // Convites de equipe pendentes só são ativados pelo link gerado pelo titular.
        if (u is null || u.SenhaHash.Length == 0 || u.RecuperacaoSolicitadaEm + Intervalo > agora)
            return;
        var codigo = NovoCodigo();
        u.RecuperacaoHash = Hash(codigo);
        u.RecuperacaoExpiraEm = agora + Duracao;
        u.RecuperacaoSolicitadaEm = agora;
        try { await usuarios.Salvar(); }
        catch (DbUpdateConcurrencyException) { return; }
        // Nunca retorne o código nem diga se o endereço existe.
        if (!fila.TentarEnfileirar(u.Email, "Redefina sua senha no Maique Barber",
            Corpo(Link(origem, "redefinir-senha", codigo))))
            logger.LogWarning("A fila de mensagens de recuperação está cheia.");
    }

    public async Task RedefinirSenha(RedefinirSenhaRequest request)
    {
        var u = await usuarios.CarregarPorRecuperacao(Hash(request.Codigo));
        if (u is null || u.SenhaHash.Length == 0 || u.RecuperacaoExpiraEm is not { } limite
            || limite <= clock.GetUtcNow())
            throw LinkInvalido();
        u.SenhaHash = Hasher.HashPassword(u, request.NovaSenha);
        Revogar(u);
        await Salvar();
    }

    private Uri OrigemConfirmacao()
    {
        if (!email.Disponivel || !Uri.TryCreate(config["ContaEmail:FrontOrigin"], UriKind.Absolute, out var uri)
            || !(uri.Scheme == Uri.UriSchemeHttps || (host.IsDevelopment() && uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp))
            || uri.PathAndQuery != "/" || uri.Fragment.Length != 0 || uri.UserInfo.Length != 0)
            throw new ApiException(503, "O envio de e-mail ainda não está disponível.");
        return uri;
    }

    private async Task<bool> Enviar(string destino, string assunto, string link)
    {
        try
        {
            await email.Enviar(destino, assunto, Corpo(link));
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning("Falhou o envio de uma mensagem transacional da conta.");
            return false;
        }
    }

    private async Task<Usuario> Carregar(Guid id) =>
        await usuarios.CarregarParaEditar(id) ?? throw new ApiException(404, "Conta não encontrada.");

    private static void ConfirmarSenhaAtual(Usuario u, string senha)
    {
        if (u.SenhaHash.Length == 0 || Hasher.VerifyHashedPassword(u, u.SenhaHash, senha) == PasswordVerificationResult.Failed)
            throw new ApiException(400, "A senha atual está incorreta.");
    }

    private static void Revogar(Usuario u)
    {
        u.VersaoSessao = Guid.NewGuid();
        u.RecuperacaoHash = null;
        u.RecuperacaoExpiraEm = null;
        u.ConfirmacaoEmailHash = null;
        u.ConfirmacaoEmailExpiraEm = null;
        u.EmailPendente = null;
    }

    private async Task Salvar()
    {
        try { await usuarios.Salvar(); }
        catch (DbUpdateConcurrencyException)
        { throw new ApiException(409, "A conta mudou. Atualize a página e tente novamente."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg
            && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        { throw new ApiException(409, "Este e-mail já está em uso."); }
    }

    private static string Corpo(string link) =>
        $"Abra este link para confirmar a solicitação: {link}\n\nO link é de uso único e expira em 30 minutos. Se você não fez a solicitação, ignore esta mensagem.";

    private static ApiException LinkInvalido() => new(400, "Link inválido, expirado ou já usado.");
    private static string Link(Uri origem, string rota, string codigo) => new Uri(origem, $"{rota}#{codigo}").AbsoluteUri;
    private static string Normalizar(string valor) => valor.Trim().ToLowerInvariant();
    private static string NovoCodigo() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private static string Hash(string codigo) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(codigo)));
}
