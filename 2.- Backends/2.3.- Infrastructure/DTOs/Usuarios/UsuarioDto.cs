using DTOs.Enums;

namespace DTOs.Usuarios;

public class UsuarioDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public RolUsuario Rol { get; set; }
}