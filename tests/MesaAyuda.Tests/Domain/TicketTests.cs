using FluentAssertions;
using MesaAyuda.Api.Domain;

namespace MesaAyuda.Tests.Domain;

public class TicketTests
{
    private static readonly DateTime T0 = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly User Solicitante = new("u@demo.pe", "Usuario", "x", Rol.Solicitante);
    private static readonly User Agente = new("a@demo.pe", "Agente", "x", Rol.Agente);

    private static Ticket NuevoTicket(Prioridad prioridad = Prioridad.Alta) =>
        new("Sin conexión a la VPN", "Detalle", Categoria.Redes, prioridad, Solicitante, T0);

    [Theory]
    [InlineData(Prioridad.Critica, 4)]
    [InlineData(Prioridad.Alta, 8)]
    [InlineData(Prioridad.Media, 24)]
    [InlineData(Prioridad.Baja, 72)]
    public void El_vencimiento_depende_de_la_prioridad(Prioridad prioridad, int horas)
    {
        NuevoTicket(prioridad).VenceEn.Should().Be(T0.AddHours(horas));
    }

    [Fact]
    public void Resolver_dentro_del_plazo_cumple_el_SLA()
    {
        var ticket = NuevoTicket();
        ticket.Asignar(Agente, T0.AddMinutes(10));
        ticket.CambiarEstado(EstadoTicket.Resuelto, T0.AddHours(7));

        ticket.SlaIncumplido(T0.AddDays(3)).Should().BeFalse();
    }

    [Fact]
    public void Un_ticket_activo_pasado_el_vencimiento_incumple_el_SLA()
    {
        var ticket = NuevoTicket();
        ticket.SlaIncumplido(T0.AddHours(7)).Should().BeFalse();
        ticket.SlaIncumplido(T0.AddHours(9)).Should().BeTrue();
        ticket.ConsumoSla(T0.AddHours(6)).Should().BeApproximately(0.75, 0.001);
    }

    [Fact]
    public void Asignar_un_ticket_abierto_lo_pasa_a_en_progreso()
    {
        var ticket = NuevoTicket();
        ticket.Asignar(Agente, T0);
        ticket.Estado.Should().Be(EstadoTicket.EnProgreso);
        ticket.AgenteId.Should().Be(Agente.Id);
    }

    [Fact]
    public void No_permite_transiciones_invalidas()
    {
        var ticket = NuevoTicket();
        var act = () => ticket.CambiarEstado(EstadoTicket.Cerrado, T0);
        act.Should().Throw<DomainException>().WithMessage("No se puede pasar de Abierto a Cerrado.");
    }

    [Fact]
    public void Iniciar_atencion_sin_agente_no_esta_permitido()
    {
        var act = () => NuevoTicket().CambiarEstado(EstadoTicket.EnProgreso, T0);
        act.Should().Throw<DomainException>().WithMessage("Asigne un agente*");
    }

    [Fact]
    public void Reabrir_un_ticket_resuelto_borra_la_fecha_de_resolucion()
    {
        var ticket = NuevoTicket();
        ticket.Asignar(Agente, T0);
        ticket.CambiarEstado(EstadoTicket.Resuelto, T0.AddHours(1));
        ticket.CambiarEstado(EstadoTicket.EnProgreso, T0.AddHours(2));

        ticket.ResueltoEn.Should().BeNull();
        ticket.EstaActivo.Should().BeTrue();
    }

    [Fact]
    public void La_primera_respuesta_publica_del_agente_queda_registrada()
    {
        var ticket = NuevoTicket();
        ticket.Comentar(Solicitante, "¿Alguna novedad?", false, T0.AddMinutes(5));
        ticket.Comentar(Agente, "Nota interna", true, T0.AddMinutes(10));
        ticket.PrimeraRespuestaEn.Should().BeNull();

        ticket.Comentar(Agente, "Estamos revisando", false, T0.AddMinutes(20));
        ticket.PrimeraRespuestaEn.Should().Be(T0.AddMinutes(20));
    }

    [Fact]
    public void Un_solicitante_no_puede_crear_notas_internas()
    {
        var act = () => NuevoTicket().Comentar(Solicitante, "secreto", true, T0);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Escalar_solo_ocurre_una_vez_y_despues_del_vencimiento()
    {
        var ticket = NuevoTicket(Prioridad.Critica);
        ticket.EscalarSiVencido(T0.AddHours(3)).Should().BeFalse();
        ticket.EscalarSiVencido(T0.AddHours(5)).Should().BeTrue();
        ticket.EscalarSiVencido(T0.AddHours(6)).Should().BeFalse();
        ticket.Escalado.Should().BeTrue();
    }
}
