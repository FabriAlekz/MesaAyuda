namespace MesaAyuda.Api.Domain;

/// <summary>Tiempo máximo de resolución según la prioridad del ticket.</summary>
public static class SlaPolicy
{
    public static TimeSpan TiempoResolucion(Prioridad prioridad) => prioridad switch
    {
        Prioridad.Critica => TimeSpan.FromHours(4),
        Prioridad.Alta => TimeSpan.FromHours(8),
        Prioridad.Media => TimeSpan.FromHours(24),
        Prioridad.Baja => TimeSpan.FromHours(72),
        _ => throw new ArgumentOutOfRangeException(nameof(prioridad))
    };

    /// <summary>Porcentaje de tiempo consumido a partir del cual el ticket se considera en riesgo.</summary>
    public const double UmbralRiesgo = 0.75;
}
