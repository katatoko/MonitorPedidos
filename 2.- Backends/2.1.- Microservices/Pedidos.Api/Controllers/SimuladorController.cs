using Microsoft.AspNetCore.Mvc;
using Pedidos.Services;

namespace Pedidos.Api.Controllers;

[ApiController]
[Route("api/simulador")]
public class SimuladorController : ControllerBase
{
    private readonly SimuladorPedidosService _simulador;
    private readonly ConfiguracionSimulador _configuracion;

    //recibe el servicio simulador y su configuracion
    public SimuladorController(
        SimuladorPedidosService simulador,
        ConfiguracionSimulador configuracion)
    {
        _simulador = simulador;
        _configuracion = configuracion;
    }

    //genera un lote de 2000 pedidos activos configurables para probar carga
    [HttpPost("generar-lote")]
    public async Task<ActionResult> GenerarLote(CancellationToken cancellationToken)
    {
        int cantidad = _configuracion.CantidadLoteCarga;
        if (cantidad <= 0)
        {
            cantidad = 2000;
        }

        int creados = await _simulador.GenerarLoteAsync(cantidad, cancellationToken);
        return Ok(new { creados });
    }
}