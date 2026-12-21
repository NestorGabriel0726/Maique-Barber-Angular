using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Tests;

public sealed class EquipeIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/barbeiro/equipe";
    private const string Data = "2027-01-21";
    private const string SenhaEquipe = "Senha-teste-barbearia-21";
    private static readonly Guid Servico = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");

    [Fact]
    public async Task Convite_AtivacaoUnica_ReservaParalela_IsolaAcesso_DesativacaoPreservaReserva()
    {
        using var titular = await Login("maique@barber.com", "Demo@123456");
        using var cliente = await Login("cliente.demo@maique.barber", "Demo@123456");
        using var anonimo = factory.CreateClient();
        var pedido = new { nome = "Barbeira Ana", email = "ana.equipe@exemplo.test" };
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync(Rota, pedido)).StatusCode);

        using var conviteCriado = await titular.PostAsJsonAsync(Rota, pedido);
        conviteCriado.EnsureSuccessStatusCode();
        var convite = (await conviteCriado.Content.ReadFromJsonAsync<ConviteEquipeResponse>())!;
        Assert.Equal(HttpStatusCode.Conflict, (await titular.PatchAsJsonAsync($"{Rota}/{convite.Id}", new { ativo = true })).StatusCode);
        Assert.Single((await anonimo.GetFromJsonAsync<ProfissionalResponse[]>("/api/profissionais"))!);

        var ativar = new { convite.Codigo, senha = SenhaEquipe };
        Assert.Equal(HttpStatusCode.NoContent, (await anonimo.PostAsJsonAsync("/api/auth/convites/aceitar", ativar)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.PostAsJsonAsync("/api/auth/convites/aceitar", ativar)).StatusCode);
        using var ana = await Login(pedido.email, SenhaEquipe);
        Assert.False((await ana.GetFromJsonAsync<EquipeResponse>(Rota))!.PodeAdministrar);
        Assert.Equal(HttpStatusCode.Forbidden, (await ana.PostAsJsonAsync(Rota, new { nome = "Outro", email = "outro@exemplo.test" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ana.PutAsJsonAsync($"/api/barbeiro/servicos/{Servico}", new { nome = "Corte", preco = 50, duracaoMinutos = 30 })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await ana.PutAsJsonAsync("/api/barbeiro/horarios/expediente/4",
            new { periodos = new[] { new { inicio = "09:00", fim = "11:00" } } })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await titular.PatchAsJsonAsync($"{Rota}/{convite.Id}", new { ativo = true })).StatusCode);
        var lista = (await anonimo.GetFromJsonAsync<ProfissionalResponse[]>("/api/profissionais"))!;
        Assert.Equal(2, lista.Length);
        Assert.Contains(lista, u => u.Id == convite.Id && u.Nome == pedido.nome);
        var slots = (await cliente.GetFromJsonAsync<DisponibilidadeResponse>(
            $"/api/disponibilidade?data={Data}&servicoId={Servico}&barbeiroId={convite.Id}"))!;
        Assert.Equal(new[] { "09:00", "09:30", "10:00", "10:30" }, slots.Horarios);

        var original = await Reservar(cliente, null);
        var nova = await Reservar(cliente, convite.Id);
        Assert.NotEqual(original.Id, nova.Id);
        Assert.Equal(pedido.nome, nova.BarbeiroNome);
        var agenda = $"/api/barbeiro/agenda?data={Data}";
        Assert.Equal(original.Id, Assert.Single((await titular.GetFromJsonAsync<AgendamentoResponse[]>(agenda))!).Id);
        Assert.Equal(nova.Id, Assert.Single((await ana.GetFromJsonAsync<AgendamentoResponse[]>(agenda))!).Id);
        Assert.Equal(HttpStatusCode.NotFound, (await ana.DeleteAsync($"/api/agendamentos/{original.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await titular.PatchAsJsonAsync($"{Rota}/{convite.Id}", new { ativo = false })).StatusCode);
        Assert.Single((await anonimo.GetFromJsonAsync<ProfissionalResponse[]>("/api/profissionais"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync(
            $"/api/disponibilidade?data={Data}&servicoId={Servico}&barbeiroId={convite.Id}")).StatusCode);
        var concluir = $"/api/barbeiro/agendamentos/{nova.Id}/status";
        Assert.Equal(HttpStatusCode.NotFound, (await titular.PatchAsJsonAsync(concluir, new { status = "Concluido" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ana.PatchAsJsonAsync(concluir, new { status = "Concluido" })).StatusCode);
        var historico = (await cliente.GetFromJsonAsync<AgendamentoResponse[]>("/api/agendamentos"))!;
        Assert.Equal("Concluído", Assert.Single(historico, r => r.Id == nova.Id).Status);
        Assert.Equal("Pendente", Assert.Single(historico, r => r.Id == original.Id).Status);
    }

    [Fact]
    public async Task ConviteRenovado_InvalidaAnterior_EApenasDoisAdicionaisPodemAtender()
    {
        await using var isolado = new ApiFactory();
        using var titular = await Login("maique@barber.com", "Demo@123456", isolado);
        using var anonimo = isolado.CreateClient();
        for (var i = 0; i < 3; i++)
        {
            using var criado = await titular.PostAsJsonAsync(Rota, new { nome = $"Equipe {i}", email = $"equipe{i}@exemplo.test" });
            criado.EnsureSuccessStatusCode();
            var anterior = (await criado.Content.ReadFromJsonAsync<ConviteEquipeResponse>())!;
            using var renovado = await titular.PostAsync($"{Rota}/{anterior.Id}/convite", null);
            renovado.EnsureSuccessStatusCode();
            var novo = (await renovado.Content.ReadFromJsonAsync<ConviteEquipeResponse>())!;
            Assert.Equal(HttpStatusCode.BadRequest,
                (await anonimo.PostAsJsonAsync("/api/auth/convites/aceitar", new { anterior.Codigo, senha = SenhaEquipe })).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent,
                (await anonimo.PostAsJsonAsync("/api/auth/convites/aceitar", new { novo.Codigo, senha = SenhaEquipe })).StatusCode);
            Assert.Equal(i < 2 ? HttpStatusCode.NoContent : HttpStatusCode.Conflict,
                (await titular.PatchAsJsonAsync($"{Rota}/{novo.Id}", new { ativo = true })).StatusCode);
        }
        Assert.Equal(3, (await anonimo.GetFromJsonAsync<ProfissionalResponse[]>("/api/profissionais"))!.Length);
    }

    private async Task<HttpClient> Login(string email, string senha, ApiFactory? ambiente = null)
    {
        var c = (ambiente ?? factory).CreateClient();
        using var r = await c.PostAsJsonAsync("/api/auth/login", new { email, senha });
        r.EnsureSuccessStatusCode();
        var token = (await r.Content.ReadFromJsonAsync<TokenResponse>())!.Token;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<AgendamentoResponse> Reservar(HttpClient c, Guid? barbeiroId)
    {
        using var r = await c.PostAsJsonAsync("/api/agendamentos",
            new { data = Data, horario = "09:00", servicoId = Servico, telefoneContato = "71987654321", barbeiroId });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<AgendamentoResponse>())!;
    }
}
