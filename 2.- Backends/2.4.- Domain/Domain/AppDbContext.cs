using Entities.Pedidos;
using Entities.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Domain;

public class AppDbContext : DbContext
{
    //inicializa el contexto con las opciones configuradas para sqlite
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Pedido> Pedidos { get; set; }

    //configura indices unicos y relaciones reales en sqlite
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(entidad =>
        {
            entidad.HasIndex(usuario => usuario.Nombre).IsUnique();
        });

        modelBuilder.Entity<Pedido>(entidad =>
        {
            entidad.HasIndex(pedido => pedido.Numero).IsUnique();
            entidad.HasIndex(pedido => new { pedido.Estado, pedido.EntregaPrometidaUtc });

            entidad.HasOne(pedido => pedido.TomadoPorUsuario)
                .WithMany()
                .HasForeignKey(pedido => pedido.TomadoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}