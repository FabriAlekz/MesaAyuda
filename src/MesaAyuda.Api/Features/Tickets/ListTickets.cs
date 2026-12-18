using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MesaAyuda.Api.Features.Tickets;

public sealed record TicketPage(IReadOnlyList<TicketSummaryDto> Items, int Page, int PageSize, int Total);

public sealed class ListTickets : IEndpoint
{
    public void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/tickets", Handle).RequireAuthorization().WithTags("Tickets");

    /// <param name="vista">activos (por defecto), todos, mios (asignados a mí), sinAsignar, vencidos</param>
    private static async Task<TicketPage> Handle(ClaimsPrincipal principal, AppDbContext db, TimeProvider time,
        string? vista, Prioridad? prioridad, Categoria? categoria, string? q, int page = 1, int pageSize = 20,
        CancellationToken ct = default)
    {
        var user = CurrentUser.From(principal);
        var ahora = time.GetUtcNow().UtcDateTime;
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Tickets.AsNoTracking().Include(t => t.Solicitante).Include(t => t.Agente).AsQueryable();

        // Un solicitante solo ve sus propios tickets.
        if (!user.EsStaff) query = query.Where(t => t.SolicitanteId == user.Id);

        var activos = new[] { EstadoTicket.Abierto, EstadoTicket.EnProgreso, EstadoTicket.EnEspera };
        query = vista switch
        {
            "todos" => query,
            "mios" => query.Where(t => t.AgenteId == user.Id && activos.Contains(t.Estado)),
            "sinAsignar" => query.Where(t => t.AgenteId == null && activos.Contains(t.Estado)),
            "vencidos" => query.Where(t => activos.Contains(t.Estado) && t.VenceEn < ahora),
            _ => query.Where(t => activos.Contains(t.Estado)),
        };
        if (prioridad is not null) query = query.Where(t => t.Prioridad == prioridad);
        if (categoria is not null) query = query.Where(t => t.Categoria == categoria);
        if (!string.IsNullOrWhiteSpace(q))
            query = int.TryParse(q.TrimStart('#'), out var id)
                ? query.Where(t => t.Id == id)
                : query.Where(t => t.Titulo.Contains(q));

        var total = await query.CountAsync(ct);
        // Activos: primero los que vencen antes. Historial: los más recientes primero.
        var ordered = vista == "todos"
            ? query.OrderByDescending(t => t.CreadoEn)
            : query.OrderBy(t => t.VenceEn).ThenByDescending(t => t.Prioridad);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return new TicketPage(items.Select(t => t.ToSummary(ahora)).ToList(), page, pageSize, total);
    }
}
