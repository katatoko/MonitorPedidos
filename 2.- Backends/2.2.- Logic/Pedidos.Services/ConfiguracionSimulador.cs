namespace Pedidos.Services;

public class ConfiguracionSimulador
{
    public bool Habilitado { get; set; } = true;
    public int IntervaloSegundos { get; set; } = 8;
    public int CantidadLoteCarga { get; set; } = 2000;
}