using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data.Repositories;

public sealed class ServicoRepository(BarberDbContext db)
{
    public Task<List<Servico>> ListarAtivos() =>
        db.Servicos.AsNoTracking().Where(s => s.Ativo).OrderBy(s => s.Preco).ThenBy(s => s.Id).ToListAsync();

    public Task<Servico?> BuscarAtivo(Guid id) =>
        db.Servicos.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.Ativo);
    public async Task<bool> AtualizarAtivo(Guid id, string nome, decimal preco, int duracaoMinutos) =>
        await db.Servicos.Where(s => s.Id == id && s.Ativo)
            .ExecuteUpdateAsync(prop => prop
                .SetProperty(s => s.Nome, nome)
                .SetProperty(s => s.Preco, preco)
                .SetProperty(s => s.DuracaoMinutos, duracaoMinutos)) == 1;
    public async Task Inserir(Servico servico)
    {
        db.Servicos.Add(servico);
        await db.SaveChangesAsync();
    }

    public async Task<bool> Desativar(Guid id) =>
        await db.Servicos.Where(s => s.Id == id && s.Ativo)
            .ExecuteUpdateAsync(prop => prop.SetProperty(s => s.Ativo, false)) == 1;
}
