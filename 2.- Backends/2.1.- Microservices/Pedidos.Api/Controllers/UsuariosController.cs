using DTOs.Usuarios;
using Microsoft.AspNetCore.Mvc;
using Pedidos.Services;

namespace Pedidos.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly UsuarioService _usuarioService;

    //recibe el servicio de usuarios por inyeccion de dependencias
    public UsuariosController(UsuarioService usuarioService)
    {
        _usuarioService = usuarioService;
    }

    //devuelve los usuarios de prueba activos para el selector del escritorio
    [HttpGet]
    public async Task<ActionResult<List<UsuarioDto>>> ListarActivos(CancellationToken cancellationToken)
    {
        List<UsuarioDto> usuarios = await _usuarioService.ListarActivosAsync(cancellationToken);
        return Ok(usuarios);
    }
}