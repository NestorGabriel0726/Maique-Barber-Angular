using MaiqueBarber.Api.Data;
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
        var nome = ValidarNomePreco(request.Nome, request.Preco!.Value);
        var preco = request.Preco.Value;

        if (!await servicos.AtualizarAtivo(id, nome, preco, request.DuracaoMinutos!.Value))
            throw new ApiException(StatusCodes.Status404NotFound, "Serviço ativo não encontrado.");
    }

    public async Task<ServicoPublicoResponse> CriarServico(CriarServicoRequest request)
    {
        var nome = ValidarNomePreco(request.Nome, request.Preco!.Value);
        var descricao = request.Descricao?.Trim();
        var servico = new Servico
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Preco = request.Preco.Value,
            DuracaoMinutos = request.DuracaoMinutos!.Value,
            Descricao = string.IsNullOrEmpty(descricao) ? null : descricao,
            Ativo = true
        };
        await servicos.Inserir(servico);
        return new ServicoPublicoResponse(servico.Id, servico.Nome, servico.Preco,
            servico.DuracaoMinutos, servico.Descricao);
    }

    public async Task ExcluirServico(Guid id)
    {
        // Não remover a linha: reservas anteriores continuam vinculadas ao serviço.
        if (!await servicos.Desativar(id))
            throw new ApiException(StatusCodes.Status404NotFound, "Serviço ativo não encontrado.");
    }

    private static string ValidarNomePreco(string nome, decimal preco)
    {
        var limpo = nome.Trim();
        if (limpo.Length == 0 || decimal.Round(preco, 2) != preco)
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Informe um nome e um preço com até duas casas decimais.");
        return limpo;
    }
}
