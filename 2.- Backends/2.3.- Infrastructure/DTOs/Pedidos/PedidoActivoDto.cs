using DTOs.Enums;

namespace DTOs.Pedidos;

public class PedidoActivoDto
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
    public DateTime EntregaPrometidaUtc { get; set; }
    public EstadoPedido Estado { get; set; }
    public int? TomadoPorUsuarioId { get; set; }
    public string? TomadoPorNombre { get; set; }
    public DateTime? TomaExpiraEnUtc { get; set; }
}