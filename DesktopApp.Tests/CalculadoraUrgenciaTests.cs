using DesktopApp.Services;
using DTOs.Enums;

namespace DesktopApp.Tests;

public class CalculadoraUrgenciaTests
{
    //valida los colores en los limites exactos de 30 y 60 minutos y casos cercanos
    [Theory]
    [InlineData(-5, 0, NivelUrgencia.Rojo)]
    [InlineData(29, 59, NivelUrgencia.Rojo)]
    [InlineData(30, 0, NivelUrgencia.Amarillo)]
    [InlineData(45, 0, NivelUrgencia.Amarillo)]
    [InlineData(60, 0, NivelUrgencia.Amarillo)]
    [InlineData(60, 1, NivelUrgencia.Verde)]
    public void CalcularUrgencia_EnLimites_DevuelveColorEsperado(
        int minutosFaltantes,
        int segundosExtra,
        NivelUrgencia esperado)
    {
        DateTime horaActualUtc = new DateTime(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc);
        RelojSimulado reloj = new RelojSimulado(horaActualUtc);
        CalculadoraUrgencia calculadora = new CalculadoraUrgencia(reloj);
        DateTime entregaPrometidaUtc = horaActualUtc
            .AddMinutes(minutosFaltantes)
            .AddSeconds(segundosExtra);

        NivelUrgencia resultado = calculadora.CalcularUrgencia(entregaPrometidaUtc);

        Assert.Equal(esperado, resultado);
    }

    //comprueba que la urgencia cambia con el paso del tiempo sin recibir datos nuevos
    [Fact]
    public void CalcularUrgencia_AlAvanzarElReloj_CambiaDeVerdeAAmarilloYARojo()
    {
        DateTime horaActualUtc = new DateTime(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc);
        RelojSimulado reloj = new RelojSimulado(horaActualUtc);
        CalculadoraUrgencia calculadora = new CalculadoraUrgencia(reloj);
        DateTime entregaPrometidaUtc = horaActualUtc.AddMinutes(61);

        Assert.Equal(NivelUrgencia.Verde, calculadora.CalcularUrgencia(entregaPrometidaUtc));

        reloj.Avanzar(TimeSpan.FromMinutes(2));
        Assert.Equal(NivelUrgencia.Amarillo, calculadora.CalcularUrgencia(entregaPrometidaUtc));

        reloj.Avanzar(TimeSpan.FromMinutes(30));
        Assert.Equal(NivelUrgencia.Rojo, calculadora.CalcularUrgencia(entregaPrometidaUtc));
    }

    //verifica que un reloj atrasado 7 minutos no oculta un pedido en rojo
    [Fact]
    public void CalcularUrgencia_ConRelojAtrasado7Minutos_UsaHoraDelServidor()
    {
        DateTime relojLocalAtrasadoUtc = new DateTime(2026, 12, 18, 14, 3, 0, DateTimeKind.Utc);
        DateTime horaRealServidorUtc = new DateTime(2026, 12, 18, 14, 10, 0, DateTimeKind.Utc);
        DateTime entregaPrometidaUtc = new DateTime(2026, 12, 18, 14, 35, 0, DateTimeKind.Utc);

        RelojSimulado reloj = new RelojSimulado(relojLocalAtrasadoUtc);
        CalculadoraUrgencia calculadora = new CalculadoraUrgencia(reloj);
        calculadora.SincronizarHoraServidor(horaRealServidorUtc);

        NivelUrgencia resultado = calculadora.CalcularUrgencia(entregaPrometidaUtc);

        Assert.Equal(NivelUrgencia.Rojo, resultado);
    }
}