using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data.Repositories;

public sealed class UsuarioRepository(BarberDbContext db)
{
    public Task<bool> EmailExiste(string email) => db.Usuarios.AnyAsync(u => u.Email == email);

    public Task<Usuario?> CarregarPorEmail(string email) =>
        db.Usuarios.SingleOrDefaultAsync(u => u.Email == email);

    public Task<Usuario?> Buscar(Guid id) =>
        db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id);

    public Task<Usuario?> CarregarParaEditar(Guid id) =>
        db.Usuarios.SingleOrDefaultAsync(u => u.Id == id);

    public async Task Inserir(Usuario usuario)
    {
        db.Usuarios.Add(usuario);
        await Salvar();
    }

    public Task Salvar() => db.SaveChangesAsync();
}
