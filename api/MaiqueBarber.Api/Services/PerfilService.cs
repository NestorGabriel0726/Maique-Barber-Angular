using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;

namespace MaiqueBarber.Api.Services;

public sealed class PerfilService(UsuarioRepository usuarios)
{
    public async Task<PerfilResponse> ObterPerfil(Guid usuarioId)
    {
        var u = await usuarios.Buscar(usuarioId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        return new PerfilResponse(u.Id, u.Nome, u.Email, u.Telefone, u.Papel.ToString());
    }

    public async Task<PerfilResponse> AtualizarPerfil(Guid usuarioId, AtualizarPerfilRequest request)
    {
        var u = await usuarios.CarregarParaEditar(usuarioId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuário não encontrado.");
        u.Nome = request.Nome.Trim();
        u.Telefone = Contato.NormalizarTelefone(request.Telefone);
        await usuarios.Salvar();
        return new PerfilResponse(u.Id, u.Nome, u.Email, u.Telefone, u.Papel.ToString());
    }
}
