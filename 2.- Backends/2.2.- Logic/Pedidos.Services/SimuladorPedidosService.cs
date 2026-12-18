using Domain;
using DTOs.Enums;
using Entities.Pedidos;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Services;

public class SimuladorPedidosService
{
    private static readonly string[] NombresClientes =
    {
        "Laura Gomez",
        "Carlos Perez",
        "Ana Martinez",
        "Luis Rodriguez",
        "Sofia Torres",
        "Mateo Vargas",
        "Valentina Diaz",
        "Andres Rojas",
        "Camila Herrera",
        "Jorge Castro"
    };

    private readonly AppDbContext _contexto;
    private readonly TimeProvider _reloj;

    //inicializa el simulador con acceso a base de datos y reloj inyectable
    public SimuladorPedidosService(AppDbContext contexto, TimeProvider reloj)
    {
        _contexto = contexto;
        _reloj = reloj;
    }

    //crea un pedido nuevo con hora de entrega variada incluyendo vencidos
    public async Task<int> CrearPedidoIndividualAsync(CancellationToken cancellationToken = default)
    {
        return await GenerarLoteAsync(1, cancellationToken);
    }

    //crea un lote grande de pedidos activos en una sola transaccion para probar r6
    public async Task<int> GenerarLoteAsync(int cantidad, CancellationToken cancellationToken = default)
    {
        if (cantidad <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");
        }

        int? ultimoId = await _contexto.Pedidos.MaxAsync(pedido => (int?)pedido.Id, cancellationToken);
        int siguienteNumero = 1;
        if (ultimoId != null)
        {
            siguienteNumero = ultimoId.Value + 1;
        }

        DateTime ahoraUtc = _reloj.GetUtcNow().UtcDateTime;
        List<Pedido> pedidosNuevos = new List<Pedido>(cantidad);

        for (int indice = 0; indice < cantidad; indice++)
        {
            int numeroConsecutivo = siguienteNumero + indice;
            string cliente = NombresClientes[Random.Shared.Next(NombresClientes.Length)];
            int minutosEntrega = GenerarMinutosEntregaVariados();

            pedidosNuevos.Add(new Pedido
            {
                Numero = $"PED-{numeroConsecutivo:D5}",
                Cliente = cliente,
                CreadoEnUtc = ahoraUtc,
                EntregaPrometidaUtc = ahoraUtc.AddMinutes(minutosEntrega),
                Estado = (int)EstadoPedido.Pendiente
            });
        }

        _contexto.Pedidos.AddRange(pedidosNuevos);
        await _contexto.SaveChangesAsync(cancellationToken);
        return pedidosNuevos.Count;
    }

    //reparte minutos entre vencidos, rojo, amarillo y verde para pruebas realistas
    private static int GenerarMinutosEntregaVariados()
    {
        int grupo = Random.Shared.Next(100);

        if (grupo < 10)
        {
            return Random.Shared.Next(-20, 0);
        }

        if (grupo < 35)
        {
            return Random.Shared.Next(1, 30);
        }

        if (grupo < 60)
        {
            return Random.Shared.Next(30, 61);
        }

        return Random.Shared.Next(61, 180);
    }
}