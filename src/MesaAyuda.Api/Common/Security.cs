using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MesaAyuda.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MesaAyuda.Api.Common;

public sealed class JwtOptions
{
    public string Issuer { get; init; } = "MesaAyuda";
    public string Audience { get; init; } = "MesaAyuda.Web";
    public string Key { get; init; } = default!;
    public int ExpirationMinutes { get; init; } = 480;
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    public string Create(User user)
    {
        var o = options.Value;
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.Nombre),
            new(ClaimTypes.Role, user.Rol.ToString()),
        ];
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(o.Issuer, o.Audience, claims,
            expires: time.GetUtcNow().UtcDateTime.AddMinutes(o.ExpirationMinutes), signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

/// <summary>Usuario autenticado de la petición, leído desde el token.</summary>
public sealed record CurrentUser(int Id, Rol Rol)
{
    public static CurrentUser From(ClaimsPrincipal principal) => new(
        int.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
        Enum.Parse<Rol>(principal.FindFirstValue(ClaimTypes.Role)!));

    public bool EsStaff => Rol is Rol.Agente or Rol.Supervisor;
}

public static class Policies
{
    public const string Staff = "Staff";
    public const string Supervisor = "Supervisor";
}
