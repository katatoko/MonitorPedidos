using System.ComponentModel.DataAnnotations;

namespace Entities.Usuarios;

public class Usuario
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public int Rol { get; set; }
    public bool Activo { get; set; } = true;
}