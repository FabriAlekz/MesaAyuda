using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Features.Tickets;

public sealed record TicketSummaryDto(int Id, string Titulo, string Categoria, string Prioridad, string Estado,
    string Solicitante, string? Agente, DateTime CreadoEn, DateTime VenceEn, string Sla, double ConsumoSla, bool Escalado);

public sealed record CommentDto(int Id, string Autor, string RolAutor, string Texto, bool Interno, DateTime CreadoEn);

public sealed record TicketDetailDto(TicketSummaryDto Resumen, string Descripcion, int? AgenteId, DateTime? PrimeraRespuestaEn,
    DateTime? ResueltoEn, IReadOnlyList<string> EstadosPermitidos, IReadOnlyList<CommentDto> Comentarios);

internal static class TicketMapping
{
    private static readonly Dictionary<EstadoTicket, EstadoTicket[]> Siguientes = new()
    {
        [EstadoTicket.Abierto] = [EstadoTicket.EnProgreso],
        [EstadoTicket.EnProgreso] = [EstadoTicket.EnEspera, EstadoTicket.Resuelto],
        [EstadoTicket.EnEspera] = [EstadoTicket.EnProgreso],
        [EstadoTicket.Resuelto] = [EstadoTicket.Cerrado, EstadoTicket.EnProgreso],
        [EstadoTicket.Cerrado] = [],
    };

    /// <summary>Semáforo SLA para la interfaz.</summary>
    public static string EstadoSla(this Ticket t, DateTime ahora) => t.EstaActivo
        ? (ahora > t.VenceEn ? "Vencido" : t.ConsumoSla(ahora) >= SlaPolicy.UmbralRiesgo ? "EnRiesgo" : "EnPlazo")
        : (t.SlaIncumplido(ahora) ? "Incumplido" : "Cumplido");

    public static TicketSummaryDto ToSummary(this Ticket t, DateTime ahora) =>
        new(t.Id, t.Titulo, t.Categoria.ToString(), t.Prioridad.ToString(), t.Estado.ToString(), t.Solicitante.Nombre,
            t.Agente?.Nombre, t.CreadoEn, t.VenceEn, t.EstadoSla(ahora), Math.Round(Math.Min(t.ConsumoSla(ahora), 9.99), 2), t.Escalado);

    public static TicketDetailDto ToDetail(this Ticket t, CurrentUser user, DateTime ahora) =>
        new(t.ToSummary(ahora), t.Descripcion, t.AgenteId, t.PrimeraRespuestaEn, t.ResueltoEn,
            user.EsStaff ? Siguientes[t.Estado].Select(e => e.ToString()).ToList() : [],
            t.Comentarios.Where(c => user.EsStaff || !c.Interno).OrderBy(c => c.CreadoEn)
                .Select(c => new CommentDto(c.Id, c.Autor.Nombre, c.Autor.Rol.ToString(), c.Texto, c.Interno, c.CreadoEn)).ToList());

    /// <summary>Carga un ticket con sus relaciones y verifica que el usuario pueda verlo.</summary>
    public static async Task<Ticket> LoadForUserAsync(this AppDbContext db, int id, CurrentUser user, CancellationToken ct)
    {
        var ticket = await db.Tickets
            .Include(t => t.Solicitante).Include(t => t.Agente)
            .Include(t => t.Comentarios).ThenInclude(c => c.Autor)
            .SingleOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException($"El ticket #{id} no existe.");

        if (!user.EsStaff && ticket.SolicitanteId != user.Id)
            throw new NotFoundException($"El ticket #{id} no existe."); // no revela tickets ajenos
        return ticket;
    }
}
