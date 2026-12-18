namespace DesktopApp.Services;

public class PoliticaReintento
{
    private readonly int _esperaInicialSegundos;
    private readonly int _esperaMaximaSegundos;
    private readonly TimeProvider _reloj;
    private int _esperaActualSegundos;

    public int IntentosFallidos { get; private set; }
    public DateTime? SinConexionDesdeLocal { get; private set; }

    //configura la politica con tiempos iniciales y maximos de espera y reloj inyectable
    public PoliticaReintento(
        int esperaInicialSegundos = 2,
        int esperaMaximaSegundos = 30,
        TimeProvider? reloj = null)
    {
        if (esperaInicialSegundos <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(esperaInicialSegundos), "La espera inicial debe ser mayor que cero.");
        }

        if (esperaMaximaSegundos < esperaInicialSegundos)
        {
            throw new ArgumentOutOfRangeException(nameof(esperaMaximaSegundos), "La espera maxima no puede ser menor que la inicial.");
        }

        _esperaInicialSegundos = esperaInicialSegundos;
        _esperaMaximaSegundos = esperaMaximaSegundos;

        if (reloj == null)
        {
            _reloj = TimeProvider.System;
        }
        else
        {
            _reloj = reloj;
        }

        _esperaActualSegundos = 0;
        IntentosFallidos = 0;
        SinConexionDesdeLocal = null;
    }

    //registra un fallo de conexion y calcula la siguiente espera exponencial con tope
    public TimeSpan RegistrarFallo()
    {
        IntentosFallidos += 1;

        if (SinConexionDesdeLocal == null)
        {
            SinConexionDesdeLocal = _reloj.GetLocalNow().DateTime;
        }

        if (_esperaActualSegundos == 0)
        {
            _esperaActualSegundos = _esperaInicialSegundos;
            return TimeSpan.FromSeconds(_esperaActualSegundos);
        }

        int siguienteEspera = _esperaActualSegundos * 2;
        if (siguienteEspera > _esperaMaximaSegundos)
        {
            _esperaActualSegundos = _esperaMaximaSegundos;
        }
        else
        {
            _esperaActualSegundos = siguienteEspera;
        }

        return TimeSpan.FromSeconds(_esperaActualSegundos);
    }

    //reinicia el conteo de fallos cuando la comunicacion vuelve a funcionar
    public void RegistrarExito()
    {
        IntentosFallidos = 0;
        _esperaActualSegundos = 0;
        SinConexionDesdeLocal = null;
    }

    //construye el mensaje de desconexion con la hora del primer fallo
    public string ObtenerMensajeSinConexion()
    {
        if (SinConexionDesdeLocal == null)
        {
            return string.Empty;
        }

        return $"Sin conexión desde {SinConexionDesdeLocal.Value:HH:mm}";
    }
}