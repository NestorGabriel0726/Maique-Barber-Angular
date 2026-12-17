using System.Security.Claims;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
[Route("api/barbeiro")]
public sealed class BarbeiroController(AgendamentoService service) : ControllerBase
{
    private Guid UsuarioId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("agenda")]
    [ProducesResponseType(typeof(IReadOnlyList<AgendamentoResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AgendamentoResponse>>> Agenda([FromQuery] string data) =>
        Ok(await service.AgendaBarbeiro(UsuarioId, data));

    [HttpPatch("agendamentos/{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AtualizarStatus(Guid id, AtualizarStatusRequest request)
    {
        await service.AtualizarStatusBarbeiro(UsuarioId, id, request);
        return NoContent();
    }
}
