using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

// PreferWinner gate vive neste assembly de testes.

namespace MaiqueBarber.Api.Tests;

public sealed class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public ApiIntegrationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Perfil_AtualizaSomenteNomeETelefone_EPersiste()
    {
        using var cliente = await ClienteAutenticado();
        var antes = (await cliente.GetFromJsonAsync<PerfilResponse>("/api/clientes/me", JsonOpts))!;

        using var resposta = await cliente.PutAsJsonAsync("/api/clientes/me", new
        {
            nome = "  Cliente Renomeado  ",
            telefone = "71987654321"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var esperado = antes with { Nome = "Cliente Renomeado", Telefone = "(71) 98765-4321" };
        Assert.Equal(esperado, await resposta.Content.ReadFromJsonAsync<PerfilResponse>(JsonOpts));
        Assert.Equal(esperado, await cliente.GetFromJsonAsync<PerfilResponse>("/api/clientes/me", JsonOpts));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        var salvo = await db.Usuarios.AsNoTracking().SingleAsync(u => u.Id == antes.Id);
        Assert.Equal(esperado.Nome, salvo.Nome);
        Assert.Equal(esperado.Telefone, salvo.Telefone);
        Assert.Equal(antes.Email, salvo.Email);
        Assert.Equal(PapelUsuario.Cliente, salvo.Papel);
    }

    [Fact]
    public async Task Concorrencia_HorariosSobrepostos_Um201_Um409_ESoUmaNoBanco()
    {
        var clientA = await ClienteAutenticado();
        var clientB = await ClienteAutenticado();
        var servicos = await ListarServicos(clientA);
        var id60 = servicos.First(s => s.DuracaoMinutos == 60).Id;
        var id30 = servicos.First(s => s.DuracaoMinutos == 30).Id;

        var dia = await ProximoDiaUtilComSlots(clientA, id60);
        // 09:00–10:00 e 09:30–10:00 se sobrepõem pela duração
        var t1 = clientA.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = id60,
            data = dia,
            horario = "09:00",
            telefoneContato = "(71) 90000-1001"
        });
        var t2 = clientB.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = id30,
            data = dia,
            horario = "09:30",
            telefoneContato = "(71) 90000-1002"
        });

        var results = await Task.WhenAll(t1, t2);
        var codes = results.Select(r => r.StatusCode).OrderBy(c => c).ToArray();
        Assert.Contains(HttpStatusCode.Created, codes);
        Assert.Contains(HttpStatusCode.Conflict, codes);
        Assert.Equal(2, codes.Length);

        var inicio = TimeZoneHelper.LocalDateTimeToUtc(DateOnly.Parse(dia), new TimeOnly(9, 0));
        var fim = TimeZoneHelper.LocalDateTimeToUtc(DateOnly.Parse(dia), new TimeOnly(10, 0));
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        var ativos = await db.Agendamentos.CountAsync(a =>
            a.Status != StatusAgendamento.Cancelado
            && a.InicioUtc < fim
            && inicio < a.FimUtc);
        Assert.Equal(1, ativos);
    }

    [Fact]
    public async Task Concorrencia_HorariosConsecutivos_Ambos201()
    {
        var clientA = await ClienteAutenticado();
        var clientB = await ClienteAutenticado();
        var servicos = await ListarServicos(clientA);
        var id30 = servicos.First(s => s.DuracaoMinutos == 30).Id;
        var dia = await ProximoDiaUtilComSlots(clientA, id30);

        var r1 = await clientA.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = id30,
            data = dia,
            horario = "10:00",
            telefoneContato = "(71) 90000-2001"
        });
        var r2 = await clientB.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId = id30,
            data = dia,
            horario = "10:30",
            telefoneContato = "(71) 90000-2002"
        });

        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        Assert.Equal(HttpStatusCode.Created, r2.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        var a1 = await r1.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
        var a2 = await r2.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
        var noBanco = await db.Agendamentos.CountAsync(a => a.Id == a1!.Id || a.Id == a2!.Id);
        Assert.Equal(2, noBanco);

        var e1 = await db.Agendamentos.SingleAsync(a => a.Id == a1!.Id);
        var e2 = await db.Agendamentos.SingleAsync(a => a.Id == a2!.Id);
        Assert.Equal(e1.FimUtc, e2.InicioUtc);
    }

    [Fact]
    public async Task Isolamento_ClienteSoVeEGerenciaPropriasReservas_ENaoAcessaPainel()
    {
        var dono = await ClienteAutenticado();
        var outro = await ClienteAutenticado();
        var barbeiro = await LoginBarbeiro();
        var servicos = await ListarServicos(dono);
        var servicoId = servicos.First(s => s.DuracaoMinutos == 30).Id;
        var dia = await ProximoDiaUtilComSlots(dono, servicoId);

        var criado = await dono.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data = dia,
            horario = "11:00",
            telefoneContato = "(71) 90000-3001"
        });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var ag = await criado.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);

        var histOutro = await outro.GetFromJsonAsync<List<AgendamentoDto>>("/api/agendamentos", JsonOpts);
        Assert.DoesNotContain(histOutro!, h => h.Id == ag!.Id);

        var histDono = await dono.GetFromJsonAsync<List<AgendamentoDto>>("/api/agendamentos", JsonOpts);
        Assert.Contains(histDono!, h => h.Id == ag!.Id);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
            var entity = await db.Agendamentos.AsNoTracking().SingleAsync(a => a.Id == ag!.Id);
            var donoId = await ObterUsuarioIdDoToken(dono);
            Assert.Equal(donoId, entity.ClienteId);
            Assert.False(await db.Agendamentos.AnyAsync(a => a.Id == ag.Id && a.ClienteId != donoId));
        }

        var delOutro = await outro.DeleteAsync($"/api/agendamentos/{ag!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, delOutro.StatusCode);

        var painel = await outro.GetAsync($"/api/barbeiro/agenda?data={dia}");
        Assert.Equal(HttpStatusCode.Forbidden, painel.StatusCode);

        barbeiro.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginBarbeiroToken());
        var agenda = await barbeiro.GetAsync($"/api/barbeiro/agenda?data={dia}");
        Assert.Equal(HttpStatusCode.OK, agenda.StatusCode);
    }

    [Fact]
    public async Task Isolamento_CadastroPublicoNaoAtribuiPapelBarbeiro()
    {
        var client = _factory.CreateClient();
        var email = $"sempapel_{Guid.NewGuid():N}@demo.test";
        var resp = await client.PostAsync("/api/auth/register", new StringContent(JsonSerializer.Serialize(new
        {
            nome = "Tentativa Escalacao",
            email,
            telefone = "(71) 90000-4001",
            senha = "Demo@123456",
            papel = "Barbeiro",
            Papel = 1
        }), Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var token = (await resp.Content.ReadFromJsonAsync<TokenDto>(JsonOpts))!;
        Assert.Equal("Cliente", token.Papel);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        var user = await db.Usuarios.SingleAsync(u => u.Email == email);
        Assert.Equal(PapelUsuario.Cliente, user.Papel);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        var painel = await client.GetAsync("/api/barbeiro/agenda?data=2026-12-15");
        Assert.Equal(HttpStatusCode.Forbidden, painel.StatusCode);
    }

    [Fact]
    public async Task Cancelamento_RelogioControlado_FronteiraExata_Idempotencia_EConcluida()
    {
        var clock = _factory.Clock;
        var agora = new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
        clock.SetUtcNow(agora);

        var cliente = await ClienteAutenticado();
        var barbeiroToken = await LoginBarbeiroToken();
        var barbeiro = _factory.CreateClient();
        barbeiro.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", barbeiroToken);

        var servicos = await ListarServicos(cliente);
        var servicoId = servicos.First(s => s.DuracaoMinutos == 30).Id;
        var dia = "2026-12-16"; // quarta
        clock.SetUtcNow(agora); // ainda antes do dia do corte

        // Reserva A: início 16:00 UTC no dia seguinte → dono cancela exatamente 2h antes
        var criarA = await cliente.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data = dia,
            horario = "13:00", // Bahia UTC-3 → 16:00 UTC
            telefoneContato = "(71) 90000-5001"
        });
        Assert.Equal(HttpStatusCode.Created, criarA.StatusCode);
        var agA = await criarA.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
            var entity = await db.Agendamentos.SingleAsync(a => a.Id == agA!.Id);
            var inicio = entity.InicioUtc;
            clock.SetUtcNow(inicio - TimeSpan.FromHours(2));
            var ok = await cliente.DeleteAsync($"/api/agendamentos/{agA.Id}");
            Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

            var repetir = await cliente.DeleteAsync($"/api/agendamentos/{agA.Id}");
            Assert.Equal(HttpStatusCode.NoContent, repetir.StatusCode);
            entity = await db.Agendamentos.AsNoTracking().SingleAsync(a => a.Id == agA.Id);
            Assert.Equal(StatusAgendamento.Cancelado, entity.Status);
            Assert.Equal(1, await db.Agendamentos.CountAsync(a => a.Id == agA.Id));
        }

        // Reserva B: 1h59m59s → 403 para cliente; barbeiro cancela
        clock.SetUtcNow(agora);
        var criarB = await cliente.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data = dia,
            horario = "14:00",
            telefoneContato = "(71) 90000-5002"
        });
        Assert.Equal(HttpStatusCode.Created, criarB.StatusCode);
        var agB = await criarB.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);

        DateTimeOffset inicioB;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
            inicioB = (await db.Agendamentos.SingleAsync(a => a.Id == agB!.Id)).InicioUtc;
        }

        clock.SetUtcNow(inicioB - TimeSpan.FromHours(2) + TimeSpan.FromSeconds(1)); // 1h59m59s
        var proibido = await cliente.DeleteAsync($"/api/agendamentos/{agB!.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, proibido.StatusCode);

        var barbeiroCancela = await barbeiro.DeleteAsync($"/api/agendamentos/{agB.Id}");
        Assert.Equal(HttpStatusCode.NoContent, barbeiroCancela.StatusCode);

        clock.SetUtcNow(agora);
        var criarC = await cliente.PostAsJsonAsync("/api/agendamentos", new
        {
            servicoId,
            data = dia,
            horario = "15:00",
            telefoneContato = "(71) 90000-5003"
        });
        var agC = await criarC.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
        Assert.Equal(HttpStatusCode.Created, criarC.StatusCode);

        var concluir = await barbeiro.PatchAsJsonAsync($"/api/barbeiro/agendamentos/{agC!.Id}/status", new { status = "Concluido" });
        Assert.Equal(HttpStatusCode.NoContent, concluir.StatusCode);

        var conflito = await cliente.DeleteAsync($"/api/agendamentos/{agC.Id}");
        Assert.Equal(HttpStatusCode.Conflict, conflito.StatusCode);
        var conflitoBarbeiro = await barbeiro.DeleteAsync($"/api/agendamentos/{agC.Id}");
        Assert.Equal(HttpStatusCode.Conflict, conflitoBarbeiro.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
            var entity = await db.Agendamentos.AsNoTracking().SingleAsync(a => a.Id == agC.Id);
            Assert.Equal(StatusAgendamento.Concluido, entity.Status);
        }

        // Histórico do cliente preserva canceladas e concluídas
        var hist = await cliente.GetFromJsonAsync<List<AgendamentoDto>>("/api/agendamentos", JsonOpts);
        Assert.Contains(hist!, h => h.Id == agA!.Id && h.Status == "Cancelado");
        Assert.Contains(hist!, h => h.Id == agB.Id && h.Status == "Cancelado");
        Assert.Contains(hist!, h => h.Id == agC.Id && h.Status == "Concluído");
    }

    [Fact]
    public async Task Concorrencia_QuandoConcluirVence_DeleteRetorna409_EStatusConcluido()
    {
        var resultado = await DispararCorridaConcluirVsCancelar(preferirVencedor: "concluir");
        Assert.Equal(HttpStatusCode.NoContent, resultado.StatusConcluir);
        Assert.Equal(HttpStatusCode.Conflict, resultado.StatusCancelar);
        Assert.Equal(StatusAgendamento.Concluido, resultado.StatusNoBanco);
        Assert.Equal(1, resultado.QuantidadeNoBanco);
        Assert.Contains(resultado.HistoricoCliente, h => h.Id == resultado.AgendamentoId && h.Status == "Concluído");

        var del = await resultado.Cliente.DeleteAsync($"/api/agendamentos/{resultado.AgendamentoId}");
        Assert.Equal(HttpStatusCode.Conflict, del.StatusCode);
    }

    [Fact]
    public async Task Concorrencia_QuandoCancelarVence_ConcluirRetorna409_DeleteIdempotente204()
    {
        var resultado = await DispararCorridaConcluirVsCancelar(preferirVencedor: "cancelar");
        Assert.Equal(HttpStatusCode.NoContent, resultado.StatusCancelar);
        Assert.Equal(HttpStatusCode.Conflict, resultado.StatusConcluir);
        Assert.Equal(StatusAgendamento.Cancelado, resultado.StatusNoBanco);
        Assert.Equal(1, resultado.QuantidadeNoBanco);
        Assert.Contains(resultado.HistoricoCliente, h => h.Id == resultado.AgendamentoId && h.Status == "Cancelado");

        var del = await resultado.Cliente.DeleteAsync($"/api/agendamentos/{resultado.AgendamentoId}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        Assert.Equal(1, await db.Agendamentos.CountAsync(a => a.Id == resultado.AgendamentoId));
        Assert.Equal(StatusAgendamento.Cancelado,
            (await db.Agendamentos.AsNoTracking().SingleAsync(a => a.Id == resultado.AgendamentoId)).Status);
    }

    [Fact]
    public async Task Catalogo_SoBarbeiroEdita_EReservasMantemDadosDaContratacao()
    {
        using var anonimo = _factory.CreateClient();
        using var cliente = await ClienteAutenticado();
        using var barbeiro = await LoginBarbeiro();
        var servicoId = Guid.NewGuid();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        var servico = new Servico { Id = servicoId, Nome = "Corte de teste", Preco = 42m, DuracaoMinutos = 20 };
        db.Servicos.Add(servico);
        await db.SaveChangesAsync();

        try
        {
            var rota = $"/api/barbeiro/servicos/{servicoId}";
            var novosDados = new { nome = "Corte repaginado", preco = 49.90m, duracaoMinutos = 50 };
            using var leituraProtegida = await anonimo.GetAsync("/api/servicos");
            using var tentativaAnonima = await anonimo.PutAsJsonAsync(rota, novosDados);
            using var tentativaCliente = await cliente.PutAsJsonAsync(rota, novosDados);
            using var tentativaSemPreco = await barbeiro.PutAsJsonAsync(rota, new { nome = "Mudança inválida", duracaoMinutos = 50 });
            Assert.Equal(HttpStatusCode.Unauthorized, leituraProtegida.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, tentativaAnonima.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, tentativaCliente.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, tentativaSemPreco.StatusCode);

            async Task<AgendamentoResponse> Reservar()
            {
                var (dia, horario) = await ProximoSlotLivre(cliente, servicoId);
                using var resposta = await cliente.PostAsJsonAsync("/api/agendamentos", new
                {
                    servicoId, data = dia, horario, telefoneContato = "(71) 90000-0000"
                });
                Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
                return (await resposta.Content.ReadFromJsonAsync<AgendamentoResponse>(JsonOpts))!;
            }

            var anterior = await Reservar();
            Assert.Equal(("Corte de teste", 42m, 20), (anterior.ServicoNome, anterior.Preco, anterior.DuracaoMinutos));
            using var atualizacao = await barbeiro.PutAsJsonAsync(rota, novosDados);
            Assert.Equal(HttpStatusCode.NoContent, atualizacao.StatusCode);

            var catalogo = (await anonimo.GetFromJsonAsync<List<ServicoPublicoResponse>>("/api/servicos/catalogo", JsonOpts))!;
            var publico = Assert.Single(catalogo, s => s.Id == servicoId);
            var protegido = Assert.Single(await ListarServicos(cliente), s => s.Id == servicoId);
            var esperado = (novosDados.nome, novosDados.preco, novosDados.duracaoMinutos);
            Assert.Equal(esperado, (publico.Nome, publico.Preco, publico.DuracaoMinutos));
            Assert.Equal(esperado, (protegido.Nome, protegido.Preco, protegido.DuracaoMinutos));

            var posterior = await Reservar();
            Assert.Equal(esperado, (posterior.ServicoNome, posterior.Preco, posterior.DuracaoMinutos));
            var historico = (await cliente.GetFromJsonAsync<List<AgendamentoResponse>>("/api/agendamentos", JsonOpts))!;
            Assert.Equal(anterior, Assert.Single(historico, a => a.Id == anterior.Id));

            var linhas = await db.Agendamentos.Where(a => a.ServicoId == servicoId).AsNoTracking().ToListAsync();
            Assert.Equal(20d, (linhas.Single(a => a.Id == anterior.Id).FimUtc - linhas.Single(a => a.Id == anterior.Id).InicioUtc).TotalMinutes);
            Assert.Equal(50d, (linhas.Single(a => a.Id == posterior.Id).FimUtc - linhas.Single(a => a.Id == posterior.Id).InicioUtc).TotalMinutes);
        }
        finally
        {
            // FK em cascata: remove apenas o serviço criado para este teste e suas reservas.
            db.Servicos.Remove(servico);
            await db.SaveChangesAsync();
        }
    }

    private async Task<ResultadoCorrida> DispararCorridaConcluirVsCancelar(string preferirVencedor)
    {
        _factory.LockGate.Prefer(preferirVencedor);
        try
        {
            _factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));

            var cliente = await ClienteAutenticado();
            var barbeiro = _factory.CreateClient();
            barbeiro.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await LoginBarbeiroToken());

            var servicos = await ListarServicos(cliente);
            var servicoId = servicos.First(s => s.DuracaoMinutos == 30).Id;
            var (dia, horario) = await ProximoSlotLivre(cliente, servicoId);

            var criar = await cliente.PostAsJsonAsync("/api/agendamentos", new
            {
                servicoId,
                data = dia,
                horario,
                telefoneContato = "(71) 90000-6000"
            });
            Assert.Equal(HttpStatusCode.Created, criar.StatusCode);
            var ag = await criar.Content.ReadFromJsonAsync<AgendamentoDto>(JsonOpts);
            Assert.NotNull(ag);

            // Ambas as requisições partem juntas (conexões HTTP independentes), sem Thread.Sleep.
            var cancelarTask = cliente.DeleteAsync($"/api/agendamentos/{ag!.Id}");
            var concluirTask = barbeiro.PatchAsJsonAsync(
                $"/api/barbeiro/agendamentos/{ag.Id}/status",
                new { status = "Concluido" });
            await Task.WhenAll(cancelarTask, concluirTask);

            var statusCancelar = cancelarTask.Result.StatusCode;
            var statusConcluir = concluirTask.Result.StatusCode;

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
            var noBanco = await db.Agendamentos.AsNoTracking().Where(a => a.Id == ag.Id).ToListAsync();
            Assert.Single(noBanco);
            var historico = await cliente.GetFromJsonAsync<List<AgendamentoDto>>("/api/agendamentos", JsonOpts);

            return new ResultadoCorrida(
                ag.Id,
                statusConcluir,
                statusCancelar,
                noBanco[0].Status,
                noBanco.Count,
                historico!,
                cliente);
        }
        finally
        {
            _factory.LockGate.Clear();
        }
    }

    private sealed record ResultadoCorrida(
        Guid AgendamentoId,
        HttpStatusCode StatusConcluir,
        HttpStatusCode StatusCancelar,
        StatusAgendamento StatusNoBanco,
        int QuantidadeNoBanco,
        List<AgendamentoDto> HistoricoCliente,
        HttpClient Cliente);

    private async Task<HttpClient> ClienteAutenticado()
    {
        var client = _factory.CreateClient();
        var email = $"cli_{Guid.NewGuid():N}@demo.test";
        var resp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            nome = "Cliente Teste",
            email,
            telefone = "(71) 91111-0000",
            senha = "Demo@123456"
        });
        resp.EnsureSuccessStatusCode();
        var token = (await resp.Content.ReadFromJsonAsync<TokenDto>(JsonOpts))!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<HttpClient> LoginBarbeiro()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginBarbeiroToken());
        return client;
    }

    private async Task<string> LoginBarbeiroToken()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "maique@barber.com",
            senha = "Demo@123456"
        });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<TokenDto>(JsonOpts))!.Token;
    }

    private static async Task<List<ServicoDto>> ListarServicos(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ServicoDto>>("/api/servicos", JsonOpts))!;

    private static async Task<string> ProximoDiaUtilComSlots(HttpClient client, Guid servicoId)
    {
        var (dia, _) = await ProximoSlotLivre(client, servicoId, exigirGradeManha: true);
        return dia;
    }

    private static async Task<(string data, string horario)> ProximoSlotLivre(
        HttpClient client,
        Guid servicoId,
        bool exigirGradeManha = false)
    {
        var dia = new DateOnly(2026, 12, 16);
        for (var i = 0; i < 60; i++)
        {
            var d = dia.AddDays(i);
            if (d.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Monday) continue;
            var resp = await client.GetFromJsonAsync<DisponibilidadeDto>(
                $"/api/disponibilidade?data={d:yyyy-MM-dd}&servicoId={servicoId}", JsonOpts);
            if (resp?.Horarios is not { Count: > 0 }) continue;
            if (exigirGradeManha
                && !(resp.Horarios.Contains("09:00") && resp.Horarios.Contains("09:30")
                     && resp.Horarios.Contains("10:00") && resp.Horarios.Contains("10:30")
                     && resp.Horarios.Contains("11:00")))
                continue;
            return (d.ToString("yyyy-MM-dd"), resp.Horarios[0]);
        }
        throw new InvalidOperationException("Sem slot livre para o teste.");
    }

    private static async Task<Guid> ObterUsuarioIdDoToken(HttpClient client)
    {
        var perfil = await client.GetFromJsonAsync<PerfilDto>("/api/clientes/me", JsonOpts);
        return perfil!.Id;
    }

    private sealed record TokenDto(string Token, string Papel);
    private sealed record ServicoDto(Guid Id, string Nome, decimal Preco, int DuracaoMinutos);
    private sealed record AgendamentoDto(Guid Id, string Status, Guid ClienteId);
    private sealed record DisponibilidadeDto(string Data, List<string> Horarios);
    private sealed record PerfilDto(Guid Id, string Papel);
}

