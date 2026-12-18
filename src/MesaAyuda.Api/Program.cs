using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using FluentValidation;
using MesaAyuda.Api.Common;
using MesaAyuda.Api.Data;
using MesaAyuda.Api.Domain;
using MesaAyuda.Api.Sla;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Base de datos: SQL Server en desarrollo y Docker; SQLite para pruebas o una demo sin servidor.
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connection = config.GetConnectionString("Default");
    if (config["Database:Provider"] == "Sqlite") options.UseSqlite(connection);
    else options.UseSqlServer(connection, sql => sql.EnableRetryOnFailure());
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<SlaEscalator>();
if (config.GetValue("Sla:MonitorHabilitado", true))
    builder.Services.AddHostedService<SlaMonitorService>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddEndpoints();

builder.Services.Configure<JwtOptions>(config.GetSection("Jwt"));
var jwt = config.GetSection("Jwt").Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        RoleClaimType = ClaimTypes.Role,
        NameClaimType = "name",
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireRole(nameof(Rol.Agente), nameof(Rol.Supervisor)))
    .AddPolicy(Policies.Supervisor, p => p.RequireRole(nameof(Rol.Supervisor)));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(config.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "MesaAyuda API", Version = "v1", Description = "Mesa de ayuda con control de SLA" });
    var scheme = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = [] });
});

var app = builder.Build();

app.UseExceptionHandler();
if (config.GetValue("Swagger:Habilitado", app.Environment.IsDevelopment()))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (config.GetValue("Database:InicializarAlArrancar", false))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsSqlServer()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
    if (config.GetValue("Database:DatosDemo", false))
        await Seeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), TimeProvider.System);
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapEndpoints();

app.Run();

public partial class Program;
