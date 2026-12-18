namespace MesaAyuda.Api.Domain;

public sealed class DomainException(string message) : Exception(message);

public class User
{
    public int Id { get; private set; }
    public string Email { get; private set; } = default!;
    public string Nombre { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public Rol Rol { get; private set; }

    private User() { }

    public User(string email, string nombre, string passwordHash, Rol rol)
    {
        Email = email.Trim().ToLowerInvariant();
        Nombre = nombre;
        PasswordHash = passwordHash;
        Rol = rol;
    }
}

public class Ticket
{
    private static readonly Dictionary<EstadoTicket, EstadoTicket[]> Transiciones = new()
    {
        [EstadoTicket.Abierto] = [EstadoTicket.EnProgreso],
        [EstadoTicket.EnProgreso] = [EstadoTicket.EnEspera, EstadoTicket.Resuelto],
        [EstadoTicket.EnEspera] = [EstadoTicket.EnProgreso],
        [EstadoTicket.Resuelto] = [EstadoTicket.Cerrado, EstadoTicket.EnProgreso],
        [EstadoTicket.Cerrado] = [],
    };

    private readonly List<TicketComment> _comentarios = [];

    public int Id { get; private set; }
    public string Titulo { get; private set; } = default!;
    public string Descripcion { get; private set; } = default!;
    public Categoria Categoria { get; private set; }
    public Prioridad Prioridad { get; private set; }
    public EstadoTicket Estado { get; private set; }
    public int SolicitanteId { get; private set; }
    public User Solicitante { get; private set; } = default!;
    public int? AgenteId { get; private set; }
    public User? Agente { get; private set; }
    public DateTime CreadoEn { get; private set; }
    public DateTime VenceEn { get; private set; }
    public DateTime? PrimeraRespuestaEn { get; private set; }
    public DateTime? ResueltoEn { get; private set; }
    public bool Escalado { get; private set; }
    public IReadOnlyCollection<TicketComment> Comentarios => _comentarios;

    private Ticket() { }

    public Ticket(string titulo, string descripcion, Categoria categoria, Prioridad prioridad, User solicitante, DateTime ahora)
    {
        Titulo = titulo.Trim();
        Descripcion = descripcion.Trim();
        Categoria = categoria;
        Prioridad = prioridad;
        Estado = EstadoTicket.Abierto;
        Solicitante = solicitante;
        SolicitanteId = solicitante.Id;
        CreadoEn = ahora;
        VenceEn = ahora + SlaPolicy.TiempoResolucion(prioridad);
    }

    public bool EstaActivo => Estado is not (EstadoTicket.Resuelto or EstadoTicket.Cerrado);

    /// <summary>El SLA se incumple si se resolvió después del vencimiento, o si sigue activo y ya venció.</summary>
    public bool SlaIncumplido(DateTime ahora) => (ResueltoEn ?? (EstaActivo ? ahora : VenceEn)) > VenceEn;

    /// <summary>Fracción del plazo SLA ya consumida (1.0 = vencido).</summary>
    public double ConsumoSla(DateTime ahora)
    {
        var fin = ResueltoEn ?? ahora;
        return (fin - CreadoEn) / (VenceEn - CreadoEn);
    }

    public void Asignar(User agente, DateTime ahora)
    {
        if (agente.Rol == Rol.Solicitante) throw new DomainException("Solo se puede asignar a un agente o supervisor.");
        if (!EstaActivo) throw new DomainException("No se puede reasignar un ticket resuelto o cerrado.");
        Agente = agente;
        AgenteId = agente.Id;
        if (Estado == EstadoTicket.Abierto) CambiarEstado(EstadoTicket.EnProgreso, ahora);
    }

    public void CambiarEstado(EstadoTicket nuevo, DateTime ahora)
    {
        if (!Transiciones[Estado].Contains(nuevo))
            throw new DomainException($"No se puede pasar de {Estado} a {nuevo}.");
        if (nuevo == EstadoTicket.EnProgreso && AgenteId is null)
            throw new DomainException("Asigne un agente antes de iniciar la atención.");

        if (nuevo == EstadoTicket.Resuelto) ResueltoEn = ahora;
        if (Estado == EstadoTicket.Resuelto && nuevo == EstadoTicket.EnProgreso) ResueltoEn = null; // reapertura
        Estado = nuevo;
    }

    public TicketComment Comentar(User autor, string texto, bool interno, DateTime ahora)
    {
        if (string.IsNullOrWhiteSpace(texto)) throw new DomainException("El comentario está vacío.");
        if (interno && autor.Rol == Rol.Solicitante) throw new DomainException("Un solicitante no puede crear notas internas.");
        if (Estado == EstadoTicket.Cerrado) throw new DomainException("El ticket está cerrado.");

        var comentario = new TicketComment(this, autor, texto.Trim(), interno, ahora);
        _comentarios.Add(comentario);
        if (autor.Rol != Rol.Solicitante && PrimeraRespuestaEn is null && !interno)
            PrimeraRespuestaEn = ahora;
        return comentario;
    }

    /// <summary>Marca el ticket como escalado. Devuelve true si cambió.</summary>
    public bool EscalarSiVencido(DateTime ahora)
    {
        if (Escalado || !EstaActivo || ahora <= VenceEn) return false;
        Escalado = true;
        return true;
    }
}

public class TicketComment
{
    public int Id { get; private set; }
    public int TicketId { get; private set; }
    public int AutorId { get; private set; }
    public User Autor { get; private set; } = default!;
    public string Texto { get; private set; } = default!;
    public bool Interno { get; private set; }
    public DateTime CreadoEn { get; private set; }

    private TicketComment() { }

    internal TicketComment(Ticket ticket, User autor, string texto, bool interno, DateTime ahora)
    {
        TicketId = ticket.Id;
        Autor = autor;
        AutorId = autor.Id;
        Texto = texto;
        Interno = interno;
        CreadoEn = ahora;
    }
}
