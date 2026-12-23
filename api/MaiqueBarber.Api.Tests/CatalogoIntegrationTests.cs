using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MaiqueBarber.Api.Tests;

public sealed class CatalogoIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task TitularCriaEExclui_CatalogosPersistem_HistoricoPreservado()
    {
        using var titular = await Login("maique@barber.com", "Demo@123456");
        using var cliente = await Login("cliente.demo@maique.barber", "Demo@123456");
        using var anonimo = factory.CreateClient();
        const string rota = "/api/barbeiro/servicos";
        var dados = new { nome = "  Novo serviço  ", preco = 38.50m, duracaoMinutos = 30, descricao = "  Finalização  " };

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.PostAsJsonAsync(rota, dados)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync(rota, dados)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await titular.PostAsJsonAsync(rota, new { nome = "   ", preco = 12.55m, duracaoMinutos = 30 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await titular.PostAsJsonAsync(rota, new { nome = "Inválido", preco = 12.555m, duracaoMinutos = 30 })).StatusCode);

        var conviteResp = await titular.PostAsJsonAsync("/api/barbeiro/equipe", new { nome = "Outro barbeiro", email = "outro.catalogo@example.test" });
        conviteResp.EnsureSuccessStatusCode();
        var convite = (await conviteResp.Content.ReadFromJsonAsync<ConviteEquipeResponse>())!;
        const string senha = "Senha-ficticia-catalogo-22";
        Assert.Equal(HttpStatusCode.NoContent, (await anonimo.PostAsJsonAsync("/api/auth/convites/aceitar", new { convite.Codigo, senha })).StatusCode);
        using var colaborador = await Login("outro.catalogo@example.test", senha);
        Assert.Equal(HttpStatusCode.Forbidden, (await colaborador.PostAsJsonAsync(rota, dados)).StatusCode);

        using var criada = await titular.PostAsJsonAsync(rota, dados);
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var novo = (await criada.Content.ReadFromJsonAsync<ServicoPublicoResponse>())!;
        Assert.Equal(("Novo serviço", 38.50m, 30, "Finalização"),
            (novo.Nome, novo.Preco, novo.DuracaoMinutos, novo.Descricao));
        Assert.Contains(novo, (await anonimo.GetFromJsonAsync<ServicoPublicoResponse[]>("/api/servicos/catalogo"))!);
        Assert.Contains((await cliente.GetFromJsonAsync<ServicoResponse[]>("/api/servicos"))!, s => s.Id == novo.Id);

        const string data = "2027-01-21";
        var disponibilidade = (await cliente.GetFromJsonAsync<DisponibilidadeResponse>($"/api/disponibilidade?data={data}&servicoId={novo.Id}"))!;
        var reservaDados = new { data, horario = disponibilidade.Horarios.First(), servicoId = novo.Id, telefoneContato = "71987654321" };
        using var reservada = await cliente.PostAsJsonAsync("/api/agendamentos", reservaDados);
        Assert.Equal(HttpStatusCode.Created, reservada.StatusCode);
        var reserva = (await reservada.Content.ReadFromJsonAsync<AgendamentoResponse>())!;

        var excluir = $"{rota}/{novo.Id}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.DeleteAsync(excluir)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.DeleteAsync(excluir)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await colaborador.DeleteAsync(excluir)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await titular.DeleteAsync(excluir)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await titular.DeleteAsync(excluir)).StatusCode);
        Assert.DoesNotContain((await anonimo.GetFromJsonAsync<ServicoPublicoResponse[]>("/api/servicos/catalogo"))!, s => s.Id == novo.Id);
        Assert.DoesNotContain((await cliente.GetFromJsonAsync<ServicoResponse[]>("/api/servicos"))!, s => s.Id == novo.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/disponibilidade?data={data}&servicoId={novo.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.PostAsJsonAsync("/api/agendamentos", reservaDados)).StatusCode);
        Assert.Equal(reserva, Assert.Single((await cliente.GetFromJsonAsync<AgendamentoResponse[]>("/api/agendamentos"))!, a => a.Id == reserva.Id));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
        Assert.False((await db.Servicos.AsNoTracking().SingleAsync(s => s.Id == novo.Id)).Ativo);
        Assert.Equal(novo.Id, (await db.Agendamentos.AsNoTracking().SingleAsync(a => a.Id == reserva.Id)).ServicoId);
    }

    private async Task<HttpClient> Login(string email, string senha)
    {
        var c = factory.CreateClient();
        using var resposta = await c.PostAsJsonAsync("/api/auth/login", new { email, senha });
        resposta.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await resposta.Content.ReadFromJsonAsync<TokenResponse>())!.Token);
        return c;
    }
}
