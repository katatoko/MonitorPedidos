using DTOs.Enums;

namespace DesktopApp.Services;

public class CalculadoraUrgencia
{
    private const int MinutosLimiteRojo = 30;
    private const int MinutosLimiteAmarillo = 60;

    private readonly TimeProvider _reloj;
    private TimeSpan _desfaseServidor;

    //inicializa la calculadora con un reloj inyectable para pruebas o el reloj del sistema
    public CalculadoraUrgencia(TimeProvider? reloj = null)
    {
        if (reloj == null)
        {
            _reloj = TimeProvider.System;
        }
        else
        {
            _reloj = reloj;
        }

        _desfaseServidor = TimeSpan.Zero;
    }

    //guarda la diferencia entre la hora del servidor y el reloj local
    public void SincronizarHoraServidor(DateTime horaServidorUtc)
    {
        DateTime servidorNormalizado = NormalizarUtc(horaServidorUtc);
        DateTime ahoraLocalUtc = _reloj.GetUtcNow().UtcDateTime;
        _desfaseServidor = servidorNormalizado - ahoraLocalUtc;
    }

    //devuelve la hora actual estimada del servidor aplicando el desfase calculado
    public DateTime ObtenerAhoraServidorUtc()
    {
        DateTime ahoraLocalUtc = _reloj.GetUtcNow().UtcDateTime;
        return ahoraLocalUtc + _desfaseServidor;
    }

    //calcula el color de urgencia segun los minutos faltantes para la entrega
    public NivelUrgencia CalcularUrgencia(DateTime entregaPrometidaUtc)
    {
        DateTime entregaNormalizada = NormalizarUtc(entregaPrometidaUtc);
        DateTime ahoraServidorUtc = ObtenerAhoraServidorUtc();
        TimeSpan tiempoRestante = entregaNormalizada - ahoraServidorUtc;

        if (tiempoRestante < TimeSpan.FromMinutes(MinutosLimiteRojo))
        {
            return NivelUrgencia.Rojo;
        }

        //los extremos exactos de 30 y 60 minutos se consideran amarillo
        if (tiempoRestante <= TimeSpan.FromMinutes(MinutosLimiteAmarillo))
        {
            return NivelUrgencia.Amarillo;
        }

        return NivelUrgencia.Verde;
    }

    //calcula los minutos enteros restantes para mostrarlos en pantalla
    public int CalcularMinutosRestantes(DateTime entregaPrometidaUtc)
    {
        DateTime entregaNormalizada = NormalizarUtc(entregaPrometidaUtc);
        DateTime ahoraServidorUtc = ObtenerAhoraServidorUtc();
        TimeSpan tiempoRestante = entregaNormalizada - ahoraServidorUtc;
        return (int)Math.Floor(tiempoRestante.TotalMinutes);
    }

    //asegura que una fecha quede marcada como utc antes de restarla
    private static DateTime NormalizarUtc(DateTime fecha)
    {
        if (fecha.Kind == DateTimeKind.Utc)
        {
            return fecha;
        }

        if (fecha.Kind == DateTimeKind.Local)
        {
            return fecha.ToUniversalTime();
        }

        return DateTime.SpecifyKind(fecha, DateTimeKind.Utc);
    }
}