using System.Data;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data;

internal static class LancamentoSeed
{
    public static async Task ApplyAsync(BarberDbContext db, IConfiguration configuration, ILogger logger)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var email = configuration["Lancamento:BarbeiroEmail"]?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || email.Length > 180 ||
            !MailAddress.TryCreate(email, out var endereco) || endereco.Address != email)
            throw new InvalidOperationException("Configure Lancamento:BarbeiroEmail.");

        var titular = await db.Usuarios.SingleOrDefaultAsync(u => u.Email == email);
        if (titular is not null && titular.Papel != PapelUsuario.Barbeiro)
            throw new InvalidOperationException("O e-mail informado já pertence a uma conta sem perfil de barbeiro.");
        if (titular is null)
        {
            var senha = configuration["Lancamento:BarbeiroSenha"];
            if (string.IsNullOrWhiteSpace(senha) || senha.Length < 16 || senha.Length > 128)
                throw new InvalidOperationException("Configure uma senha nova de 16 a 128 caracteres para o barbeiro.");
            titular = new Usuario
            {
                Id = Guid.NewGuid(), Nome = "Maique", Email = email, Telefone = "",
                Papel = PapelUsuario.Barbeiro, CriadoEm = DateTimeOffset.UtcNow
            };
            titular.SenhaHash = new PasswordHasher<Usuario>().HashPassword(titular, senha);
            db.Usuarios.Add(titular);
        }

        if (!await db.Servicos.AnyAsync())
            db.Servicos.AddRange(
                NovoServico("Barba", 20m),
                NovoServico("Corte completo", 45m),
                NovoServico("Corte completo + pigmentação (barba)", 45m),
                NovoServico("Corte Navalhado", 35m),
                NovoServico("Corte Normal", 30m),
                NovoServico("Corte tesoura", 35m));

        if (!await db.Expedientes.AnyAsync())
            for (var dia = 2; dia <= 6; dia++)
                db.Expedientes.Add(new Expediente
                {
                    Id = Guid.NewGuid(), DiaSemana = dia, Ativo = true,
                    InicioLocal = new TimeOnly(8, 0), FimLocal = new TimeOnly(19, 0)
                });

        await db.SaveChangesAsync();
        await transacao.CommitAsync();
        logger.LogInformation("Configuração inicial da operação concluída.");
    }

    private static Servico NovoServico(string nome, decimal preco) => new()
    {
        Id = Guid.NewGuid(), Nome = nome, Preco = preco, DuracaoMinutos = 30
    };
}
