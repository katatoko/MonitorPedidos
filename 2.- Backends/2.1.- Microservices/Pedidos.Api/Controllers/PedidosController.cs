using DTOs.Pedidos;
using Microsoft.AspNetCore.Mvc;
using Pedidos.Services;

namespace Pedidos.Api.Controllers;

[ApiController]
[Route("api/pedidos")]
public class PedidosController : ControllerBase
{
    private readonly PedidoService _pedidoService;

    //recibe el servicio de pedidos por inyeccion de dependencias
    public PedidosController(PedidoService pedidoService)
    {
        _pedidoService = pedidoService;
    }

    //devuelve los pedidos activos ordenados por urgencia junto con la hora del servidor
    [HttpGet("activos")]
    public async Task<ActionResult<ListaPedidosActivosDto>> ListarActivos(CancellationToken cancellationToken)
    {
        ListaPedidosActivosDto respuesta = await _pedidoService.ListarActivosAsync(cancellationToken);
        return Ok(respuesta);
    }

    //intenta asignar un pedido al usuario enviado en la cabecera X-Usuario-Id
    [HttpPut("{id:int}/tomar")]
    public async Task<ActionResult<PedidoActivoDto>> Tomar(
        int id,
        [FromHeader(Name = "X-Usuario-Id")] int? usuarioIdHeader,
        CancellationToken cancellationToken)
    {
        if (usuarioIdHeader == null || usuarioIdHeader.Value <= 0)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Usuario requerido",
                detail: "Debe indicar un usuario valido en la cabecera X-Usuario-Id.");
        }

        ResultadoOperacionPedido resultado = await _pedidoService.TomarPedidoAsync(id, usuarioIdHeader.Value, cancellationToken);
        if (!resultado.Exito)
        {
            return Problem(
                statusCode: resultado.CodigoHttp,
                title: resultado.TituloError,
                detail: resultado.DetalleError);
        }

        return Ok(resultado.Pedido);
    }
}