using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MaiqueBarber.Api.Data;
using Microsoft.IdentityModel.Tokens;

namespace MaiqueBarber.Api.Services;

public sealed class TokenService(IConfiguration configuration)
{
    public string Criar(Usuario usuario)
    {
        var secret = configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Configure Jwt:Secret (User Secrets ou variável de ambiente).");
        if (Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("Jwt:Secret precisa ter ao menos 32 bytes.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nome),
            new Claim(ClaimTypes.Email, usuario.Email),
            new Claim(ClaimTypes.Role, usuario.Papel.ToString()),
            new Claim("ver_sessao", usuario.VersaoSessao.ToString())
        };

        var hours = configuration.GetValue("Jwt:ExpirationHours", 8);
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"] ?? "MaiqueBarber.Api",
            audience: configuration["Jwt:Audience"] ?? "MaiqueBarber.Frontend",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(hours),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
