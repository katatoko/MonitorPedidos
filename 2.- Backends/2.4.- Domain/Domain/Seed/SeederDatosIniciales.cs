using Entities.Pedidos;
using Entities.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Domain.Seed;

public static class SeederDatosIniciales
{
    private const int RolOperario = 1;
    private const int RolSupervisor = 2;
    private const int EstadoPendiente = 1;

    //crea la base sqlite si no existe y carga usuarios y pedidos iniciales
    public static async Task InicializarAsync(
        AppDbContext contexto,
        TimeProvider? reloj = null,
        CancellationToken cancellationToken = default)
    {
        if (contexto == null)
        {
            throw new ArgumentNullException(nameof(contexto));
        }

        await contexto.Database.EnsureCreatedAsync(cancellationToken);

        await SembrarUsuariosAsync(contexto, cancellationToken);
        await SembrarPedidosInicialesAsync(contexto, reloj, cancellationToken);
    }

    //siembra los dos operarios y el supervisor de prueba si la tabla esta vacia
    private static async Task SembrarUsuariosAsync(
        AppDbContext contexto,
        CancellationToken cancellationToken)
    {
        bool existenUsuarios = await contexto.Usuarios.AnyAsync(cancellationToken);
        if (existenUsuarios)
        {
            return;
        }

        List<Usuario> listaUsuarios = new List<Usuario>
        {
            new Usuario { Nombre = "Operario 1", Rol = RolOperario, Activo = true },
            new Usuario { Nombre = "Operario 2", Rol = RolOperario, Activo = true },
            new Usuario { Nombre = "Supervisor 1", Rol = RolSupervisor, Activo = true }
        };

        contexto.Usuarios.AddRange(listaUsuarios);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    //siembra pedidos iniciales con entregas vencidas, urgentes y con tiempo
    private static async Task SembrarPedidosInicialesAsync(
        AppDbContext contexto,
        TimeProvider? reloj,
        CancellationToken cancellationToken)
    {
        bool existenPedidos = await contexto.Pedidos.AnyAsync(cancellationToken);
        if (existenPedidos)
        {
            return;
        }

        TimeProvider relojActivo;
        if (reloj == null)
        {
            relojActivo = TimeProvider.System;
        }
        else
        {
            relojActivo = reloj;
        }

        DateTime ahoraUtc = relojActivo.GetUtcNow().UtcDateTime;

        List<Pedido> listaPedidos = new List<Pedido>
        {
            CrearPedido("PED-0001", "Laura Gomez", ahoraUtc, -12),
            CrearPedido("PED-0002", "Carlos Perez", ahoraUtc, -3),
            CrearPedido("PED-0003", "Ana Martinez", ahoraUtc, 12),
            CrearPedido("PED-0004", "Luis Rodriguez", ahoraUtc, 25),
            CrearPedido("PED-0005", "Sofia Torres", ahoraUtc, 30),
            CrearPedido("PED-0006", "Mateo Vargas", ahoraUtc, 45),
            CrearPedido("PED-0007", "Valentina Diaz", ahoraUtc, 60),
            CrearPedido("PED-0008", "Andres Rojas", ahoraUtc, 75),
            CrearPedido("PED-0009", "Camila Herrera", ahoraUtc, 110),
            CrearPedido("PED-0010", "Jorge Castro", ahoraUtc, 150)
        };

        contexto.Pedidos.AddRange(listaPedidos);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    //construye un pedido pendiente calculando la entrega en minutos respecto a ahora
    private static Pedido CrearPedido(
        string numero,
        string cliente,
        DateTime ahoraUtc,
        int minutosParaEntrega)
    {
        return new Pedido
        {
            Numero = numero,
            Cliente = cliente,
            CreadoEnUtc = ahoraUtc,
            EntregaPrometidaUtc = ahoraUtc.AddMinutes(minutosParaEntrega),
            Estado = EstadoPendiente
        };
    }
}