using FluentValidation;
using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using System.Security.Claims;

namespace MesaAyuda.Api.Features.Tickets;

public sealed record AssignRequest(int AgenteId);
public sealed record ChangeStatusRequest(EstadoTicket Estado);
public sealed record AddCommentRequest(string Texto, bool Interno);

public sealed class AddCommentValidator : AbstractValidator<AddCommentRequest>
{
    public AddCommentValidator() => RuleFor(x => x.Texto).NotEmpty().MaximumLength(4000);
}

/// <summary>Acciones sobre un ticket existente: asignar, cambiar estado y comentar.</summary>
public sealed class UpdateTicket : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/tickets/{id:int}").WithTags("Tickets");
        group.MapPost("/assign", Assign).RequireAuthorization(Policies.Supervisor);
        group.MapPost("/take", Take).RequireAuthorization(Policies.Staff);
        group.MapPost("/status", ChangeStatus).RequireAuthorization(Policies.Staff);
        group.MapPost("/comments", AddComment).WithValidation<AddCommentRequest>().RequireAuthorization();
    }

    private static async Task<TicketDetailDto> Assign(int id, AssignRequest request, ClaimsPrincipal principal,
        AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var user = CurrentUser.From(principal);
        var ticket = await db.LoadForUserAsync(id, user, ct);
        var agente = await db.Users.FindAsync([request.AgenteId], ct) ?? throw new NotFoundException("El agente no existe.");
        var ahora = time.GetUtcNow().UtcDateTime;
        ticket.Asignar(agente, ahora);
        await db.SaveChangesAsync(ct);
        return ticket.ToDetail(user, ahora);
    }

    /// <summary>El agente se asigna el ticket a sí mismo.</summary>
    private static async Task<TicketDetailDto> Take(int id, ClaimsPrincipal principal, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var user = CurrentUser.From(principal);
        var ticket = await db.LoadForUserAsync(id, user, ct);
        var yo = await db.Users.FindAsync([user.Id], ct) ?? throw new ForbiddenException("Usuario no válido.");
        var ahora = time.GetUtcNow().UtcDateTime;
        ticket.Asignar(yo, ahora);
        await db.SaveChangesAsync(ct);
        return ticket.ToDetail(user, ahora);
    }

    private static async Task<TicketDetailDto> ChangeStatus(int id, ChangeStatusRequest request, ClaimsPrincipal principal,
        AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var user = CurrentUser.From(principal);
        var ticket = await db.LoadForUserAsync(id, user, ct);
        if (user.Rol == Rol.Agente && ticket.AgenteId is not null && ticket.AgenteId != user.Id)
            throw new ForbiddenException("Solo el agente asignado o un supervisor puede cambiar el estado.");

        var ahora = time.GetUtcNow().UtcDateTime;
        ticket.CambiarEstado(request.Estado, ahora);
        await db.SaveChangesAsync(ct);
        return ticket.ToDetail(user, ahora);
    }

    private static async Task<TicketDetailDto> AddComment(int id, AddCommentRequest request, ClaimsPrincipal principal,
        AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var user = CurrentUser.From(principal);
        var ticket = await db.LoadForUserAsync(id, user, ct);
        var autor = await db.Users.FindAsync([user.Id], ct) ?? throw new ForbiddenException("Usuario no válido.");
        var ahora = time.GetUtcNow().UtcDateTime;
        ticket.Comentar(autor, request.Texto, request.Interno, ahora);
        await db.SaveChangesAsync(ct);
        return ticket.ToDetail(user, ahora);
    }
}
