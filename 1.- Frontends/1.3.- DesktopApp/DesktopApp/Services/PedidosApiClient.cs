using System.Net.Http.Json;
using System.Text.Json;
using DTOs.Pedidos;
using DTOs.Usuarios;

namespace DesktopApp.Services;

public class PedidosApiClient
{
    private readonly HttpClient _http;
    private readonly CalculadoraUrgencia _calculadoraUrgencia;
    private int _usuarioActualId;

    //inicializa el cliente http con url base, timeout y la calculadora para ajustar reloj
    public PedidosApiClient(
        ConfiguracionApiDesktop configuracion,
        CalculadoraUrgencia calculadoraUrgencia)
    {
        if (configuracion == null)
        {
            throw new ArgumentNullException(nameof(configuracion));
        }

        if (calculadoraUrgencia == null)
        {
            throw new ArgumentNullException(nameof(calculadoraUrgencia));
        }

        int timeout = configuracion.TimeoutSegundos;
        if (timeout <= 0)
        {
            timeout = 5;
        }

        string urlBase = configuracion.BaseUrl.TrimEnd('/') + "/";
        _http = new HttpClient
        {
            BaseAddress = new Uri(urlBase),
            Timeout = TimeSpan.FromSeconds(timeout)
        };

        _calculadoraUrgencia = calculadoraUrgencia;
    }

    //guarda el identificador del usuario elegido para enviarlo en la cabecera X-Usuario-Id
    public void EstablecerUsuario(int usuarioId)
    {
        _usuarioActualId = usuarioId;
    }

    //consulta los usuarios disponibles en la api para el selector inicial
    public async Task<List<UsuarioDto>> ListarUsuariosAsync(CancellationToken cancellationToken)
    {
        List<UsuarioDto>? usuarios = await _http.GetFromJsonAsync<List<UsuarioDto>>("api/usuarios", cancellationToken);
        if (usuarios == null)
        {
            return new List<UsuarioDto>();
        }

        return usuarios;
    }

    //trae los pedidos activos y ajusta el desfase con la hora del servidor
    public async Task<ListaPedidosActivosDto> ListarPedidosActivosAsync(CancellationToken cancellationToken)
    {
        ListaPedidosActivosDto? respuesta = await _http.GetFromJsonAsync<ListaPedidosActivosDto>(
            "api/pedidos/activos",
            cancellationToken);

        if (respuesta == null)
        {
            throw new InvalidOperationException("La API devolvio una respuesta vacia al consultar pedidos.");
        }

        _calculadoraUrgencia.SincronizarHoraServidor(respuesta.HoraServidorUtc);
        return respuesta;
    }

    //intenta tomar un pedido enviando X-Usuario-Id y lee ProblemDetails si hay conflicto
    public async Task<ResultadoAccionCliente> TomarPedidoAsync(int pedidoId, CancellationToken cancellationToken)
    {
        using HttpRequestMessage solicitud = new HttpRequestMessage(HttpMethod.Put, $"api/pedidos/{pedidoId}/tomar");
        solicitud.Headers.Add("X-Usuario-Id", _usuarioActualId.ToString());

        using HttpResponseMessage respuesta = await _http.SendAsync(solicitud, cancellationToken);
        if (respuesta.IsSuccessStatusCode)
        {
            PedidoActivoDto? pedido = await respuesta.Content.ReadFromJsonAsync<PedidoActivoDto>(cancellationToken);
            return ResultadoAccionCliente.Exito("Pedido tomado correctamente.", pedido);
        }

        string mensajeError = await LeerMensajeErrorAsync(respuesta, cancellationToken);
        return ResultadoAccionCliente.Fallo((int)respuesta.StatusCode, mensajeError);
    }

    //solicita a la api generar el lote de 2000 pedidos de prueba para r6
    public async Task<int> GenerarLoteCargaAsync(CancellationToken cancellationToken)
    {
        using HttpResponseMessage respuesta = await _http.PostAsync("api/simulador/generar-lote", null, cancellationToken);
        respuesta.EnsureSuccessStatusCode();

        RespuestaLoteDto? datos = await respuesta.Content.ReadFromJsonAsync<RespuestaLoteDto>(cancellationToken);
        if (datos == null)
        {
            return 0;
        }

        return datos.Creados;
    }

    //extrae el detalle legible desde ProblemDetails cuando la api responde error
    private static async Task<string> LeerMensajeErrorAsync(
        HttpResponseMessage respuesta,
        CancellationToken cancellationToken)
    {
        try
        {
            ProblemDetailsCliente? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetailsCliente>(cancellationToken);
            if (problema != null)
            {
                if (!string.IsNullOrWhiteSpace(problema.Detail))
                {
                    return problema.Detail;
                }

                if (!string.IsNullOrWhiteSpace(problema.Title))
                {
                    return problema.Title;
                }
            }
        }
        catch (JsonException)
        {
            //si el cuerpo no vino en formato json se usa el codigo http abajo
        }
        catch (NotSupportedException)
        {
            //si el tipo de contenido no es json se usa el codigo http abajo
        }

        return $"No se pudo completar la accion (HTTP {(int)respuesta.StatusCode}).";
    }

    private class ProblemDetailsCliente
    {
        public string? Title { get; set; }
        public string? Detail { get; set; }
    }

    private class RespuestaLoteDto
    {
        public int Creados { get; set; }
    }
}

public class ResultadoAccionCliente
{
    public bool FueExitosa { get; set; }
    public int CodigoHttp { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public PedidoActivoDto? Pedido { get; set; }

    //crea un resultado exitoso para mostrar al operario
    public static ResultadoAccionCliente Exito(string mensaje, PedidoActivoDto? pedido)
    {
        return new ResultadoAccionCliente
        {
            FueExitosa = true,
            CodigoHttp = 200,
            Mensaje = mensaje,
            Pedido = pedido
        };
    }

    //crea un resultado fallido con el codigo http y mensaje claro de error
    public static ResultadoAccionCliente Fallo(int codigoHttp, string mensaje)
    {
        return new ResultadoAccionCliente
        {
            FueExitosa = false,
            CodigoHttp = codigoHttp,
            Mensaje = mensaje
        };
    }
}