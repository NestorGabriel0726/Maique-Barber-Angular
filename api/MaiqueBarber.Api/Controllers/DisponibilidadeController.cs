using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/disponibilidade")]
public sealed class DisponibilidadeController(BarberService barber) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(DisponibilidadeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DisponibilidadeResponse>> Obter(
        [FromQuery] string data,
        [FromQuery] Guid servicoId) =>
        Ok(await barber.Disponibilidade(data, servicoId));
}
