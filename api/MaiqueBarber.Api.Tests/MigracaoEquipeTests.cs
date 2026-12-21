using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MaiqueBarber.Api.Tests;

public sealed class MigracaoEquipeTests
{
    [Fact]
    public async Task MigracaoMantemReservaExpedienteEFolgaNaAgendaOriginal()
    {
        var nome = $"maique_test_equipe_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<BarberDbContext>()
            .UseNpgsql($"Host=127.0.0.1;Port=5432;Database={nome};Username=maique;Password=maique_dev_only")
            .Options;
        await using var db = new BarberDbContext(options);
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("20261217171828_PreservarDadosDaReserva");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO usuarios ("Id", "Nome", "Email", "Telefone", "SenhaHash", "Papel", "CriadoEm")
                VALUES ('11111111-1111-1111-1111-111111111111', 'Titular', 'titular@exemplo.test', '', 'ficticio', 'Barbeiro', now()),
                       ('22222222-2222-2222-2222-222222222222', 'Cliente', 'cliente@exemplo.test', '', 'ficticio', 'Cliente', now());
                INSERT INTO servicos ("Id", "Nome", "Preco", "DuracaoMinutos", "Ativo")
                VALUES ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'Corte', 50, 45, true);
                INSERT INTO agendamentos ("Id", "ClienteId", "ServicoId", "InicioUtc", "FimUtc", "Status",
                    "TelefoneContato", "CriadoEm", "AtualizadoEm", "ServicoNomeReservado", "PrecoReservado", "DuracaoMinutosReservada")
                VALUES ('33333333-3333-3333-3333-333333333333', '22222222-2222-2222-2222-222222222222',
                    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '2027-01-21 12:00Z', '2027-01-21 12:30Z',
                    'Pendente', '71987654321', now(), now(), 'Corte anterior', 35, 30);
                INSERT INTO expedientes ("Id", "DiaSemana", "InicioLocal", "FimLocal", "Ativo")
                VALUES ('44444444-4444-4444-4444-444444444444', 4, '08:00', '19:00', true);
                INSERT INTO bloqueios ("Id", "InicioUtc", "FimUtc", "Motivo")
                VALUES ('55555555-5555-5555-5555-555555555555', '2027-01-22 03:00Z', '2027-01-23 03:00Z', 'Folga anterior');
                """);
            await db.Database.MigrateAsync();

            var reserva = await db.Agendamentos.AsNoTracking().SingleAsync();
            Assert.Null(reserva.BarbeiroId);
            Assert.Equal(Guid.Parse("33333333-3333-3333-3333-333333333333"), reserva.Id);
            Assert.Equal("Corte anterior", reserva.ServicoNomeReservado);
            Assert.Equal(35m, reserva.PrecoReservado);
            Assert.Equal(30, reserva.DuracaoMinutosReservada);
            Assert.Equal(StatusAgendamento.Pendente, reserva.Status);
            Assert.Null((await db.Expedientes.AsNoTracking().SingleAsync()).BarbeiroId);
            Assert.Null((await db.Bloqueios.AsNoTracking().SingleAsync()).BarbeiroId);
            var titular = await new UsuarioRepository(db).BuscarTitular();
            Assert.Equal("titular@exemplo.test", titular?.Email);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
