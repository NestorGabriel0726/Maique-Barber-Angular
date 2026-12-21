using System.Security.Claims;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.DTOs;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EquipeController(EquipeService service) : ControllerBase
{
    private Guid UsuarioId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/profissionais"), AllowAnonymous]
    public Task<IReadOnlyList<ProfissionalResponse>> Profissionais() => service.ListarPublico();

    [HttpPost("api/auth/convites/aceitar"), AllowAnonymous]
    public async Task<IActionResult> Aceitar(AtivarConviteRequest request)
    { await service.Aceitar(request); return NoContent(); }

    [HttpGet("api/barbeiro/equipe"), Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
    public Task<EquipeResponse> Equipe() => service.ListarPainel(UsuarioId);

    [HttpPost("api/barbeiro/equipe"), Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
    public Task<ConviteEquipeResponse> Criar(CriarMembroRequest request) => service.Criar(UsuarioId, request);

    [HttpPost("api/barbeiro/equipe/{id:guid}/convite"), Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
    public Task<ConviteEquipeResponse> Renovar(Guid id) => service.Renovar(UsuarioId, id);

    [HttpPatch("api/barbeiro/equipe/{id:guid}"), Authorize(Roles = nameof(PapelUsuario.Barbeiro))]
    public async Task<IActionResult> Atualizar(Guid id, AtualizarMembroRequest request)
    { await service.AtualizarDisponivel(UsuarioId, id, request.Ativo!.Value); return NoContent(); }
}
