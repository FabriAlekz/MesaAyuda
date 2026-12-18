using MesaAyuda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MesaAyuda.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> Comments => Set<TicketComment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Nombre).HasMaxLength(120);
            e.Property(x => x.PasswordHash).HasMaxLength(100);
            e.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Ticket>(e =>
        {
            e.Property(x => x.Titulo).HasMaxLength(150);
            e.Property(x => x.Descripcion).HasMaxLength(4000);
            e.Property(x => x.Categoria).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Prioridad).HasConversion<int>();
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Solicitante).WithMany().HasForeignKey(x => x.SolicitanteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Agente).WithMany().HasForeignKey(x => x.AgenteId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Comentarios).WithOne().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Comentarios).UsePropertyAccessMode(PropertyAccessMode.Field);
            e.HasIndex(x => new { x.Estado, x.VenceEn });
            e.HasIndex(x => x.AgenteId);
            e.HasIndex(x => x.SolicitanteId);
        });

        b.Entity<TicketComment>(e =>
        {
            e.Property(x => x.Texto).HasMaxLength(4000);
            e.HasOne(x => x.Autor).WithMany().HasForeignKey(x => x.AutorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
