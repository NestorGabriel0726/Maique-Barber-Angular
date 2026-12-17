using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data;

public static class DemoSeed
{
    public static async Task ApplyAsync(BarberDbContext db, IConfiguration configuration, ILogger logger)
    {
        await db.Database.MigrateAsync();

        var demoEnabled = configuration.GetValue("Demo:Enabled", false);
        if (!demoEnabled)
        {
            logger.LogInformation("Migrations aplicadas. Seed de demonstração desligado.");
            return;
        }

        var hasher = new PasswordHasher<Usuario>();
        var barberEmail = configuration["Demo:BarbeiroEmail"] ?? "maique@barber.com";
        var barberSenha = configuration["Demo:BarbeiroSenha"]
            ?? throw new InvalidOperationException("Demo:BarbeiroSenha é obrigatória quando Demo:Enabled=true.");
        var clienteEmail = configuration["Demo:ClienteEmail"] ?? "cliente.demo@maique.barber";
        var clienteSenha = configuration["Demo:ClienteSenha"]
            ?? throw new InvalidOperationException("Demo:ClienteSenha é obrigatória quando Demo:Enabled=true.");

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

        await EnsureCatalogoAsync(db);
        await db.SaveChangesAsync();
        logger.LogInformation("Seed de demonstração aplicado.");
    }

    /// <summary>Catálogo mínimo para testes isolados (sem contas).</summary>
    public static async Task EnsureCatalogoAsync(BarberDbContext db)
    {
        if (!await db.Servicos.AnyAsync())
        {
            db.Servicos.AddRange(
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1"), Nome = "Corte Classic", Preco = 25m, DuracaoMinutos = 30, Descricao = "Corte social ou degradê com acabamento preciso na máquina e tesoura." },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2"), Nome = "Corte Navalhado", Preco = 30m, DuracaoMinutos = 40, Descricao = "Degradê clean e sofisticado, raspado na navalha com técnica de excelência." },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3"), Nome = "Corte na Tesoura", Preco = 30m, DuracaoMinutos = 45, Descricao = "Estilo personalizado totalmente feito na tesoura para um caimento natural." },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa4"), Nome = "Combo Maique Barber", Preco = 35m, DuracaoMinutos = 60, Descricao = "O trato completo: Cabelo + Barba alinhada com acabamento em navalha." },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa5"), Nome = "Luzes / Reflexo", Preco = 50m, DuracaoMinutos = 90, Descricao = "Iluminação dos fios para destacar o corte e trazer um visual moderno." },
                new Servico { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa6"), Nome = "Platinado", Preco = 70m, DuracaoMinutos = 120, Descricao = "Mudança radical com descoloração segura para um platinado impecável." }
            );
        }

        if (!await db.Expedientes.AnyAsync())
        {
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
    }
}
