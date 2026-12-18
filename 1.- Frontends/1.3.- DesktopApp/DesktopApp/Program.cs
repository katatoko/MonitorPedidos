using DesktopApp.Services;

namespace DesktopApp;

static class Program
{
    //punto de entrada de la aplicacion de escritorio
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        ConfiguracionDesktop configuracion = ConfiguracionDesktop.Cargar();
        CalculadoraUrgencia calculadoraUrgencia = new CalculadoraUrgencia(TimeProvider.System);
        PoliticaReintento politicaReintento = new PoliticaReintento(
            configuracion.Monitor.ReintentoInicialSegundos,
            configuracion.Monitor.ReintentoMaximoSegundos,
            TimeProvider.System);

        PedidosApiClient apiClient = new PedidosApiClient(configuracion.PedidosApi, calculadoraUrgencia);

        using SelectorUsuarioForm selector = new SelectorUsuarioForm(apiClient);
        if (selector.ShowDialog() != DialogResult.OK || selector.UsuarioSeleccionado == null)
        {
            return;
        }

        apiClient.EstablecerUsuario(selector.UsuarioSeleccionado.Id);

        using MonitorForm monitor = new MonitorForm(
            selector.UsuarioSeleccionado,
            configuracion,
            apiClient,
            calculadoraUrgencia,
            politicaReintento);

        Application.Run(monitor);
    }
}