using FluentValidation;

namespace MesaAyuda.Api.Common;

/// <summary>Cada feature (vertical slice) implementa esta interfaz para registrar su endpoint.</summary>
public interface IEndpoint
{
    void Map(IEndpointRouteBuilder app);
}

public static class EndpointExtensions
{
    public static IServiceCollection AddEndpoints(this IServiceCollection services)
    {
        var types = typeof(IEndpoint).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IEndpoint)));
        foreach (var type in types) services.AddTransient(typeof(IEndpoint), type);
        return services;
    }

    public static void MapEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        foreach (var endpoint in app.Services.GetServices<IEndpoint>()) endpoint.Map(api);
    }

    /// <summary>Ejecuta el validador de FluentValidation del cuerpo antes del handler.</summary>
    public static RouteHandlerBuilder WithValidation<T>(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            var validator = context.HttpContext.RequestServices.GetService<IValidator<T>>();
            var body = context.Arguments.OfType<T>().FirstOrDefault();
            if (validator is not null && body is not null)
                await validator.ValidateAndThrowAsync(body, context.HttpContext.RequestAborted);
            return await next(context);
        });
}
