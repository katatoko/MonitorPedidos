using DTOs.Pedidos;

namespace Pedidos.Services;

public class ResultadoOperacionPedido
{
    public bool Exito { get; set; }
    public int CodigoHttp { get; set; }
    public string TituloError { get; set; } = string.Empty;
    public string DetalleError { get; set; } = string.Empty;
    public PedidoActivoDto? Pedido { get; set; }

    //crea un resultado exitoso con el pedido actualizado
    public static ResultadoOperacionPedido Ok(PedidoActivoDto pedido)
    {
        return new ResultadoOperacionPedido
        {
            Exito = true,
            CodigoHttp = 200,
            Pedido = pedido
        };
    }

    //crea un resultado de error controlado para devolver como ProblemDetails
    public static ResultadoOperacionPedido Error(int codigoHttp, string titulo, string detalle)
    {
        return new ResultadoOperacionPedido
        {
            Exito = false,
            CodigoHttp = codigoHttp,
            TituloError = titulo,
            DetalleError = detalle
        };
    }
}