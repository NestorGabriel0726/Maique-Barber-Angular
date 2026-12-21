using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MaiqueBarber.Api.Tests;

public sealed class ContaIntegrationTests
{
    private const string Cliente = "cliente.demo@maique.barber";
    private const string Barbeiro = "maique@barber.com";
    private const string Original = "Demo@123456";
    private const string Nova = "SenhaFicticia-Nova2027";
    private const string Conta = "/api/conta";
    private const string Publica = "/api/auth/conta";

    [Theory]
    [InlineData(Cliente, "Cliente")]
    [InlineData(Barbeiro, "Barbeiro")]
    public async Task PerfilNomeTelefoneESenha_FuncionamNosDoisPapeis(string login, string papel)
    {
        await using var factory = new ContaFactory();
        using var c = await Entrar(factory, login, Original);
        using var sessaoAntiga = await Entrar(factory, login, Original);
        var inicial = (await c.GetFromJsonAsync<PerfilResponse>(Conta))!;
        var novo = new { nome = "Nome alterado", telefone = "71981234567", papel = "Admin", email = "intruso@exemplo.test" };
        using var result = await c.PutAsJsonAsync(Conta, novo);
        var perfil = (await result.Content.ReadFromJsonAsync<PerfilResponse>())!;
        Assert.Equal(inicial.Id, perfil.Id);
        Assert.Equal(papel, perfil.Papel);
        Assert.Equal(login, perfil.Email);
        Assert.Equal(novo.nome, perfil.Nome);
        Assert.Equal("(71) 98123-4567", perfil.Telefone);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync(Conta + "/senha", new { senhaAtual = "incorreta", novaSenha = Nova })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(Conta)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PutAsJsonAsync(Conta + "/senha", new { senhaAtual = Original, novaSenha = Nova })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sessaoAntiga.GetAsync(Conta)).StatusCode);
        using var anonimo = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(anonimo, login, Original)).StatusCode);
        using var novaSessao = await Entrar(factory, login, Nova);
        Assert.Equal(perfil, await novaSessao.GetFromJsonAsync<PerfilResponse>(Conta));
    }

    [Fact]
    public async Task EmailSoMudaAposConfirmacao_ERevogaSessoes_SemReutilizacao()
    {
        await using var factory = new ContaFactory();
        using var c = await Entrar(factory, Barbeiro, Original);
        using var anonimo = factory.CreateClient();
        const string novoEmail = "nova.caixa@exemplo.test";
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync(Conta + "/email", new { senhaAtual = Original, novoEmail = Cliente })).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await c.PostAsJsonAsync(Conta + "/email", new { senhaAtual = Original, novoEmail })).StatusCode);
        Assert.Equal(Barbeiro, (await c.GetFromJsonAsync<PerfilResponse>(Conta))!.Email);
        var msg = Assert.Single(factory.Caixa.Enviados);
        Assert.Equal(novoEmail, msg.Destino);
        var codigo = Codigo(msg.Texto, "confirmar-email");
        Assert.Equal(HttpStatusCode.NoContent, (await anonimo.PostAsJsonAsync(Publica + "/confirmar-email", new { codigo })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.PostAsJsonAsync(Publica + "/confirmar-email", new { codigo })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(Conta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(anonimo, Barbeiro, Original)).StatusCode);
        using var titular = await Entrar(factory, novoEmail, Original);
        Assert.True((await titular.GetFromJsonAsync<EquipeResponse>("/api/barbeiro/equipe"))!.PodeAdministrar);
    }

    [Fact]
    public async Task Recuperacao_TemRespostaGenerica_Expira_EInvalidaSessoes()
    {
        await using var factory = new ContaFactory();
        using var c = await Entrar(factory, Cliente, Original);
        using var anonimo = factory.CreateClient();
        using var desconhecido = await anonimo.PostAsJsonAsync(Publica + "/recuperar-senha", new { email = "nao-existe@exemplo.test" });
        using var existente = await anonimo.PostAsJsonAsync(Publica + "/recuperar-senha", new { email = Cliente });
        Assert.Equal(HttpStatusCode.Accepted, desconhecido.StatusCode);
        Assert.Equal(desconhecido.StatusCode, existente.StatusCode);
        Assert.Equal(await desconhecido.Content.ReadAsStringAsync(), await existente.Content.ReadAsStringAsync());
        var antiga = Assert.Single(factory.Caixa.Enviados);
        Assert.Equal(Cliente, antiga.Destino);
        var codigo = Codigo(antiga.Texto, "redefinir-senha");
        Assert.Equal(HttpStatusCode.Accepted, (await anonimo.PostAsJsonAsync(Publica + "/recuperar-senha", new { email = Cliente })).StatusCode);
        Assert.Single(factory.Caixa.Enviados);
        factory.Clock.SetUtcNow(factory.Clock.GetUtcNow().AddMinutes(31));
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.PostAsJsonAsync(Publica + "/redefinir-senha", new { codigo, novaSenha = Nova })).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await anonimo.PostAsJsonAsync(Publica + "/recuperar-senha", new { email = Cliente })).StatusCode);
        codigo = Codigo(factory.Caixa.Enviados.Last().Texto, "redefinir-senha");
        Assert.Equal(HttpStatusCode.NoContent, (await anonimo.PostAsJsonAsync(Publica + "/redefinir-senha", new { codigo, novaSenha = Nova })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.PostAsJsonAsync(Publica + "/redefinir-senha", new { codigo, novaSenha = Original })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(Conta)).StatusCode);
        using var novo = await Entrar(factory, Cliente, Nova);
        Assert.Equal(HttpStatusCode.OK, (await novo.GetAsync(Conta)).StatusCode);
    }

    [Fact]
    public async Task RecuperacaoSemProvedor_NaoSimulaEnvio()
    {
        await using var factory = new ApiFactory();
        using var anonimo = factory.CreateClient();
        Assert.Equal(HttpStatusCode.ServiceUnavailable,
            (await anonimo.PostAsJsonAsync(Publica + "/recuperar-senha", new { email = Cliente })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(Conta)).StatusCode);
    }

    private static Task<HttpResponseMessage> Login(HttpClient c, string email, string senha) =>
        c.PostAsJsonAsync("/api/auth/login", new { email, senha });

    private static async Task<HttpClient> Entrar(ApiFactory factory, string email, string senha)
    {
        var c = factory.CreateClient();
        using var r = await Login(c, email, senha);
        r.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await r.Content.ReadFromJsonAsync<TokenResponse>())!.Token);
        return c;
    }

    private static string Codigo(string texto, string rota)
    {
        var m = Regex.Match(texto, $"https://maique.test/{rota}#([A-F0-9]{{64}})");
        Assert.True(m.Success);
        return m.Groups[1].Value;
    }

    private sealed class ContaFactory : ApiFactory
    {
        public CaixaTeste Caixa { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ContaEmail:FrontOrigin"] = "https://maique.test"
            }));
            builder.ConfigureTestServices(s =>
            {
                s.RemoveAll<IContaEmail>();
                s.AddSingleton<IContaEmail>(Caixa);
                s.RemoveAll<IFilaRecuperacao>();
                s.AddSingleton<IFilaRecuperacao>(Caixa);
            });
        }
    }

    private sealed class CaixaTeste : IContaEmail, IFilaRecuperacao
    {
        public ConcurrentQueue<(string Destino, string Texto)> Enviados { get; } = new();
        public bool Disponivel => true;
        public Task Enviar(string destino, string assunto, string mensagem)
        { Enviados.Enqueue((destino, mensagem)); return Task.CompletedTask; }
        public bool TentarEnfileirar(string destino, string assunto, string mensagem)
        { Enviados.Enqueue((destino, mensagem)); return true; }
    }
}
