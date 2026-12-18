using FluentValidation;
using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using System.Security.Claims;

namespace MesaAyuda.Api.Features.Tickets;

public sealed record CreateTicketRequest(string Titulo, string Descripcion, Categoria Categoria, Prioridad Prioridad);

public sealed class CreateTicketValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketValidator()
    {
        RuleFor(x => x.Titulo).NotEmpty().MinimumLength(5).MaximumLength(150);
        RuleFor(x => x.Descripcion).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Categoria).IsInEnum();
        RuleFor(x => x.Prioridad).IsInEnum();
    }
}

public sealed class CreateTicket : IEndpoint
{
    public void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/tickets", Handle).WithValidation<CreateTicketRequest>().RequireAuthorization().WithTags("Tickets");

    private static async Task<IResult> Handle(CreateTicketRequest request, ClaimsPrincipal principal, AppDbContext db,
        TimeProvider time, CancellationToken ct)
    {
        var user = CurrentUser.From(principal);
        var solicitante = await db.Users.FindAsync([user.Id], ct) ?? throw new ForbiddenException("Usuario no válido.");
        var ahora = time.GetUtcNow().UtcDateTime;

        var ticket = new Ticket(request.Titulo, request.Descripcion, request.Categoria, request.Prioridad, solicitante, ahora);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/tickets/{ticket.Id}", ticket.ToDetail(user, ahora));
    }
}
