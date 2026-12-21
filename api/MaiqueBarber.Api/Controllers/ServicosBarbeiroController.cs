using System.Security.Claims;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
[Route("api/barbeiro/servicos")]
public sealed class ServicosBarbeiroController(CatalogoService service, EquipeService equipe) : ControllerBase
{
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar(Guid id, AtualizarServicoRequest request)
    {
        if (!await equipe.EhTitular(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))) return Forbid();
        await service.AtualizarServico(id, request);
        return NoContent();
    }
}
