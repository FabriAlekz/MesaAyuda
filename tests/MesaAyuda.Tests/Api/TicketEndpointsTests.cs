using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using MesaAyuda.Api.Features.Dashboard;
using MesaAyuda.Api.Features.Tickets;
using MesaAyuda.Api.Sla;
using Microsoft.Extensions.DependencyInjection;

namespace MesaAyuda.Tests.Api;

public class TicketEndpointsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TicketEndpointsTests(ApiFactory factory) => _factory = factory;

    private static async Task<TicketDetailDto> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<TicketDetailDto>(JsonOptions.Default))!;

    private async Task<TicketDetailDto> CrearTicket(HttpClient client, Prioridad prioridad = Prioridad.Alta)
    {
        var response = await client.PostAsJsonAsync("/api/tickets",
            new CreateTicketRequest("La impresora no responde", "No imprime desde ayer", Categoria.Hardware, prioridad), JsonOptions.Default);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return await Read(response);
    }

    [Fact]
    public async Task Sin_token_responde_401()
    {
        var response = await _factory.CreateClient().GetAsync("/api/tickets");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_con_contrasena_incorrecta_responde_401()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "usuario@demo.pe", password = "mala" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Crear_ticket_calcula_el_vencimiento_SLA()
    {
        var client = await _factory.ClientAsync("usuario@demo.pe");

        var ticket = await CrearTicket(client, Prioridad.Critica);

        ticket.Resumen.Estado.Should().Be("Abierto");
        ticket.Resumen.VenceEn.Should().Be(ticket.Resumen.CreadoEn.AddHours(4));
        ticket.Resumen.Sla.Should().Be("EnPlazo");
    }

    [Fact]
    public async Task Datos_invalidos_devuelven_400_con_errores_por_campo()
    {
        var client = await _factory.ClientAsync("usuario@demo.pe");

        var response = await client.PostAsJsonAsync("/api/tickets", new { titulo = "", descripcion = "", categoria = "Redes", prioridad = "Alta" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Titulo");
    }

    [Fact]
    public async Task Un_solicitante_no_ve_tickets_de_otros()
    {
        var sofia = await _factory.ClientAsync("usuario@demo.pe");
        var raul = await _factory.ClientAsync("contabilidad@demo.pe");
        var ticket = await CrearTicket(sofia);

        var response = await raul.GetAsync($"/api/tickets/{ticket.Resumen.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_solicitante_no_puede_cambiar_estados_ni_ver_el_dashboard()
    {
        var sofia = await _factory.ClientAsync("usuario@demo.pe");
        var ticket = await CrearTicket(sofia);

        (await sofia.PostAsJsonAsync($"/api/tickets/{ticket.Resumen.Id}/status", new { estado = "Resuelto" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await sofia.GetAsync("/api/dashboard/kpis")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Flujo_completo_tomar_responder_y_resolver()
    {
        var sofia = await _factory.ClientAsync("usuario@demo.pe");
        var agente = await _factory.ClientAsync("agente1@demo.pe");
        var ticket = await CrearTicket(sofia);
        var url = $"/api/tickets/{ticket.Resumen.Id}";

        var tomado = await Read(await agente.PostAsync($"{url}/take", null));
        tomado.Resumen.Estado.Should().Be("EnProgreso");
        tomado.Resumen.Agente.Should().Be("Diego Ramos");

        await agente.PostAsJsonAsync($"{url}/comments", new AddCommentRequest("Revisar el driver", true), JsonOptions.Default);
        await agente.PostAsJsonAsync($"{url}/comments", new AddCommentRequest("Ya lo estamos revisando", false), JsonOptions.Default);
        var resuelto = await Read(await agente.PostAsJsonAsync($"{url}/status", new ChangeStatusRequest(EstadoTicket.Resuelto), JsonOptions.Default));
        resuelto.Resumen.Estado.Should().Be("Resuelto");
        resuelto.Resumen.Sla.Should().Be("Cumplido");

        // El solicitante no ve la nota interna.
        var vistaSolicitante = await Read(await sofia.GetAsync(url));
        vistaSolicitante.Comentarios.Should().ContainSingle().Which.Texto.Should().Be("Ya lo estamos revisando");
    }

    [Fact]
    public async Task Transicion_invalida_devuelve_422()
    {
        var sofia = await _factory.ClientAsync("usuario@demo.pe");
        var supervisor = await _factory.ClientAsync("supervisor@demo.pe");
        var ticket = await CrearTicket(sofia);

        var response = await supervisor.PostAsJsonAsync($"/api/tickets/{ticket.Resumen.Id}/status",
            new ChangeStatusRequest(EstadoTicket.Cerrado), JsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task El_escalador_marca_los_tickets_vencidos()
    {
        var sofia = await _factory.ClientAsync("usuario@demo.pe");
        var ticket = await CrearTicket(sofia, Prioridad.Critica);

        _factory.Clock.Advance(TimeSpan.FromHours(5));
        using (var scope = _factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<SlaEscalator>().EscalateOverdueAsync(default);

        var detalle = await Read(await sofia.GetAsync($"/api/tickets/{ticket.Resumen.Id}"));
        detalle.Resumen.Escalado.Should().BeTrue();
        detalle.Resumen.Sla.Should().Be("Vencido");
    }

    [Fact]
    public async Task El_dashboard_devuelve_KPIs_para_el_supervisor()
    {
        var supervisor = await _factory.ClientAsync("supervisor@demo.pe");

        var kpis = await supervisor.GetFromJsonAsync<KpiDto>("/api/dashboard/kpis", JsonOptions.Default);

        kpis!.ResueltosPeriodo.Should().BeGreaterThan(0);
        kpis.CumplimientoSla.Should().BeInRange(0, 100);
        kpis.Tendencia.Should().HaveCount(14);
    }

    [Fact]
    public async Task JSON_malformado_devuelve_400_y_no_500()
    {
        var client = await _factory.ClientAsync("usuario@demo.pe");
        var body = new StringContent("{ \"titulo\": ", System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/tickets", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Health_check_responde_Healthy()
    {
        var response = await _factory.CreateClient().GetStringAsync("/health");
        response.Should().Be("Healthy");
    }
}
