using System.Security.Claims;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/clientes")]
public sealed class ClientesController(PerfilService service) : ControllerBase
{
    private Guid UsuarioId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("me")]
    [ProducesResponseType(typeof(PerfilResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PerfilResponse>> Me() => Ok(await service.ObterPerfil(UsuarioId));

    [HttpPut("me")]
    [ProducesResponseType(typeof(PerfilResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PerfilResponse>> Atualizar(AtualizarPerfilRequest request) =>
        Ok(await service.AtualizarPerfil(UsuarioId, request));
}
