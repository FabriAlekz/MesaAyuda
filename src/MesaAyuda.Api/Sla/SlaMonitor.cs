using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Sla;

/// <summary>Lógica de escalamiento separada del BackgroundService para poder probarla.</summary>
public sealed class SlaEscalator(AppDbContext db, TimeProvider time, ILogger<SlaEscalator> logger)
{
    public async Task<int> EscalateOverdueAsync(CancellationToken ct)
    {
        var ahora = time.GetUtcNow().UtcDateTime;
        var activos = new[] { EstadoTicket.Abierto, EstadoTicket.EnProgreso, EstadoTicket.EnEspera };
        var vencidos = await db.Tickets
            .Where(t => !t.Escalado && activos.Contains(t.Estado) && t.VenceEn < ahora)
            .ToListAsync(ct);

        var escalados = vencidos.Count(t => t.EscalarSiVencido(ahora));
        if (escalados > 0)
        {
            await db.SaveChangesAsync(ct);
            // Aquí se integraría una notificación (correo, Teams) al supervisor.
            logger.LogWarning("SLA vencido: {Cantidad} ticket(s) escalados: {Ids}", escalados, string.Join(", ", vencidos.Select(t => $"#{t.Id}")));
        }
        return escalados;
    }
}

/// <summary>Revisa periódicamente los tickets y escala los que vencieron su SLA.</summary>
public sealed class SlaMonitorService(IServiceScopeFactory scopes, IConfiguration config, ILogger<SlaMonitorService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("Sla:IntervaloSegundos", 60));
        using var timer = new PeriodicTimer(interval);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<SlaEscalator>().EscalateOverdueAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error al revisar el SLA");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
