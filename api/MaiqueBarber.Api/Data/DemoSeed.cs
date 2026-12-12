using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data;

public static class DemoSeed
{
    public static async Task ApplyAsync(BarberDbContext db, IConfiguration configuration, ILogger logger)
    {
        await db.Database.MigrateAsync();

        var hasher = new PasswordHasher<Usuario>();
        var barberEmail = configuration["Demo:BarbeiroEmail"] ?? "maique@barber.com";
        var barberSenha = configuration["Demo:BarbeiroSenha"] ?? "Demo@123456";
        var clienteEmail = configuration["Demo:ClienteEmail"] ?? "cliente.demo@maique.barber";
        var clienteSenha = configuration["Demo:ClienteSenha"] ?? "Demo@123456";

        if (!await db.Usuarios.AnyAsync(u => u.Email == barberEmail))
        {
            var barbeiro = new Usuario
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Nome = "Maique Barber",
                Email = barberEmail,
                Telefone = "(71) 99999-0000",
                Papel = PapelUsuario.Barbeiro,
                CriadoEm = DateTimeOffset.UtcNow
            };
            barbeiro.SenhaHash = hasher.HashPassword(barbeiro, barberSenha);
            db.Usuarios.Add(barbeiro);
        }

        if (!await db.Usuarios.AnyAsync(u => u.Email == clienteEmail))
        {
            var cliente = new Usuario
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Nome = "Cliente Demo",
                Email = clienteEmail,
                Telefone = "(71) 98888-0000",
                Papel = PapelUsuario.Cliente,
                CriadoEm = DateTimeOffset.UtcNow
            };
            cliente.SenhaHash = hasher.HashPassword(cliente, clienteSenha);
            db.Usuarios.Add(cliente);
        }

        if (!await db.Servicos.AnyAsync())
        {
            db.Servicos.AddRange(
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1"), Nome = "Corte Classic", Preco = 25m, DuracaoMinutos = 30 },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2"), Nome = "Corte Navalhado", Preco = 30m, DuracaoMinutos = 40 },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3"), Nome = "Corte na Tesoura", Preco = 30m, DuracaoMinutos = 45 },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa4"), Nome = "Combo Maique Barber", Preco = 35m, DuracaoMinutos = 60 },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa5"), Nome = "Luzes / Reflexo", Preco = 50m, DuracaoMinutos = 90 },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa6"), Nome = "Platinado", Preco = 70m, DuracaoMinutos = 120 }
            );
        }

        if (!await db.Expedientes.AnyAsync())
        {
            // Ter–Sáb (2..6): 09–12 e 13–19 (almoço 12–13)
            foreach (var dia in new[] { 2, 3, 4, 5, 6 })
            {
                db.Expedientes.Add(new Expediente
                {
                    Id = Guid.NewGuid(),
                    DiaSemana = dia,
                    InicioLocal = new TimeOnly(9, 0),
                    FimLocal = new TimeOnly(12, 0),
                    Ativo = true
                });
                db.Expedientes.Add(new Expediente
                {
                    Id = Guid.NewGuid(),
                    DiaSemana = dia,
                    InicioLocal = new TimeOnly(13, 0),
                    FimLocal = new TimeOnly(19, 0),
                    Ativo = true
                });
            }
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seed demo aplicado. Barbeiro={BarberEmail} Cliente={ClienteEmail}", barberEmail, clienteEmail);
    }
}
