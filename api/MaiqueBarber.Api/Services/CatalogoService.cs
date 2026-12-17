using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Services;

public sealed class CatalogoService(ServicoRepository servicos)
{
    public async Task<IReadOnlyList<ServicoResponse>> ListarServicos() =>
        (await servicos.ListarAtivos())
            .Select(s => new ServicoResponse(s.Id, s.Nome, s.Preco, s.DuracaoMinutos))
            .ToList();

    public async Task<IReadOnlyList<ServicoPublicoResponse>> ListarCatalogoPublico() =>
        (await servicos.ListarAtivos())
            .Select(s => new ServicoPublicoResponse(s.Id, s.Nome, s.Preco, s.DuracaoMinutos, s.Descricao))
            .ToList();

    public async Task AtualizarServico(Guid id, AtualizarServicoRequest request)
    {
        var nome = request.Nome.Trim();
        var preco = request.Preco!.Value;
        if (nome.Length == 0 || decimal.Round(preco, 2) != preco)
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Informe um nome e um preço com até duas casas decimais.");

        if (!await servicos.AtualizarAtivo(id, nome, preco, request.DuracaoMinutos!.Value))
            throw new ApiException(StatusCodes.Status404NotFound, "Serviço ativo não encontrado.");
    }
}
