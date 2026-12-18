using Domain;
using DTOs;
using DTOs.Enums;
using DTOs.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Services;

public class UsuarioService
{
    private readonly AppDbContext _contexto;

    //inicializa el servicio con el contexto de base de datos
    public UsuarioService(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    //devuelve los usuarios activos para mostrarlos en el selector inicial
    public async Task<List<UsuarioDto>> ListarActivosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Activo)
            .OrderBy(usuario => usuario.Id)
            .Select(usuario => new UsuarioDto
            {
                Id = usuario.Id,
                Nombre = usuario.Nombre,
                Rol = (RolUsuario)usuario.Rol
            })
            .ToListAsync(cancellationToken);
    }
}