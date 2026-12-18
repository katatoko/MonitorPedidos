using Pedidos.Services;

namespace Pedidos.Api.BackgroundServices;

public class SimuladorPedidosHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ConfiguracionSimulador _configuracion;
    private readonly ILogger<SimuladorPedidosHostedService> _logger;

    //recibe la fabrica de alcances para crear un dbcontext nuevo en cada ciclo
    public SimuladorPedidosHostedService(
        IServiceScopeFactory scopeFactory,
        ConfiguracionSimulador configuracion,
        ILogger<SimuladorPedidosHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuracion = configuracion;
        _logger = logger;
    }

    //crea pedidos periodicos mientras la api este corriendo
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuracion.Habilitado)
        {
            return;
        }

        int intervaloSegundos = _configuracion.IntervaloSegundos;
        if (intervaloSegundos <= 0)
        {
            intervaloSegundos = 8;
        }

        using PeriodicTimer temporizador = new PeriodicTimer(TimeSpan.FromSeconds(intervaloSegundos));

        try
        {
            while (await temporizador.WaitForNextTickAsync(stoppingToken))
            {
                await CrearPedidoEnAlcanceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            //detencion esperada al apagar la api
        }
    }

    //abre un alcance independiente y crea un pedido simulado capturando errores transitorios
    private async Task CrearPedidoEnAlcanceAsync(CancellationToken stoppingToken)
    {
        try
        {
            using IServiceScope alcance = _scopeFactory.CreateScope();
            SimuladorPedidosService simulador = alcance.ServiceProvider.GetRequiredService<SimuladorPedidosService>();
            await simulador.CrearPedidoIndividualAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception excepcion)
        {
            _logger.LogWarning(excepcion, "No se pudo crear el pedido simulado en este ciclo.");
        }
    }
}