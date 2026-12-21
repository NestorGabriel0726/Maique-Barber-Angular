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

    public async Task<Usuario?> BuscarTitular()
    {
        // Em um banco inesperado com mais de um titular, não escolhe um administrador arbitrariamente.
        var candidatos = await db.Usuarios.AsNoTracking()
            .Where(u => u.Papel == PapelUsuario.Barbeiro && !u.MembroEquipe).Take(2).ToListAsync();
        return candidatos.Count == 1 ? candidatos[0] : null;
    }

    public Task<List<Usuario>> ListarEquipe() => db.Usuarios.AsNoTracking()
        .Where(u => u.Papel == PapelUsuario.Barbeiro && u.MembroEquipe).OrderBy(u => u.Nome).ToListAsync();

    public Task<int> ContarEquipeDisponivel() => db.Usuarios.CountAsync(u =>
        u.Papel == PapelUsuario.Barbeiro && u.MembroEquipe && u.AceitaReservas);

    public Task<Usuario?> CarregarPorConvite(string hash) =>
        db.Usuarios.SingleOrDefaultAsync(u => u.Papel == PapelUsuario.Barbeiro && u.MembroEquipe && u.ConviteHash == hash);

    public Task<Usuario?> CarregarPorRecuperacao(string hash) =>
        db.Usuarios.SingleOrDefaultAsync(u => u.RecuperacaoHash == hash);

    public Task<Usuario?> CarregarPorConfirmacaoEmail(string hash) =>
        db.Usuarios.SingleOrDefaultAsync(u => u.ConfirmacaoEmailHash == hash);

    public Task<bool> SessaoValida(Guid id, Guid versao) =>
        db.Usuarios.AnyAsync(u => u.Id == id && u.VersaoSessao == versao && u.SenhaHash != "");

    public Task Salvar() => db.SaveChangesAsync();
}
