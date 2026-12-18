using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using System.Security.Claims;

namespace MesaAyuda.Api.Features.Tickets;

public sealed class GetTicket : IEndpoint
{
    public void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/tickets/{id:int}", Handle).RequireAuthorization().WithTags("Tickets");

    private static async Task<TicketDetailDto> Handle(int id, ClaimsPrincipal principal, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var user = CurrentUser.From(principal);
        var ticket = await db.LoadForUserAsync(id, user, ct);
        return ticket.ToDetail(user, time.GetUtcNow().UtcDateTime);
    }
}
