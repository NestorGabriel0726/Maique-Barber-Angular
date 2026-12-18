using System.Security.Claims;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/agendamentos")]
public sealed class AgendamentosController(AgendamentoService service, IConfiguration configuration) : ControllerBase
{
    private Guid UsuarioId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private PapelUsuario Papel => Enum.Parse<PapelUsuario>(User.FindFirstValue(ClaimTypes.Role)!);

    [HttpGet]
    [Authorize(Roles = nameof(PapelUsuario.Cliente))]
    [ProducesResponseType(typeof(IReadOnlyList<AgendamentoResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AgendamentoResponse>>> Historico() =>
        Ok(await service.HistoricoCliente(UsuarioId));

    [HttpPost]
    [Authorize(Roles = nameof(PapelUsuario.Cliente))]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AgendamentoResponse>> Criar(CriarAgendamentoRequest request)
    {
        if (!configuration.GetValue("Operacao:ReceberReservas", true))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { mensagem = "Os agendamentos online ainda não foram abertos." });
        var criado = await service.CriarAgendamento(UsuarioId, request);
        return CreatedAtAction(nameof(Historico), criado);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancelar(Guid id)
    {
        await service.CancelarAgendamento(UsuarioId, Papel, id);
        return NoContent();
    }
}
