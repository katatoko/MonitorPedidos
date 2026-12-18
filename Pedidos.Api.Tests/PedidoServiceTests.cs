using Domain;
using Domain.Seed;
using Entities.Pedidos;
using Microsoft.EntityFrameworkCore;
using Pedidos.Services;

namespace Pedidos.Api.Tests;

public class PedidoServiceTests
{
    //valida que dos tomas simultaneas contra sqlite real solo permiten un ganador
    [Fact]
    public async Task TomarPedidoAsync_DosOperariosAlTiempo_SoloUnoTieneExito()
    {
        string rutaArchivoDb = Path.Combine(Path.GetTempPath(), $"monitor_pedidos_test_{Guid.NewGuid():N}.db");
        string cadenaConexion = $"Data Source={rutaArchivoDb};Pooling=False";
        DbContextOptions<AppDbContext> opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(cadenaConexion)
            .Options;

        try
        {
            RelojPrueba reloj = new RelojPrueba(new DateTime(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc));
            ConfiguracionPedidos configuracion = new ConfiguracionPedidos { TiempoMaximoTomaMinutos = 15 };
            int pedidoId;

            await using (AppDbContext contextoInicial = new AppDbContext(opciones))
            {
                await SeederDatosIniciales.InicializarAsync(contextoInicial, reloj);
                Pedido primerPedido = await contextoInicial.Pedidos.OrderBy(pedido => pedido.Id).FirstAsync();
                pedidoId = primerPedido.Id;
            }

            //usa dos contextos independientes para simular dos peticiones concurrentes reales
            Task<ResultadoOperacionPedido> tareaOperario1 = Task.Run(async () =>
            {
                await using AppDbContext contexto1 = new AppDbContext(opciones);
                PedidoService servicio1 = new PedidoService(contexto1, reloj, configuracion);
                return await servicio1.TomarPedidoAsync(pedidoId, 1);
            });

            Task<ResultadoOperacionPedido> tareaOperario2 = Task.Run(async () =>
            {
                await using AppDbContext contexto2 = new AppDbContext(opciones);
                PedidoService servicio2 = new PedidoService(contexto2, reloj, configuracion);
                return await servicio2.TomarPedidoAsync(pedidoId, 2);
            });

            ResultadoOperacionPedido[] resultados = await Task.WhenAll(tareaOperario1, tareaOperario2);

            ResultadoOperacionPedido ganador = Assert.Single(resultados, resultado => resultado.Exito);
            ResultadoOperacionPedido perdedor = Assert.Single(resultados, resultado => !resultado.Exito);

            Assert.Equal(200, ganador.CodigoHttp);
            Assert.Equal(409, perdedor.CodigoHttp);
            Assert.NotNull(ganador.Pedido);

            await using AppDbContext contextoVerificacion = new AppDbContext(opciones);
            Pedido pedidoFinal = await contextoVerificacion.Pedidos.FirstAsync(pedido => pedido.Id == pedidoId);
            Assert.Equal(ganador.Pedido.TomadoPorUsuarioId, pedidoFinal.TomadoPorUsuarioId);
        }
        finally
        {
            EliminarArchivoTemporal(rutaArchivoDb);
        }
    }

    //valida que un pedido secuestrado se puede volver a tomar cuando vence el tiempo configurado
    [Fact]
    public async Task TomarPedidoAsync_CuandoVenceLaToma_OtroOperarioPuedeTomarlo()
    {
        string rutaArchivoDb = Path.Combine(Path.GetTempPath(), $"monitor_pedidos_vencimiento_{Guid.NewGuid():N}.db");
        string cadenaConexion = $"Data Source={rutaArchivoDb};Pooling=False";
        DbContextOptions<AppDbContext> opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(cadenaConexion)
            .Options;

        try
        {
            RelojPrueba reloj = new RelojPrueba(new DateTime(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc));
            ConfiguracionPedidos configuracion = new ConfiguracionPedidos { TiempoMaximoTomaMinutos = 15 };
            int pedidoId;

            await using (AppDbContext contextoInicial = new AppDbContext(opciones))
            {
                await SeederDatosIniciales.InicializarAsync(contextoInicial, reloj);
                Pedido primerPedido = await contextoInicial.Pedidos.OrderBy(pedido => pedido.Id).FirstAsync();
                pedidoId = primerPedido.Id;
            }

            await using (AppDbContext contextoToma1 = new AppDbContext(opciones))
            {
                PedidoService servicio1 = new PedidoService(contextoToma1, reloj, configuracion);
                ResultadoOperacionPedido primeraToma = await servicio1.TomarPedidoAsync(pedidoId, 1);
                Assert.True(primeraToma.Exito);
            }

            reloj.Avanzar(TimeSpan.FromMinutes(16));

            await using (AppDbContext contextoToma2 = new AppDbContext(opciones))
            {
                PedidoService servicio2 = new PedidoService(contextoToma2, reloj, configuracion);
                ResultadoOperacionPedido segundaToma = await servicio2.TomarPedidoAsync(pedidoId, 2);

                Assert.True(segundaToma.Exito);
                Assert.NotNull(segundaToma.Pedido);
                Assert.Equal(2, segundaToma.Pedido.TomadoPorUsuarioId);
            }
        }
        finally
        {
            EliminarArchivoTemporal(rutaArchivoDb);
        }
    }

    //elimina la base temporal creada para cada prueba
    private static void EliminarArchivoTemporal(string rutaArchivoDb)
    {
        if (!File.Exists(rutaArchivoDb))
        {
            return;
        }

        try
        {
            File.Delete(rutaArchivoDb);
        }
        catch (IOException)
        {
            //en windows el archivo temporal puede tardar unos milisegundos en liberarse
        }
    }

    private class RelojPrueba : TimeProvider
    {
        private DateTimeOffset _ahoraUtc;

        //inicializa el reloj de prueba en una fecha utc fija
        public RelojPrueba(DateTimeOffset horaInicialUtc)
        {
            _ahoraUtc = horaInicialUtc;
        }

        //devuelve la hora actual simulada en utc
        public override DateTimeOffset GetUtcNow()
        {
            return _ahoraUtc;
        }

        //avanza el reloj para simular el vencimiento de la toma
        public void Avanzar(TimeSpan duracion)
        {
            _ahoraUtc = _ahoraUtc.Add(duracion);
        }
    }
}