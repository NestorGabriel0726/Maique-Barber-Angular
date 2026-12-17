using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Tests;

public sealed class HorariosIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Horarios = "/api/barbeiro/horarios";
    private static readonly Guid CorteClassic = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");

    [Fact]
    public async Task Horarios_SomenteBarbeiroEdita_EConflitoPreservaAReserva()
    {
        using var anonimo = factory.CreateClient();
        using var cliente = await Login("cliente.demo@maique.barber");
        using var barbeiro = await Login("maique@barber.com");
        const string data = "2027-01-07"; // quinta no horário da Bahia
        var ajustes = new { periodos = new[] { new { inicio = "13:00", fim = "18:00" } } };
        var rota = Horarios + "/expediente/4";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(Horarios)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync(Horarios)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PutAsJsonAsync(rota, ajustes)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync(Horarios + "/folgas", new { data })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await barbeiro.PutAsJsonAsync(rota, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await barbeiro.PutAsJsonAsync(rota, new
        {
            periodos = new[] { new { inicio = "11:00", fim = "15:00" }, new { inicio = "14:00", fim = "18:00" } }
        })).StatusCode);

        using var criada = await Reservar(cliente, data, "09:00");
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var reserva = (await criada.Content.ReadFromJsonAsync<AgendamentoResponse>())!;

        using var expediente = await barbeiro.PutAsJsonAsync(rota, ajustes);
        Assert.Equal(HttpStatusCode.Conflict, expediente.StatusCode);
        Assert.Contains("07/01/2027", await expediente.Content.ReadAsStringAsync());
        using var folga = await barbeiro.PostAsJsonAsync(Horarios + "/folgas", new { data });
        Assert.Equal(HttpStatusCode.Conflict, folga.StatusCode);

        var historico = (await cliente.GetFromJsonAsync<List<AgendamentoResponse>>("/api/agendamentos"))!;
        Assert.Equal(reserva, Assert.Single(historico, a => a.Id == reserva.Id));
        var publico = (await anonimo.GetFromJsonAsync<List<DiaExpediente>>("/api/expediente"))!;
        Assert.Contains(Assert.Single(publico, d => d.DiaSemana == 4).Periodos, p => p.Inicio == "09:00");
        Assert.DoesNotContain((await barbeiro.GetFromJsonAsync<HorariosResponse>(Horarios))!.Folgas, f => f.Data == data);
    }

    [Fact]
    public async Task Expediente_IntervaloEFolgaAfetamNovosHorariosERemocaoReabreDia()
    {
        using var barbeiro = await Login("maique@barber.com");
        using var cliente = await Login("cliente.demo@maique.barber");
        using var anonimo = factory.CreateClient();
        const string data = "2027-01-10"; // domingo
        var rota = Horarios + "/expediente/0";
        Assert.Equal(HttpStatusCode.NoContent, (await barbeiro.PutAsJsonAsync(rota, new
        {
            periodos = new[] { new { inicio = "10:00", fim = "11:00" }, new { inicio = "22:00", fim = "23:59" } }
        })).StatusCode);

        var antes = await Disponibilidade(cliente, data);
        Assert.Equal(new[] { "10:00", "10:30", "22:00", "22:30", "23:00" }, antes);
        var publico = (await anonimo.GetFromJsonAsync<List<DiaExpediente>>("/api/expediente"))!;
        Assert.Equal(2, Assert.Single(publico, d => d.DiaSemana == 0).Periodos.Count);
        Assert.Equal(HttpStatusCode.BadRequest, (await Reservar(cliente, data, "12:00")).StatusCode);

        using var criada = await barbeiro.PostAsJsonAsync(Horarios + "/folgas", new { data, motivo = "Motivo interno" });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var folga = (await criada.Content.ReadFromJsonAsync<FolgaResponse>())!;
        Assert.Equal("Motivo interno", folga.Motivo);
        Assert.Equal(HttpStatusCode.Conflict, (await barbeiro.PostAsJsonAsync(Horarios + "/folgas", new { data })).StatusCode);
        Assert.DoesNotContain("Motivo interno", await anonimo.GetStringAsync("/api/expediente"));
        Assert.Empty(await Disponibilidade(cliente, data));
        Assert.Equal(HttpStatusCode.Conflict, (await Reservar(cliente, data, "10:00")).StatusCode);

        var excluir = Horarios + "/folgas/" + folga.Id;
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.DeleteAsync(excluir)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await barbeiro.DeleteAsync(excluir)).StatusCode);
        Assert.Equal(antes, await Disponibilidade(cliente, data));
        Assert.Equal(HttpStatusCode.NoContent, (await barbeiro.PutAsJsonAsync(rota, new { periodos = Array.Empty<object>() })).StatusCode);
        Assert.Empty(await Disponibilidade(cliente, data));
    }

    [Fact]
    public async Task FolgaEReservaConcorrentes_NuncaSaoAceitasJuntas()
    {
        using var barbeiro = await Login("maique@barber.com");
        using var cliente = await Login("cliente.demo@maique.barber");
        const string data = "2027-01-08"; // sexta
        var resultados = await Task.WhenAll(Reservar(cliente, data, "09:00"),
            barbeiro.PostAsJsonAsync(Horarios + "/folgas", new { data }));
        Assert.Single(resultados, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(resultados, r => r.StatusCode == HttpStatusCode.Conflict);

        var agenda = (await barbeiro.GetFromJsonAsync<List<AgendamentoResponse>>("/api/barbeiro/agenda?data=" + data))!;
        var folgas = (await barbeiro.GetFromJsonAsync<HorariosResponse>(Horarios))!.Folgas;
        if (resultados[0].StatusCode == HttpStatusCode.Created)
        {
            Assert.Single(agenda);
            Assert.DoesNotContain(folgas, f => f.Data == data);
        }
        else
        {
            Assert.Empty(agenda);
            Assert.Single(folgas, f => f.Data == data);
        }
    }

    private async Task<HttpClient> Login(string email)
    {
        var client = factory.CreateClient();
        using var resposta = await client.PostAsJsonAsync("/api/auth/login", new { email, senha = "Demo@123456" });
        resposta.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await resposta.Content.ReadFromJsonAsync<TokenResponse>())!.Token);
        return client;
    }

    private static Task<HttpResponseMessage> Reservar(HttpClient cliente, string data, string horario) =>
        cliente.PostAsJsonAsync("/api/agendamentos",
            new { servicoId = CorteClassic, data, horario, telefoneContato = "(71) 90000-0000" });

    private static async Task<IReadOnlyList<string>> Disponibilidade(HttpClient cliente, string data) =>
        (await cliente.GetFromJsonAsync<DisponibilidadeResponse>($"/api/disponibilidade?data={data}&servicoId={CorteClassic}"))!.Horarios;
}
