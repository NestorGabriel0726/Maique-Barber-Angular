using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/servicos")]
public sealed class ServicosController(CatalogoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ServicoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ServicoResponse>>> Listar() =>
        Ok(await service.ListarServicos());
}
