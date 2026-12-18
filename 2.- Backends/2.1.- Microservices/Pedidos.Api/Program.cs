using Domain;
using Domain.Seed;
using Microsoft.EntityFrameworkCore;
using Pedidos.Api.BackgroundServices;
using Pedidos.Services;

var builder = WebApplication.CreateBuilder(args);

string? cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(cadenaConexion))
{
    throw new InvalidOperationException("Falta configurar ConnectionStrings:DefaultConnection en appsettings.json.");
}

ConfiguracionPedidos? configuracionPedidos = builder.Configuration
    .GetSection("Pedidos")
    .Get<ConfiguracionPedidos>();

if (configuracionPedidos == null)
{
    configuracionPedidos = new ConfiguracionPedidos();
}

ConfiguracionSimulador? configuracionSimulador = builder.Configuration
    .GetSection("Simulador")
    .Get<ConfiguracionSimulador>();

if (configuracionSimulador == null)
{
    configuracionSimulador = new ConfiguracionSimulador();
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(configuracionPedidos);
builder.Services.AddSingleton(configuracionSimulador);

builder.Services.AddDbContext<AppDbContext>(opciones =>
{
    opciones.UseSqlite(cadenaConexion);
});

builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<SimuladorPedidosService>();
builder.Services.AddHostedService<SimuladorPedidosHostedService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

//inicializa la base sqlite y siembra usuarios y pedidos iniciales al arrancar
using (IServiceScope alcance = app.Services.CreateScope())
{
    AppDbContext contexto = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
    TimeProvider reloj = alcance.ServiceProvider.GetRequiredService<TimeProvider>();
    await SeederDatosIniciales.InicializarAsync(contexto, reloj);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();

app.Run();