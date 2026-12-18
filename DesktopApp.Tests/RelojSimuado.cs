namespace DesktopApp.Tests;

public class RelojSimulado : TimeProvider
{
    private DateTimeOffset _ahoraUtc;

    //inicia el reloj simulado en una fecha utc fija
    public RelojSimulado(DateTimeOffset horaInicialUtc)
    {
        _ahoraUtc = horaInicialUtc;
    }

    //devuelve la hora actual simulada en utc
    public override DateTimeOffset GetUtcNow()
    {
        return _ahoraUtc;
    }

    //usa utc como zona local para que las pruebas den el mismo resultado en cualquier equipo
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    //adelanta el reloj simulado para probar cambios con el paso del tiempo
    public void Avanzar(TimeSpan duracion)
    {
        _ahoraUtc = _ahoraUtc.Add(duracion);
    }
}