using FluentValidation;
using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Features.Auth;

public sealed record LoginRequest(string Email, string Password);
public sealed record LoginResponse(string Token, int UserId, string Nombre, string Rol);

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class Login : IEndpoint
{
    public void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/auth/login", Handle).WithValidation<LoginRequest>().AllowAnonymous().WithTags("Auth");

    private static async Task<IResult> Handle(LoginRequest request, AppDbContext db, IPasswordHasher hasher,
        JwtTokenService tokens, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
            return Results.Problem(title: "No autorizado", detail: "Credenciales inválidas.", statusCode: 401);

        return Results.Ok(new LoginResponse(tokens.Create(user), user.Id, user.Nombre, user.Rol.ToString()));
    }
}
