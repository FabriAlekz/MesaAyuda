using MesaAyuda.Api.Common;
using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Data;

/// <summary>Datos de demostración con 60 días de historial para que el dashboard tenga contenido.</summary>
public static class Seeder
{
    public const string DemoPassword = "Demo123!";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, TimeProvider time)
    {
        if (await db.Users.AnyAsync()) return;

        var hash = hasher.Hash(DemoPassword);
        var supervisor = new User("supervisor@demo.pe", "Patricia Vega", hash, Rol.Supervisor);
        var agentes = new[]
        {
            new User("agente1@demo.pe", "Diego Ramos", hash, Rol.Agente),
            new User("agente2@demo.pe", "Lucía Paredes", hash, Rol.Agente),
            new User("agente3@demo.pe", "Martín Castro", hash, Rol.Agente),
        };
        var solicitantes = new[]
        {
            new User("usuario@demo.pe", "Sofía Medina", hash, Rol.Solicitante),
            new User("contabilidad@demo.pe", "Raúl Chávez", hash, Rol.Solicitante),
            new User("ventas@demo.pe", "Camila Ríos", hash, Rol.Solicitante),
        };
        db.Users.Add(supervisor);
        db.Users.AddRange(agentes);
        db.Users.AddRange(solicitantes);
        await db.SaveChangesAsync();

        var casos = new (string Titulo, Categoria Cat)[]
        {
            ("No enciende la laptop", Categoria.Hardware), ("Impresora del 2.º piso atasca papel", Categoria.Hardware),
            ("Outlook no sincroniza correos", Categoria.Software), ("Error al abrir el ERP", Categoria.Software),
            ("Instalar Power BI Desktop", Categoria.Software), ("Sin conexión a la VPN", Categoria.Redes),
            ("Wi-Fi lento en sala de reuniones", Categoria.Redes), ("Restablecer contraseña de dominio", Categoria.Accesos),
            ("Acceso a carpeta compartida de Finanzas", Categoria.Accesos), ("Solicitud de segundo monitor", Categoria.Otros),
        };
        var random = new Random(7);
        var ahora = time.GetUtcNow().UtcDateTime;

        for (var dia = 60; dia >= 0; dia--)
        {
            for (var n = 0; n < random.Next(2, 6); n++)
            {
                var creado = ahora.Date.AddDays(-dia).AddHours(8 + random.Next(0, 10)).AddMinutes(random.Next(0, 60));
                if (creado > ahora) continue;
                var (titulo, cat) = casos[random.Next(casos.Length)];
                var prioridad = (Prioridad)random.Next(1, 5);
                var ticket = new Ticket(titulo, $"Detalle reportado por el usuario: {titulo.ToLowerInvariant()}.", cat, prioridad,
                    solicitantes[random.Next(solicitantes.Length)], creado);
                db.Tickets.Add(ticket);

                var horasSla = SlaPolicy.TiempoResolucion(prioridad).TotalHours;
                // Los tickets recientes pueden seguir abiertos; los antiguos casi siempre están resueltos.
                if (dia <= 2 && random.NextDouble() < 0.6) continue;
                var agente = agentes[random.Next(agentes.Length)];
                ticket.Asignar(agente, creado.AddMinutes(random.Next(5, 60)));
                ticket.Comentar(agente, "Estamos revisando su caso.", false, creado.AddMinutes(random.Next(10, 90)));
                if (dia <= 1 && random.NextDouble() < 0.5) continue;

                // ~85 % se resuelve dentro del SLA.
                var factor = random.NextDouble() < 0.85 ? random.NextDouble() * 0.9 : 1.1 + random.NextDouble();
                var resuelto = creado.AddHours(Math.Max(0.5, horasSla * factor));
                if (resuelto > ahora) continue;
                ticket.CambiarEstado(EstadoTicket.Resuelto, resuelto);
                if (resuelto.AddDays(2) < ahora) ticket.CambiarEstado(EstadoTicket.Cerrado, resuelto.AddDays(2));
            }
        }

        await db.SaveChangesAsync();
    }
}
