using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(AuthService service, IConfiguration configuration) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TokenResponse>> Register(RegistroRequest request)
    {
        if (configuration.GetValue("Previa:Enabled", false))
            return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = "Prévia de teste. Use uma das contas fictícias fornecidas." });
        if (!configuration.GetValue("Operacao:ReceberReservas", true))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { mensagem = "Os agendamentos online ainda não foram abertos." });
        return Ok(await service.Registrar(request));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request) =>
        Ok(await service.Login(request));
}