public sealed class DemoSeedOffTests
{
    [Fact]
    public async Task Migrations_ComDemoDesligado_NaoCriamContasFicticias()
    {
        await using var factory = new DemoOffApiFactory();
        _ = factory.CreateClient();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        Assert.True(await db.Database.CanConnectAsync());
        Assert.Equal(0, await db.Usuarios.CountAsync());
        Assert.Equal(0, await db.Servicos.CountAsync());
        Assert.Equal(0, await db.Expedientes.CountAsync());
        Assert.Equal(0, await db.Agendamentos.CountAsync());

        var enabled = factory.Services.GetRequiredService<IConfiguration>()
            .GetValue("Demo:Enabled", true);
        Assert.False(enabled);
    }
}

public sealed class DemoSeedOnTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public DemoSeedOnTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task DemoLigado_CriaCatalogoEContas_SemExporSenhaNoFluxoPublico()
    {
        var client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        Assert.True(await db.Usuarios.CountAsync() >= 2);
        Assert.True(await db.Servicos.AnyAsync());

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "maique@barber.com",
            senha = "Demo@123456"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Demo@123456", body, StringComparison.Ordinal);
        Assert.DoesNotContain("SenhaHash", body, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>Relógio de teste que permite avançar e recuar (só em testes).</summary>
public sealed class ControllableTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _utcNow = start;
    public override DateTimeOffset GetUtcNow() => _utcNow;
    public void SetUtcNow(DateTimeOffset value) => _utcNow = value;
}

/// <summary>
/// Ordena quem adquire o FOR UPDATE primeiro sem Thread.Sleep:
/// o perdedor espera o vencedor sinalizar AfterAcquire (ambos os HTTP já estão em voo).
/// </summary>
public sealed class PreferWinnerLockGate : IAgendamentoLockGate
{
    private string? _prefer;
    private TaskCompletionSource _winnerAcquired =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Prefer(string winner)
    {
        _prefer = winner;
        _winnerAcquired = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void Clear() => _prefer = null;

    public async Task BeforeAcquireAsync(string operacao, Guid agendamentoId, CancellationToken cancellationToken = default)
    {
        if (_prefer is null || operacao == _prefer)
            return;
        await _winnerAcquired.Task.WaitAsync(cancellationToken);
    }

    public Task AfterAcquireAsync(string operacao, Guid agendamentoId, CancellationToken cancellationToken = default)
    {
        if (_prefer is not null && operacao == _prefer)
            _winnerAcquired.TrySetResult();
        return Task.CompletedTask;
    }
}

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"maique_test_{Guid.NewGuid():N}";
    protected virtual bool DemoEnabled => true;
    public ControllableTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
    public PreferWinnerLockGate LockGate { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(DemoEnabled ? "Development" : "Production");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Demo:Enabled"] = DemoEnabled ? "true" : "false",
                ["Demo:BarbeiroEmail"] = "maique@barber.com",
                ["Demo:BarbeiroSenha"] = "Demo@123456",
                ["Demo:ClienteEmail"] = "cliente.demo@maique.barber",
                ["Demo:ClienteSenha"] = "Demo@123456",
                ["Jwt:Secret"] = "maique-barber-test-only-secret-32bytes-min!!",
                ["Jwt:Issuer"] = "MaiqueBarber.Api",
                ["Jwt:Audience"] = "MaiqueBarber.Frontend",
                ["ConnectionStrings:Barber"] = $"Host=127.0.0.1;Port=5432;Database={_dbName};Username=maique;Password=maique_dev_only"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<BarberDbContext>>();
            services.AddDbContext<BarberDbContext>(options =>
                options.UseNpgsql($"Host=127.0.0.1;Port=5432;Database={_dbName};Username=maique;Password=maique_dev_only"));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            services.RemoveAll<IAgendamentoLockGate>();
            services.AddSingleton<IAgendamentoLockGate>(LockGate);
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
        catch
        {
            // banco descartável
        }
        base.Dispose(disposing);
    }
}

public sealed class DemoOffApiFactory : ApiFactory
{
    protected override bool DemoEnabled => false;
}
