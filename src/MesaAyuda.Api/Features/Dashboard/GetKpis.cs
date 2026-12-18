using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Features.Dashboard;

public sealed record CountItem(string Nombre, int Cantidad);
public sealed record DailyTrend(DateOnly Fecha, int Creados, int Resueltos);

public sealed record KpiDto(
    int Activos, int Vencidos, int EnRiesgo, int SinAsignar,
    double CumplimientoSla, double HorasPromedioResolucion, double HorasPromedioPrimeraRespuesta, int ResueltosPeriodo,
    IReadOnlyList<CountItem> ActivosPorCategoria, IReadOnlyList<CountItem> CargaPorAgente,
    IReadOnlyList<CountItem> CumplimientoPorPrioridad, IReadOnlyList<DailyTrend> Tendencia);

public sealed class GetKpis : IEndpoint
{
    private const int DiasPeriodo = 30;
    private const int DiasTendencia = 14;

    public void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/dashboard/kpis", Handle).RequireAuthorization(Policies.Staff).WithTags("Dashboard");

    private static async Task<KpiDto> Handle(AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var ahora = time.GetUtcNow().UtcDateTime;
        var desde = ahora.Date.AddDays(-DiasPeriodo);
        var activosEstados = new[] { EstadoTicket.Abierto, EstadoTicket.EnProgreso, EstadoTicket.EnEspera };

        var activos = await db.Tickets.AsNoTracking().Include(t => t.Agente)
            .Where(t => activosEstados.Contains(t.Estado)).ToListAsync(ct);

        // Tickets resueltos en el periodo: el volumen es acotado, así que se agregan en memoria
        // (diferencias de fechas portables entre SQL Server y SQLite).
        var resueltos = await db.Tickets.AsNoTracking()
            .Where(t => t.ResueltoEn != null && t.ResueltoEn >= desde).ToListAsync(ct);

        var inicioTendencia = ahora.Date.AddDays(-(DiasTendencia - 1));
        var creadosRecientes = await db.Tickets.AsNoTracking().Where(t => t.CreadoEn >= inicioTendencia)
            .Select(t => t.CreadoEn).ToListAsync(ct);

        var aTiempo = resueltos.Count(t => !t.SlaIncumplido(ahora));
        var conRespuesta = resueltos.Where(t => t.PrimeraRespuestaEn != null).ToList();

        return new KpiDto(
            Activos: activos.Count,
            Vencidos: activos.Count(t => ahora > t.VenceEn),
            EnRiesgo: activos.Count(t => ahora <= t.VenceEn && t.ConsumoSla(ahora) >= SlaPolicy.UmbralRiesgo),
            SinAsignar: activos.Count(t => t.AgenteId == null),
            CumplimientoSla: resueltos.Count == 0 ? 100 : Math.Round(100.0 * aTiempo / resueltos.Count, 1),
            HorasPromedioResolucion: resueltos.Count == 0 ? 0
                : Math.Round(resueltos.Average(t => (t.ResueltoEn!.Value - t.CreadoEn).TotalHours), 1),
            HorasPromedioPrimeraRespuesta: conRespuesta.Count == 0 ? 0
                : Math.Round(conRespuesta.Average(t => (t.PrimeraRespuestaEn!.Value - t.CreadoEn).TotalHours), 1),
            ResueltosPeriodo: resueltos.Count,
            ActivosPorCategoria: activos.GroupBy(t => t.Categoria.ToString())
                .Select(g => new CountItem(g.Key, g.Count())).OrderByDescending(x => x.Cantidad).ToList(),
            CargaPorAgente: activos.Where(t => t.Agente != null).GroupBy(t => t.Agente!.Nombre)
                .Select(g => new CountItem(g.Key, g.Count())).OrderByDescending(x => x.Cantidad).ToList(),
            CumplimientoPorPrioridad: resueltos.GroupBy(t => t.Prioridad).OrderByDescending(g => g.Key)
                .Select(g => new CountItem(g.Key.ToString(), (int)Math.Round(100.0 * g.Count(t => !t.SlaIncumplido(ahora)) / g.Count())))
                .ToList(),
            Tendencia: Enumerable.Range(0, DiasTendencia).Select(i => inicioTendencia.AddDays(i)).Select(d =>
                new DailyTrend(DateOnly.FromDateTime(d),
                    creadosRecientes.Count(c => c.Date == d),
                    resueltos.Count(r => r.ResueltoEn!.Value.Date == d))).ToList());
    }
}
