using Domain;
using DTOs.Enums;
using DTOs.Pedidos;
using Entities.Pedidos;
using Entities.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Services;

public class PedidoService
{
    private readonly AppDbContext _contexto;
    private readonly TimeProvider _reloj;
    private readonly ConfiguracionPedidos _configuracion;

    //inicializa el servicio con base de datos, reloj inyectable y configuracion de toma
    public PedidoService(
        AppDbContext contexto,
        TimeProvider reloj,
        ConfiguracionPedidos configuracion)
    {
        _contexto = contexto;
        _reloj = reloj;
        _configuracion = configuracion;
    }

    //lista pedidos activos ordenados por entrega mas urgente e incluye la hora del servidor
    public async Task<ListaPedidosActivosDto> ListarActivosAsync(CancellationToken cancellationToken = default)
    {
        DateTime ahoraUtc = _reloj.GetUtcNow().UtcDateTime;
        int estadoPendiente = (int)EstadoPedido.Pendiente;
        int estadoEnAlistamiento = (int)EstadoPedido.EnAlistamiento;

        List<PedidoActivoDto> pedidos = await _contexto.Pedidos
            .AsNoTracking()
            .Where(pedido => pedido.Estado == estadoPendiente || pedido.Estado == estadoEnAlistamiento)
            .OrderBy(pedido => pedido.EntregaPrometidaUtc)
            .ThenBy(pedido => pedido.Id)
            .Select(pedido => new PedidoActivoDto
            {
                Id = pedido.Id,
                Numero = pedido.Numero,
                Cliente = pedido.Cliente,
                EntregaPrometidaUtc = pedido.EntregaPrometidaUtc,
                Estado = (EstadoPedido)pedido.Estado,
                TomadoPorUsuarioId = pedido.TomadoPorUsuarioId,
                TomadoPorNombre = pedido.TomadoPorUsuario != null ? pedido.TomadoPorUsuario.Nombre : null,
                TomaExpiraEnUtc = pedido.TomaExpiraEnUtc
            })
            .ToListAsync(cancellationToken);

        NormalizarPedidosActivos(pedidos, ahoraUtc);

        return new ListaPedidosActivosDto
        {
            HoraServidorUtc = DateTime.SpecifyKind(ahoraUtc, DateTimeKind.Utc),
            Pedidos = pedidos
        };
    }

    //toma un pedido de forma atomica evitando que dos operarios tomen el mismo
    public async Task<ResultadoOperacionPedido> TomarPedidoAsync(
        int pedidoId,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            return ResultadoOperacionPedido.Error(400, "Usuario requerido", "Debe indicar un usuario valido en la cabecera X-Usuario-Id.");
        }

        if (pedidoId <= 0)
        {
            return ResultadoOperacionPedido.Error(400, "Pedido invalido", "El identificador del pedido no es valido.");
        }

        Usuario? usuario = await _contexto.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(registro => registro.Id == usuarioId && registro.Activo, cancellationToken);

        if (usuario == null)
        {
            return ResultadoOperacionPedido.Error(401, "Usuario no valido", "El usuario indicado no existe o esta inactivo.");
        }

        DateTime ahoraUtc = _reloj.GetUtcNow().UtcDateTime;
        DateTime expiraEnUtc = ahoraUtc.AddMinutes(_configuracion.TiempoMaximoTomaMinutos);
        int estadoPendiente = (int)EstadoPedido.Pendiente;
        int estadoEnAlistamiento = (int)EstadoPedido.EnAlistamiento;

        //actualiza en una sola sentencia solo si nadie lo tomo o si la toma anterior ya vencio
        int filasActualizadas = await _contexto.Pedidos
            .Where(pedido => pedido.Id == pedidoId
                && (pedido.Estado == estadoPendiente
                    || (pedido.Estado == estadoEnAlistamiento
                        && pedido.TomaExpiraEnUtc != null
                        && pedido.TomaExpiraEnUtc <= ahoraUtc))
                && (pedido.TomadoPorUsuarioId == null
                    || (pedido.TomaExpiraEnUtc != null && pedido.TomaExpiraEnUtc <= ahoraUtc)))
            .ExecuteUpdateAsync(cambios => cambios
                .SetProperty(pedido => pedido.Estado, estadoEnAlistamiento)
                .SetProperty(pedido => pedido.TomadoPorUsuarioId, usuarioId)
                .SetProperty(pedido => pedido.TomadoEnUtc, ahoraUtc)
                .SetProperty(pedido => pedido.TomaExpiraEnUtc, expiraEnUtc),
                cancellationToken);

