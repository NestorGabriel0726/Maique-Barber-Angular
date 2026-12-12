using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MaiqueBarber.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MaiqueBarber.Api.Tests;

public sealed class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public ApiIntegrationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task QuatroMetodosHttp_FuncionamNoFluxoBasico()
    {
        var client = _factory.CreateClient();
        var email = $"cliente_{Guid.NewGuid():N}@demo.test";
        var registro = await client.PostAsJsonAsync("/api/auth/register", new
        {
            nome = "Cliente Teste",
            email,
            telefone = "(71) 90000-1111",
            senha = "Demo@123456"
        });
        Assert.Equal(HttpStatusCode.OK, registro.StatusCode);
        var token = (await registro.Content.ReadFromJsonAsync<TokenDto>(JsonOpts))!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var servicos = await client.GetFromJsonAsync<List<ServicoDto>>("/api/servicos", JsonOpts);
        Assert.NotNull(servicos);
        Assert.NotEmpty(servicos!);

        var perfil = await client.PutAsJsonAsync("/api/clientes/me", new { nome = "Cliente Atualizado", telefone = "(71) 90000-2222" });
        Assert.Equal(HttpStatusCode.OK, perfil.StatusCode);

        var (data, horario) = await ProximoSlot(client, servicos[0].Id);
        var criar = await client.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = servicos[0].Id,
            data,
            horario,
            telefoneContato = "(71) 90000-2222",
            observacao = "teste"
        });
        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);
        var ag = await criar.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
        Assert.NotNull(ag);

        var del = await client.DeleteAsync($"/api/agendamentos/{ag!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        var del2 = await client.DeleteAsync($"/api/agendamentos/{ag.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del2.StatusCode);

        var historico = await client.GetFromJsonAsync<List<AgendamentoDto>>("/api/agendamentos", JsonOpts);
        Assert.Contains(historico!, h => h.Id == ag.Id && h.Status == "Cancelado");
    }

    [Fact]
    public async Task Delete_RespeitaFronteiraDeDuasHoras_EAcesso()
    {
        var client = _factory.CreateClient();
        var tokenCliente = await Login(client, "cliente.demo@maique.barber", "Demo@123456");
        var tokenBarbeiro = await Login(client, "maique@barber.com", "Demo@123456");
        var tokenOutro = await Registrar(client, $"outro_{Guid.NewGuid():N}@demo.test");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenCliente);
        var servicos = await client.GetFromJsonAsync<List<ServicoDto>>("/api/servicos", JsonOpts);
        var servicoId = servicos![0].Id;

        // Fronteira >= 2h: cria via API com horário futuro distante e depois ajusta no banco
        var (data, horario) = await ProximoSlot(client, servicoId, pular: 2);
        var criar = await client.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data,
            horario,
            telefoneContato = "(71) 98888-0000"
        });
        var ag = await criar.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);

        // Ajusta início para exatamente 2h no futuro
        await AjustarInicio(ag!.Id, DateTimeOffset.UtcNow.AddHours(2).AddMinutes(1));
        var ok = await client.DeleteAsync($"/api/agendamentos/{ag.Id}");
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

        // Novo agendamento com < 2h
        var (data2, horario2) = await ProximoSlot(client, servicoId, pular: 3);
        var criar2 = await client.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data = data2,
            horario = horario2,
            telefoneContato = "(71) 98888-0000"
        });
        var ag2 = await criar2.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
        await AjustarInicio(ag2!.Id, DateTimeOffset.UtcNow.AddHours(1).AddMinutes(30));

        var forbidden = await client.DeleteAsync($"/api/agendamentos/{ag2.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBarbeiro);
        var barbeiroCancela = await client.DeleteAsync($"/api/agendamentos/{ag2.Id}");
        Assert.Equal(HttpStatusCode.NoContent, barbeiroCancela.StatusCode);

        // Outro cliente não vê/cancela
        var (data3, horario3) = await ProximoSlot(client, servicoId, pular: 4);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenCliente);
        var criar3 = await client.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data = data3,
            horario = horario3,
            telefoneContato = "(71) 98888-0000"
        });
        var ag3 = await criar3.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenOutro);
        var notFound = await client.DeleteAsync($"/api/agendamentos/{ag3!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task Concluida_NaoPodeCancelar_EConcorrenciaComOverlap()
    {
        var client = _factory.CreateClient();
        var tokenCliente = await Login(client, "cliente.demo@maique.barber", "Demo@123456");
        var tokenBarbeiro = await Login(client, "maique@barber.com", "Demo@123456");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenCliente);
        var servicos = await client.GetFromJsonAsync<List<ServicoDto>>("/api/servicos", JsonOpts);
        var servico30 = servicos!.First(s => s.DuracaoMinutos == 30).Id;

        var (data, horario) = await ProximoSlot(client, servico30, pular: 5);
        var criar = await client.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = servico30,
            data,
            horario,
            telefoneContato = "(71) 98888-0000"
        });
        var ag = await criar.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);

        // Overlap no mesmo horário
        var overlap = await client.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = servico30,
            data,
            horario,
            telefoneContato = "(71) 98888-0000"
        });
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBarbeiro);
        var concluir = await client.PatchAsJsonAsync($"/api/barbeiro/agendamentos/{ag!.Id}/status", new { status = "Concluido" });
        Assert.Equal(HttpStatusCode.NoContent, concluir.StatusCode);

        var cancelar = await client.DeleteAsync($"/api/agendamentos/{ag.Id}");
        Assert.Equal(HttpStatusCode.Conflict, cancelar.StatusCode);
    }

    private async Task AjustarInicio(Guid id, DateTimeOffset inicioUtc)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        var ag = await db.Agendamentos.SingleAsync(a => a.Id == id);
        var duracao = ag.FimUtc - ag.InicioUtc;
        ag.InicioUtc = inicioUtc;
        ag.FimUtc = inicioUtc + duracao;
        ag.AtualizadoEm = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
    }

    private static async Task<(string data, string horario)> ProximoSlot(HttpClient client, Guid servicoId, int pular = 0)
    {
        var dia = DateOnly.FromDateTime(DateTime.UtcNow.Date).AddDays(1);
        var encontrados = 0;
        for (var i = 0; i < 30; i++)
        {
            var d = dia.AddDays(i);
            if (d.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Monday) continue;
            var resp = await client.GetFromJsonAsync<DisponibilidadeDto>($"/api/disponibilidade?data={d:yyyy-MM-dd}&servicoId={servicoId}", JsonOpts);
            if (resp?.Horarios.Count > 0)
            {
                if (encontrados++ < pular) continue;
                return (d.ToString("yyyy-MM-dd"), resp.Horarios[0]);
            }
        }
        throw new InvalidOperationException("Sem slot disponível no seed de teste.");
    }

    private static async Task<string> Login(HttpClient client, string email, string senha)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<TokenDto>(JsonOpts))!.Token;
    }

    private static async Task<string> Registrar(HttpClient client, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            nome = "Outro Cliente",
            email,
            telefone = "(71) 97777-0000",
            senha = "Demo@123456"
        });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<TokenDto>(JsonOpts))!.Token;
    }

    private sealed record TokenDto(string Token);
    private sealed record ServicoDto(Guid Id, string Nome, decimal Preco, int DuracaoMinutos);
    private sealed record AgendamentoDto(Guid Id, string Status);
    private sealed record DisponibilidadeDto(string Data, List<string> Horarios);
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"maique_test_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.Single(d => d.ServiceType == typeof(DbContextOptions<BarberDbContext>));
            services.Remove(descriptor);
            services.AddDbContext<BarberDbContext>(options =>
                options.UseNpgsql($"Host=127.0.0.1;Port=5432;Database={_dbName};Username=maique;Password=maique_dev_only"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
            db.Database.EnsureDeleted();
        }
        catch { /* banco descartável */ }
        base.Dispose(disposing);
    }
}
