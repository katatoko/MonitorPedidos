using DesktopApp.Services;

namespace DesktopApp.Tests;

public class PoliticaReintentoTests
{
    //comprueba la secuencia exponencial 2, 4, 8, 16 y tope en 30 segundos
    [Fact]
    public void RegistrarFallo_IntentosConsecutivos_DevuelveSecuenciaConTope()
    {
        DateTime horaInicialUtc = new DateTime(2026, 12, 18, 14, 5, 0, DateTimeKind.Utc);
        RelojSimulado reloj = new RelojSimulado(horaInicialUtc);
        PoliticaReintento politica = new PoliticaReintento(2, 30, reloj);

        TimeSpan espera1 = politica.RegistrarFallo();
        TimeSpan espera2 = politica.RegistrarFallo();
        TimeSpan espera3 = politica.RegistrarFallo();
        TimeSpan espera4 = politica.RegistrarFallo();
        TimeSpan espera5 = politica.RegistrarFallo();
        TimeSpan espera6 = politica.RegistrarFallo();

        Assert.Equal(TimeSpan.FromSeconds(2), espera1);
        Assert.Equal(TimeSpan.FromSeconds(4), espera2);
        Assert.Equal(TimeSpan.FromSeconds(8), espera3);
        Assert.Equal(TimeSpan.FromSeconds(16), espera4);
        Assert.Equal(TimeSpan.FromSeconds(30), espera5);
        Assert.Equal(TimeSpan.FromSeconds(30), espera6);
        Assert.Equal(6, politica.IntentosFallidos);
    }

    //valida que el aviso conserve la hora del primer fallo y se limpie al reconectar
    [Fact]
    public void RegistrarExito_DespuesDeFallos_ReiniciaEsperaYMensaje()
    {
        DateTime horaInicialUtc = new DateTime(2026, 12, 18, 14, 5, 0, DateTimeKind.Utc);
        RelojSimulado reloj = new RelojSimulado(horaInicialUtc);
        PoliticaReintento politica = new PoliticaReintento(2, 30, reloj);

        politica.RegistrarFallo();
        reloj.Avanzar(TimeSpan.FromMinutes(3));
        politica.RegistrarFallo();

        Assert.Equal("Sin conexión desde 14:05", politica.ObtenerMensajeSinConexion());

        politica.RegistrarExito();

        Assert.Equal(0, politica.IntentosFallidos);
        Assert.Equal(string.Empty, politica.ObtenerMensajeSinConexion());
        Assert.Equal(TimeSpan.FromSeconds(2), politica.RegistrarFallo());
    }
}