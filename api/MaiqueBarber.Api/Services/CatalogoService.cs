using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Services;

public sealed class CatalogoService(ServicoRepository servicos)
{
    public async Task<IReadOnlyList<ServicoResponse>> ListarServicos() =>
        (await servicos.ListarAtivos())
            .Select(s => new ServicoResponse(s.Id, s.Nome, s.Preco, s.DuracaoMinutos))
            .ToList();
}
