using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data.Repositories;

public sealed class ServicoRepository(BarberDbContext db)
{
    public Task<List<Servico>> ListarAtivos() =>
        db.Servicos.AsNoTracking().Where(s => s.Ativo).OrderBy(s => s.Preco).ToListAsync();

    public Task<Servico?> BuscarAtivo(Guid id) =>
        db.Servicos.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.Ativo);
}