        if (filasActualizadas == 0)
        {
            return await ConstruirErrorConflictoAsync(pedidoId, cancellationToken);
        }

        PedidoActivoDto? pedidoActualizado = await ObtenerPedidoDtoPorIdAsync(pedidoId, cancellationToken);
        if (pedidoActualizado == null)
        {
            return ResultadoOperacionPedido.Error(404, "Pedido no encontrado", "El pedido ya no existe.");
        }

        return ResultadoOperacionPedido.Ok(pedidoActualizado);
    }

    //normaliza fechas utc y limpia visualmente tomas vencidas para que puedan volver a tomarse
    private static void NormalizarPedidosActivos(List<PedidoActivoDto> pedidos, DateTime ahoraUtc)
    {
        foreach (PedidoActivoDto pedido in pedidos)
        {
            pedido.EntregaPrometidaUtc = DateTime.SpecifyKind(pedido.EntregaPrometidaUtc, DateTimeKind.Utc);

            if (pedido.TomaExpiraEnUtc != null)
            {
                DateTime expiraUtc = DateTime.SpecifyKind(pedido.TomaExpiraEnUtc.Value, DateTimeKind.Utc);
                pedido.TomaExpiraEnUtc = expiraUtc;

                if (pedido.Estado == EstadoPedido.EnAlistamiento && expiraUtc <= ahoraUtc)
                {
                    pedido.Estado = EstadoPedido.Pendiente;
                    pedido.TomadoPorUsuarioId = null;
                    pedido.TomadoPorNombre = null;
                    pedido.TomaExpiraEnUtc = null;
                }
            }
        }
    }

    //consulta el estado actual del pedido cuando el update devuelve cero filas para informar el motivo
    private async Task<ResultadoOperacionPedido> ConstruirErrorConflictoAsync(
        int pedidoId,
        CancellationToken cancellationToken)
    {
        Pedido? pedidoActual = await _contexto.Pedidos
            .AsNoTracking()
            .Include(pedido => pedido.TomadoPorUsuario)
            .FirstOrDefaultAsync(pedido => pedido.Id == pedidoId, cancellationToken);

        if (pedidoActual == null)
        {
            return ResultadoOperacionPedido.Error(404, "Pedido no encontrado", $"No existe el pedido {pedidoId}.");
        }

        if (pedidoActual.Estado == (int)EstadoPedido.Entregado || pedidoActual.Estado == (int)EstadoPedido.Cancelado)
        {
            return ResultadoOperacionPedido.Error(409, "Pedido no disponible", $"El pedido {pedidoActual.Numero} ya fue cerrado.");
        }

        string nombreResponsable = "otro operario";
        if (pedidoActual.TomadoPorUsuario != null)
        {
            nombreResponsable = pedidoActual.TomadoPorUsuario.Nombre;
        }

        return ResultadoOperacionPedido.Error(409, "Pedido ya tomado", $"El pedido {pedidoActual.Numero} ya fue tomado por {nombreResponsable}.");
    }

    //consulta un pedido proyectado a dto despues de tomarlo
    private async Task<PedidoActivoDto?> ObtenerPedidoDtoPorIdAsync(
        int pedidoId,
        CancellationToken cancellationToken)
    {
        PedidoActivoDto? pedidoDto = await _contexto.Pedidos
            .AsNoTracking()
            .Where(pedido => pedido.Id == pedidoId)
            .Select(pedido => new PedidoActivoDto
            {
                Id = pedido.Id,
                Numero = pedido.Numero,
                Cliente = pedido.Cliente,
                EntregaPrometidaUtc = pedido.EntregaPrometidaUtc,
                Estado = (EstadoPedido)pedido.Estado,
                TomadoPorUsuarioId = pedido.TomadoPorUsuarioId,
                TomadoPorNombre = pedido.TomadoPorUsuario != null ? pedido.TomadoPorUsuario.Nombre : null,
                TomaExpiraEnUtc = pedido.TomaExpiraEnUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (pedidoDto != null)
        {
            pedidoDto.EntregaPrometidaUtc = DateTime.SpecifyKind(pedidoDto.EntregaPrometidaUtc, DateTimeKind.Utc);
            if (pedidoDto.TomaExpiraEnUtc != null)
            {
                pedidoDto.TomaExpiraEnUtc = DateTime.SpecifyKind(pedidoDto.TomaExpiraEnUtc.Value, DateTimeKind.Utc);
            }
        }

        return pedidoDto;
    }
}