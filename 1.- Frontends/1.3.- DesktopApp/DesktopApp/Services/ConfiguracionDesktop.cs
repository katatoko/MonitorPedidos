using System.Text.Json;

namespace DesktopApp.Services;

public class ConfiguracionDesktop
{
    public ConfiguracionApiDesktop PedidosApi { get; set; } = new ConfiguracionApiDesktop();
    public ConfiguracionMonitorDesktop Monitor { get; set; } = new ConfiguracionMonitorDesktop();

    //carga la configuracion externa desde appsettings.json junto al ejecutable
    public static ConfiguracionDesktop Cargar()
    {
        string rutaArchivo = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(rutaArchivo))
        {
            return new ConfiguracionDesktop();
        }

        string contenido = File.ReadAllText(rutaArchivo);
        JsonSerializerOptions opciones = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        ConfiguracionDesktop? configuracion = JsonSerializer.Deserialize<ConfiguracionDesktop>(contenido, opciones);
        if (configuracion == null)
        {
            return new ConfiguracionDesktop();
        }

        if (configuracion.PedidosApi == null)
        {
            configuracion.PedidosApi = new ConfiguracionApiDesktop();
        }

        if (configuracion.Monitor == null)
        {
            configuracion.Monitor = new ConfiguracionMonitorDesktop();
        }

        return configuracion;
    }
}

public class ConfiguracionApiDesktop
{
    public string BaseUrl { get; set; } = "http://localhost:5034";
    public int TimeoutSegundos { get; set; } = 5;
}

public class ConfiguracionMonitorDesktop
{
    public int IntervaloRefrescoSegundos { get; set; } = 5;
    public int IntervaloRepintadoSegundos { get; set; } = 2;
    public int ReintentoInicialSegundos { get; set; } = 2;
    public int ReintentoMaximoSegundos { get; set; } = 30;
}