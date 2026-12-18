namespace DTOs.Pedidos;

public class ListaPedidosActivosDto
{
    public DateTime HoraServidorUtc { get; set; }
    public List<PedidoActivoDto> Pedidos { get; set; } = new List<PedidoActivoDto>();
}