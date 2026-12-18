# Respuestas - Prueba E3-B

## Parte 1. Diseño y criterio

### 1. ¿Qué temporizador usas (System.Windows.Forms.Timer, System.Threading.Timer o PeriodicTimer) y por qué? ¿Qué pasa si una consulta tarda más que el intervalo?

System.Windows.Forms.Timer usa un evento Tick síncrono por lo que no se puede usar con async await. System.Threading.Timer corre en segundo plano, pero exige usar Invoke para actualizar la grilla y si una consulta se demora lanza otra en paralelo. Pienso que PeriodicTimer es una buena opcion ya que en un ciclo asincrono con CancellationTokenSource (cancelado al cerrar el formulario, lo que se mencionaba en la clase para cancelar de forma limpia el PeriodicTimer). Funciona bien con await async, vuelve solo al hilo de la interfaz para pintar la grilla y no espera el siguiente turno hasta que termina la consulta actual

Si una consulta tarda 14 segundos con intervalo de 10, no se lanza otra encima, cuando responde, hace la siguiente vuelta sin acumular ticks atrasados. Pierdo exactitud fija cada 10 segundos cuando la API está lenta y debo encargarme de cancelar el token al cerrar y atrapar excepciones dentro del ciclo.

### 2. Compara traer todo cada 10 segundos con traer solo los cambios desde una marca o versión. ¿Cómo te enteras de los pedidos entregados o cancelados?

Traer solo cambios ahorra red, pero es más complejo porque toca guardar versiones y mezclar lo nuevo con lo que ya está en pantalla. Pienso en que se deberia traer toda la lista de activos porque con 2.000 pedidos funciona bien y es más seguro. Como la API solo devuelve los pedidos activos, cuando uno se entrega o se cancela simplemente deja de llegar en la lista y desaparece de la pantalla

### 3. Explica cómo garantiza el servidor R3. ¿Qué pasa si un operario toma un pedido y su equipo se apaga (pedido «secuestrado»)?

El servidor puede hacer un UPDATE directo con la condición de que solo asigne al primer operario que lo tome si nadie lo ha tomado todavía. Si 2 llegan al tiempo, al primero le actualiza una fila y al segundo le da cero filas, así que la API devuelve error y la pantalla avisa que ya fue tomado

Si un operario toma un pedido y se apaga su equipo, la toma establece un tiempo límite configurado en appsettings.json. y cuando pase ese tiempo sin entregarse, la toma se vence y otro operario puede volver a tomarlo o tambien puede existir la opcion de que un administrador o supervisor lo libere

### El reloj del equipo de la bodega está 7 minutos atrasado. ¿Cómo afecta a R2 y cómo lo evitas?

Si la pantalla calcula con la hora atrasada del equipo, cree que falta más tiempo del real, es decir, le daría menos prioridad ya que a un pedido que ya debería estar en rojo saldrá amarillo o verde, y los demas equipos mostrarían colores diferentes

En esete caso, la API trabaja en UTC y envía su hora actual en la respuesta junto con los pedidos. La pantalla calcula la diferencia entre la hora del servidor y la del computador, y usa esa diferencia cada vez que calcula los colores para que nunca se presente este inconveniente.


## Parte 3. Revisión de código

### Primer error

Qué es: primero hace GET para ver si TomadoPor es null y luego hace PUT, e ignora si el PUT falla mostrando siempre "Pedido tomado".

Qué falla: si dos operarios hacen click al mismo tiempo, ambos GET ven que está libre y ambos creen que tomaron el pedido. Si ya estaba tomado de antes, igual muestra "Pedido tomado".

Cómo se corrige: se envia la peticion por medio de una consulta LINQ con un UPDATE condicional y asi le responda error 409 al otro operario que intenta tomarlo.

### Segundo error

Qué es: System.Threading.Timer ejecuta async void en segundo plano sin try catch, modifica dgvPedidos desde otro hilo (porque este mmetodo siempre trabaja en un segundo plano, es decir, que no trabajaria en el hilo principal) y si la consulta tarda más de 10 segundos lanza otra encima.

Qué falla: al tocar la grilla desde otro hilo o cuando falla la red, lanza una excepción y la aplicación se cierra sin avisar nada

Cómo se corrige: cambiar a PeriodicTimer en un ciclo async dentro del hilo principal de la interfaz, cancelarlo al cerrar la ventana y envolver la consulta en try/catch.

### Trecer error

Qué es: usa la hora local del PC, no ordena por urgencia.

Qué falla: si el reloj del PC está atrasado 7 minutos, un pedido rojo con 25 min se verá amarillo diciendo que faltan 32 min

Cómo se corrige: trabajar con fechas en UTC y con la hora del servidor para ajustar la diferencia

### Caurto error

Qué es: usa el usuario de Windows del computador para saber quién tomó el pedido

Qué falla: pueden haber varios operarios usando el mismo computador o una cuenta genérica de bodega, todos los pedidos quedan a nombre del mismo usuario complicando la auditoria.

Cómo se corrige: elegir el operario al abrir la aplicación y enviarlo en una cabecera HTTP guardada en una etiqueta.
