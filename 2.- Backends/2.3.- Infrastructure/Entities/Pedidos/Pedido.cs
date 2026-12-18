using System.ComponentModel.DataAnnotations;
using Entities.Usuarios;

namespace Entities.Pedidos;

public class Pedido
{
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    public string Numero { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Cliente { get; set; } = string.Empty;

    public DateTime CreadoEnUtc { get; set; }
    public DateTime EntregaPrometidaUtc { get; set; }
    public int Estado { get; set; }
    public int? TomadoPorUsuarioId { get; set; }
    public Usuario? TomadoPorUsuario { get; set; }
    public DateTime? TomadoEnUtc { get; set; }
    public DateTime? TomaExpiraEnUtc { get; set; }
}