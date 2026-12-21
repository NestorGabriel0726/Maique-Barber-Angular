using System.Security.Claims;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MaiqueBarber.Api.Controllers;

[ApiController, Authorize]
[Route("api/conta")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ContaController(PerfilService perfil, ContaService conta) : ControllerBase
{
    private Guid Id => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public Task<PerfilResponse> Obter() => perfil.ObterPerfil(Id);

    [HttpPut]
    public Task<PerfilResponse> Atualizar(AtualizarPerfilRequest request) => perfil.AtualizarPerfil(Id, request);

    [HttpPut("senha"), EnableRateLimiting("conta-credenciais")]
    public async Task<IActionResult> AlterarSenha(AlterarSenhaRequest request)
    { await conta.AlterarSenha(Id, request); return NoContent(); }

    [HttpPost("email"), EnableRateLimiting("conta-credenciais")]
    public async Task<IActionResult> SolicitarEmail(SolicitarEmailRequest request)
    { await conta.SolicitarEmail(Id, request); return Accepted(); }
}

[ApiController, AllowAnonymous, EnableRateLimiting("conta-credenciais")]
[Route("api/auth/conta")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RecuperacaoContaController(ContaService conta) : ControllerBase
{
    [HttpPost("recuperar-senha")]
    public async Task<IActionResult> Solicitar(RecuperarSenhaRequest request)
    { await conta.SolicitarRecuperacao(request); return Accepted(); }

    [HttpPost("redefinir-senha")]
    public async Task<IActionResult> Redefinir(RedefinirSenhaRequest request)
    { await conta.RedefinirSenha(request); return NoContent(); }

    [HttpPost("confirmar-email")]
    public async Task<IActionResult> ConfirmarEmail(CodigoContaRequest request)
    { await conta.ConfirmarEmail(request); return NoContent(); }
}
