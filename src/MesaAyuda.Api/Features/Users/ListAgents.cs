using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Features.Users;

public sealed record AgentDto(int Id, string Nombre, string Rol);

public sealed class ListAgents : IEndpoint
{
    public void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/agents", Handle).RequireAuthorization(Policies.Staff).WithTags("Usuarios");

    private static async Task<List<AgentDto>> Handle(AppDbContext db, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Rol == Rol.Agente || u.Rol == Rol.Supervisor)
            .OrderBy(u => u.Nombre)
            .Select(u => new AgentDto(u.Id, u.Nombre, u.Rol.ToString()))
            .ToListAsync(ct);
}
