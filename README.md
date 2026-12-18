# Monitor de alistamiento de pedidos (Prueba E3-B)

Solución en .NET 10 compuesta por una API REST en ASP.NET Core con SQLite (EF Core) y una aplicación de escritorio en Windows Forms.

## Cómo se ejecuta

Requisitos: .NET 10 SDK.

1. Iniciar la API (crea automáticamente `monitor_pedidos.db` y siembra 3 usuarios y 10 pedidos iniciales):

```bash
dotnet run --project "2.- Backends/2.1.- Microservices/Pedidos.Api/Pedidos.Api.csproj" --launch-profile http
```

La API queda escuchando en `http://localhost:5034`.

2. Iniciar el monitor de escritorio (se puede abrir en más de una ventana para probar concurrencia entre puestos):

```bash
dotnet run --project "1.- Frontends/1.3.- DesktopApp/DesktopApp/DesktopApp.csproj"
```

También se puede ejecutar desde Visual Studio configurando `Pedidos.Api` (perfil `http`) y `DesktopApp` como proyectos de inicio múltiples.

3. Ejecutar pruebas automatizadas:

```bash
dotnet test
```

Resultados verificados: 10 pruebas en `DesktopApp.Tests` y 2 pruebas en `Pedidos.Api.Tests`.

## Decisiones de diseño y alternativas

- Persistencia en SQLite real con EF Core (`AppDbContext` e índices únicos en `Pedido.Numero` y `Usuario.Nombre`): se descartó `InMemory` porque no respeta restricciones ni atomicidad real, y PostgreSQL porque exige instalar un servidor adicional para ejecutar la prueba.
- Toma atómica de pedido (R3): se usa un `UPDATE` condicional en una sola sentencia mediante `ExecuteUpdateAsync`, actualizando solo si el pedido está libre o si su toma anterior venció. Si modifica 0 filas, el servicio distingue entre `404` y `409 Conflict` con `ProblemDetails`. Se prefirió sobre leer y luego actualizar (condición de carrera) o usar bloqueos largos de transacción.
- Pedido secuestrado: cada toma guarda una fecha de vencimiento configurable (`Pedidos:TiempoMaximoTomaMinutos` en `appsettings.json`, 15 minutos por defecto). Al vencer sin despacho, otro operario puede volver a tomarlo.
- Refresco y cambio de colores sin congelar la pantalla (R1 y R2): se usan dos ciclos `async` con `PeriodicTimer` y `CancellationTokenSource`. El primero consulta la API sin solapar peticiones; el segundo repinta la grilla cada 2 segundos para actualizar colores aunque no lleguen datos nuevos. Se eligió frente a `System.Windows.Forms.Timer` (evento `Tick` síncrono) y `System.Threading.Timer` (callback en otro hilo que exige `Invoke` y puede solapar consultas).
- Corrección de reloj atrasado en el cliente (R2): todas las fechas se manejan en UTC y la API incluye `HoraServidorUtc` en cada respuesta de listado. `CalculadoraUrgencia` calcula la diferencia contra el reloj local al recibir los datos y la aplica en cada repintado.
- Rendimiento con 2.000 pedidos (R6): el `DataGridView` trabaja en modo virtual (`VirtualMode = true`) con `DoubleBuffered = true` y solo consulta los datos de las filas visibles, conservando el `Id` seleccionado y `FirstDisplayedScrollingRowIndex` al refrescar.
- Reconexión ante fallos (R4): `PoliticaReintento` calcula esperas crecientes de 2, 4, 8, 16 y un máximo de 30 segundos, conservando la última lista en pantalla con el aviso `"Sin conexión desde HH:mm"`.

## Supuestos

- Identidad simulada: tal como permite el enunciado, no hay inicio de sesión real; al abrir la aplicación se elige entre los 3 usuarios sembrados (`Operario 1`, `Operario 2`, `Supervisor 1`) y el identificador viaja en la cabecera HTTP `X-Usuario-Id`.
- La URL de la API (`http://localhost:5034`) y los intervalos de refresco y reintento son configurables en `appsettings.json` del escritorio.
- En cada refresco se trae la lista completa de pedidos activos con un DTO ligero, priorizando simplicidad y recuperación automática ante caídas de red; los pedidos entregados o cancelados desaparecen automáticamente al dejar de venir en la respuesta.

## Ambigüedades identificadas y resolución

- Límites exactos de 30 y 60 minutos en R2: el enunciado dice "verde con más de 60 minutos; amarillo entre 30 y 60; rojo con menos de 30 o vencido", sin aclarar el color exacto cuando faltan 30:00 o 60:00 minutos. Se decidió que exactamente 30 y exactamente 60 minutos son **amarillo** (interpretando "entre" de forma inclusiva, rojo estrictamente menor a 30 y verde estrictamente mayor a 60). Esta decisión está cubierta en `CalculadoraUrgenciaTests`.
- Formato de hora en el aviso de desconexión ("sin conexión desde hh:mm"): se adoptó formato de 24 horas (`HH:mm`), consistente con la columna de hora de entrega en la grilla.

## Qué quedó por fuera y qué haría con un día más

Se dejó por fuera la regla opcional **R5 (liberar y reasignar)** para priorizar todas las reglas obligatorias y sus pruebas dentro del tiempo límite.

Cómo implementaría R5:
- En la API agregaría `PUT /api/pedidos/{id}/liberar`, usando `ExecuteUpdateAsync` para devolver el pedido a estado `Pendiente` y limpiar `TomadoPorUsuarioId`, `TomadoEnUtc` y `TomaExpiraEnUtc` solo si el pedido está `EnAlistamiento` y pertenece al `X-Usuario-Id` que solicita (o `409 Conflict` en caso contrario).
- Agregaría `PUT /api/pedidos/{id}/reasignar` recibiendo el nuevo `UsuarioId`, validando que quien llama desde `X-Usuario-Id` tenga rol `Supervisor` y que el destino sea un usuario activo, actualizando `TomadoPorUsuarioId` y renovando `TomaExpiraEnUtc`.
- En Windows Forms agregaría el botón `Liberar` para pedidos tomados por el usuario actual y el botón `Reasignar` visible solo cuando el usuario seleccionado tenga rol `Supervisor`.

Qué haría con un día más:
- Implementar R5 completo y una acción para marcar pedidos como entregados o cancelados desde el monitor.
- Agregar pruebas de integración HTTP de extremo a extremo contra la API usando `WebApplicationFactory`.
- Agregar renovación automática de la toma mientras el operario siga trabajando en pantalla y, si creciera el número de puestos, migrar a sincronización incremental por versión numérica o notificaciones en tiempo real.