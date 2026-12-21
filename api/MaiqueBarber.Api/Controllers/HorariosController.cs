using System.Security.Claims;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
[Route("api/barbeiro/horarios")]
public sealed class HorariosController(HorariosService service, EquipeService equipe) : ControllerBase
{
    private Task<Guid?> Agenda() => equipe.AgendaDoBarbeiro(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
    [HttpGet]
    public async Task<HorariosResponse> Listar() => await service.ListarHorarios(await Agenda());

    [HttpPut("expediente/{dia:int}")]
    public async Task<IActionResult> AtualizarExpediente(int dia, AtualizarExpedienteRequest request)
    {
        await service.AtualizarExpediente(dia, request, await Agenda());
        return NoContent();
    }

    [HttpPost("folgas")]
    public async Task<ActionResult<FolgaResponse>> CriarFolga(CriarFolgaRequest request) =>
        StatusCode(StatusCodes.Status201Created, await service.CriarFolga(request, await Agenda()));

    [HttpDelete("folgas/{id:guid}")]
    public async Task<IActionResult> RemoverFolga(Guid id)
    {
        await service.RemoverFolga(id, await Agenda());
        return NoContent();
    }
}

[ApiController]
[Route("api/expediente")]
public sealed class ExpedientePublicoController(HorariosService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IReadOnlyList<DiaExpediente>> Listar() => service.ListarExpediente();
}
