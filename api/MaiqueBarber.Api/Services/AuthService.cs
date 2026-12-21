using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;
using Microsoft.AspNetCore.Identity;

namespace MaiqueBarber.Api.Services;

public sealed class AuthService(UsuarioRepository usuarios, TokenService tokens, TimeProvider clock)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();

    public async Task<TokenResponse> Registrar(RegistroRequest request)
    {
        var email = NormalizarEmail(request.Email);
        var telefone = Contato.NormalizarTelefone(request.Telefone);
        if (await usuarios.EmailExiste(email))
            throw new ApiException(StatusCodes.Status409Conflict, "Este e-mail já está cadastrado.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome.Trim(),
            Email = email,
            Telefone = telefone,
            Papel = PapelUsuario.Cliente, // cadastro público nunca cria barbeiro
            CriadoEm = clock.GetUtcNow()
        };
        usuario.SenhaHash = Hasher.HashPassword(usuario, request.Senha);
        await usuarios.Inserir(usuario);
        return EmitirToken(usuario);
    }

    public async Task<TokenResponse> Login(LoginRequest request)
    {
        var email = NormalizarEmail(request.Email);
        var usuario = await usuarios.CarregarPorEmail(email);
        if (usuario is null || (usuario.MembroEquipe && usuario.SenhaHash.Length == 0))
            throw new ApiException(StatusCodes.Status401Unauthorized, "E-mail ou senha inválidos.");

        var check = Hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.Senha);
        if (check == PasswordVerificationResult.Failed)
            throw new ApiException(StatusCodes.Status401Unauthorized, "E-mail ou senha inválidos.");

        if (check == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.SenhaHash = Hasher.HashPassword(usuario, request.Senha);
            await usuarios.Salvar();
        }

        return EmitirToken(usuario);
    }

    private TokenResponse EmitirToken(Usuario u) =>
        new(tokens.Criar(u), u.Nome, u.Email, u.Telefone, u.Papel.ToString());

    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
}
